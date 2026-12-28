using AutoMapper;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class CartService : ICartService
{
  private readonly ICartRepository carts;
  private readonly IRepository<Product> products;
  private readonly IMapper mapper;

  public CartService(ICartRepository carts, IRepository<Product> products, IMapper mapper)
  {
    this.carts = carts;
    this.products = products;
    this.mapper = mapper;
  }

  public async Task<CartDto> GetActiveCartByUserId(Guid userId, PageRequest paging, CancellationToken cancellationToken)
  {
    var cart = await this.carts.GetActiveByUserId(userId, cancellationToken);

    // No cart yet (one is created on the first add): an empty cart, not an error.
    if (cart is null)
      return new CartDto { UserId = userId, Status = CartStatus.Active, CartItems = new([], paging.Page, paging.PageSize, 0) };

    // The whole cart is loaded anyway (SubTotal spans every line), so page it in memory.
    var lines = cart.CartItems
      .OrderBy(ci => ci.CreatedAt).ThenBy(ci => ci.ProductId)
      .Skip((paging.Page - 1) * paging.PageSize)
      .Take(paging.PageSize)
      .Select(this.mapper.Map<CartItemDto>)
      .ToList();

    return new CartDto
    {
      UserId = cart.UserId,
      Status = cart.Status,
      ShippingAddressId = cart.ShippingAddressId,
      CartItems = new(lines, paging.Page, paging.PageSize, cart.CartItems.Count),
      SubTotal = cart.SubTotal,
    };
  }

  public async Task AddItem(Guid userId, CartWriteDto payload, CancellationToken cancellationToken = default)
  {
    var product = await this.GetPurchasableProduct(payload.ProductId, cancellationToken);
    var cart = await this.carts.GetActiveByUserId(userId, cancellationToken);

    if (cart is null)
    {
      cart = new Cart(userId);
      await this.carts.Create(cart, cancellationToken);
    }

    cart.AddItem(product.Id, product.Price, product.QuantityInStock, payload.Quantity);
    await this.carts.SaveChangesAsync(cancellationToken);
  }

  public async Task SetQuantity(Guid userId, CartWriteDto payload, CancellationToken cancellationToken = default)
  {
    var cart = await this.GetCart(userId, cancellationToken);

    if (payload.Quantity == 0)
    {
      cart.RemoveItem(payload.ProductId);
    }
    else
    {
      var product = await this.GetPurchasableProduct(payload.ProductId, cancellationToken);
      cart.SetQuantity(product.Id, product.Price, product.QuantityInStock, payload.Quantity);
    }

    await this.carts.SaveChangesAsync(cancellationToken);
  }

  public async Task RemoveItem(Guid userId, Guid productId, CancellationToken cancellationToken = default)
  {
    var cart = await this.GetCart(userId, cancellationToken);
    cart.RemoveItem(productId);
    await this.carts.SaveChangesAsync(cancellationToken);
  }

  public async Task ClearCart(Guid userId, CancellationToken cancellationToken = default)
  {
    var cart = await this.GetCart(userId, cancellationToken);
    cart.ClearCart();
    await this.carts.SaveChangesAsync(cancellationToken);
  }

  private async Task<Cart> GetCart(Guid userId, CancellationToken cancellationToken) =>
    await this.carts.GetActiveByUserId(userId, cancellationToken)
      ?? throw new NotFoundException("Cart not found.");

  private async Task<Product> GetPurchasableProduct(Guid productId, CancellationToken cancellationToken)
  {
    var product = await this.products.GetById([productId], cancellationToken)
      ?? throw new NotFoundException("Product not found.");

    if (!product.IsActive)
      throw new InvalidOperationException("Product is not available for purchase.");

    return product;
  }
}
