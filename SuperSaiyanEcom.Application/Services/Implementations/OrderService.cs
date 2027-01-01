using AutoMapper;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class OrderService: IOrderService
{
  private readonly IOrderRepository orderRepository;
  private readonly ICartRepository cartRepository;
  private readonly IReservationRepository reservationRepository;
  private readonly IShippingAddressRepository shippingAddressRepository;
  private readonly IUnitOfWork unitOfWork;
  private readonly IOrderNotifier notifier;
  private readonly IMapper mapper;

  public OrderService(
    IOrderRepository orderRepository,
    ICartRepository cartRepository,
    IReservationRepository reservationRepository,
    IShippingAddressRepository shippingAddressRepository,
    IUnitOfWork unitOfWork,
    IOrderNotifier notifier,
    IMapper mapper)
  {
    this.orderRepository = orderRepository;
    this.cartRepository = cartRepository;
    this.reservationRepository = reservationRepository;
    this.shippingAddressRepository = shippingAddressRepository;
    this.unitOfWork = unitOfWork;
    this.notifier = notifier;
    this.mapper = mapper;
  }

  public async Task<PagedResult<OrderDto>> GetOrdersByUserId(Guid userId, OrderStatus? orderStatus, PageRequest paging, CancellationToken cancellationToken = default)
  {
    var page = await this.orderRepository.GetOrdersPage(userId, orderStatus, paging.Page, paging.PageSize, cancellationToken);
    return page.Map(this.mapper.Map<OrderDto>);
  }

  public async Task<PagedResult<OrderDto>> GetAllOrders(OrderStatus? orderStatus, PageRequest paging, CancellationToken cancellationToken = default)
  {
    var page = await this.orderRepository.GetOrdersPage(null, orderStatus, paging.Page, paging.PageSize, cancellationToken);
    return page.Map(this.mapper.Map<OrderDto>);
  }

  public async Task<OrderDto> GetOrder(Guid orderId, Guid requesterId, bool isAdmin)
  {
    var order = await this.orderRepository.GetById(orderId);

    if (order is null || (!isAdmin && order.UserId != requesterId))
      throw new NotFoundException("order doesn't exist.");

    return this.mapper.Map<OrderDto>(order);
  }

  public async Task UpdateOrderStatus(Guid orderId, OrderStatus status)
  {
    var order = await this.orderRepository.GetById(orderId)
      ?? throw new NotFoundException("order doesn't exist.");

    var allowed = (order.Status, status) is
      (OrderStatus.Processing, OrderStatus.Shipping) or
      (OrderStatus.Shipping, OrderStatus.Delivered);

    if (!allowed)
      throw new InvalidOperationException($"an order cannot move from {order.Status} to {status}.");

    order.Status = status;
    this.notifier.StatusChanged(order);
    await this.orderRepository.SaveChangesAsync();
  }

  public async Task DeleteOrder(Guid orderId)
  {
    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      var order = await this.orderRepository.GetById(orderId)
        ?? throw new NotFoundException("order doesn't exist.");

      if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Cancelled)
        throw new InvalidOperationException("only a pending or cancelled order can be deleted.");

      var reservations = await this.reservationRepository
        .GetByOrderItemIds(order.OrderItems.Select(oi => oi.Id));
      this.reservationRepository.RemoveRange(reservations);

      this.orderRepository.Remove(order);
      await this.orderRepository.SaveChangesAsync();
    });
  }

  public async Task CancelOrder(Guid orderId, Guid requesterId, bool isAdmin)
  {
    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      var order = await this.orderRepository.GetById(orderId);

      if (order is null || (!isAdmin && order.UserId != requesterId))
        throw new NotFoundException("order doesn't exist.");

      if (order.Status == OrderStatus.Cancelled) return;
      if (order.Status != OrderStatus.Pending)
        throw new InvalidOperationException("only a pending order can be cancelled.");

      var reservations = await this.reservationRepository
        .GetByOrderItemIds(order.OrderItems.Select(oi => oi.Id));
      this.reservationRepository.RemoveRange(reservations);

      order.Status = OrderStatus.Cancelled;
      this.notifier.StatusChanged(order);
      await this.orderRepository.SaveChangesAsync();
    });
  }

  public async Task ConfirmOrder(Guid orderId)
  {
    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      var order = await this.orderRepository.GetById(orderId)
        ?? throw new InvalidOperationException("order after processing payment is not found.");

      // The customer was charged, but this order was cancelled or is already paid. The webhook calls this
      // once per completed payment, so redeliveries don't alert again.
      if (order.Status != OrderStatus.Pending)
      {
        await this.notifier.PaymentNeedsReview(order);
        await this.orderRepository.SaveChangesAsync();
        return;
      }

      var products = await this.reservationRepository
        .LockProducts(order.OrderItems.Select(oi => oi.ProductId));
      var productsById = products.ToDictionary(p => p.Id);

      var reservations = await this.reservationRepository
        .GetByOrderItemIds(order.OrderItems.Select(oi => oi.Id));

      foreach (var item in order.OrderItems)
      {
        productsById[item.ProductId].DeductStock(item.Quantity);
      }

      this.reservationRepository.RemoveRange(reservations);
      order.Status = OrderStatus.Processing;
      this.notifier.StatusChanged(order);

      var cart = await this.cartRepository.GetActiveByUserId(order.UserId);
      cart?.SetInactive();

      await this.orderRepository.SaveChangesAsync();
    });
  }

  public async Task<OrderDto> Checkout(Guid userId, Guid? shippingAddressId)
  {
    Order? created = null;

    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      var activeCart = await this.cartRepository.GetActiveByUserId(userId)
        ?? throw new IndexOutOfRangeException("user doesn't have active cart");

      if (activeCart.CartItems.Count == 0)
        throw new InvalidOperationException("cart is empty.");

      var addressId = shippingAddressId ?? activeCart.ShippingAddressId
        ?? throw new InvalidOperationException("shipping address is required.");

      // Only the caller's own address; someone else's behaves as missing.
      var address = await this.shippingAddressRepository.GetOwned(addressId, userId)
        ?? throw new NotFoundException("shipping address doesn't exist.");

      var productIds = activeCart.CartItems.Select(ci => ci.ProductId).ToList();

      var products = await this.reservationRepository.LockProducts(productIds);
      var productsById = products.ToDictionary(p => p.Id);

      var now = DateTime.UtcNow;
      var reserved = await this.reservationRepository.GetActiveReservedQuantities(productIds, now);

      foreach (var item in activeCart.CartItems)
      {
        if (!productsById.TryGetValue(item.ProductId, out var product) || !product.IsActive)
          throw new InvalidOperationException($"product {item.Product.Title} is not available.");

        var available = product.QuantityInStock - reserved.GetValueOrDefault(item.ProductId);
        if (item.Quantity > available)
          throw new InvalidOperationException($"insufficient stock for {product.Title}: requested {item.Quantity}, available {available}.");
      }

      var order = new Order(userId, activeCart.CartItems, address);
      await this.orderRepository.Create(order);

      var reservations = order.OrderItems.Select(oi =>
        new Reservation(oi.Id, oi.ProductId, oi.Quantity, order.ExpiresAt));
      await this.reservationRepository.AddRange(reservations);

      await this.orderRepository.SaveChangesAsync();
      created = order;
    });

    return this.mapper.Map<OrderDto>(created!);
  }
}
