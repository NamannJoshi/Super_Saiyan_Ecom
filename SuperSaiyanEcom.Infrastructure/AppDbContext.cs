using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure;

public class AppDbContext: DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options): base(options) {}

  public DbSet<Product> Products { get; set; }
  public DbSet<ProductCategory> ProductCategories { get; set; }
  public DbSet<Review> Reviews { get; set; }
  public DbSet<User> Users { get; set; }
  public DbSet<Cart> Carts { get; set; }
  public DbSet<CartItem> CartItems { get; set; }
  public DbSet<CartItem> Order { get; set; }
  public DbSet<CartItem> OrderItems { get; set; }
  public DbSet<Payment> Payments { get; set; }
  public DbSet<Reservation> Reservations { get; set; }
  public DbSet<ShippingAddress> ShippingAddresses { get; set; }
  public DbSet<RefreshToken> RefreshTokens { get; set; }
  public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
  public DbSet<OutboxEmail> OutboxEmails { get; set; }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.HasPostgresExtension("vector");
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
  }
}
