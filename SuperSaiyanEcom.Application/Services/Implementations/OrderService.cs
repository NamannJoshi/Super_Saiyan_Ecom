using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class OrderService: IOrderService
{
  private readonly IOrderRepository orderRepository;
  private readonly ICartRepository cartRepository;

  public OrderService(IOrderRepository orderRepository, ICartRepository cartRepository)
  {
    this.orderRepository = orderRepository;
    this.cartRepository = cartRepository;
  }

  public IQueryable<Order> GetOrdersByUserId(Guid userId, OrderStatus? orderStatus = null)
  {
    return this.orderRepository.GetOrdersByUserId(userId, orderStatus);
  }

  public async Task CancelOrder(Guid orderId)
  {
    var order = await this.orderRepository.GetById(orderId)
      ?? throw new ArgumentNullException("order doesn't exist.");
    order.Status = OrderStatus.Cancelled;

    await this.orderRepository.SaveChangesAsync();
  }

  public async Task ConfirmOrder(Guid orderId)
  {
    var order = await this.orderRepository.GetById(orderId)
      ?? throw new InvalidOperationException("order after processing payment is not found.");
    order.Status = OrderStatus.Processing;
    await this.orderRepository.SaveChangesAsync();
  }

  public async Task Checkout(Guid userId)
  {
    var activeCart = await this.cartRepository.GetActiveByUserId(userId)
      ?? throw new IndexOutOfRangeException("user doesn't have active cart");

    var order = new Order(userId, activeCart.CartItems);

    await this.orderRepository.Create(order);
  }
}
