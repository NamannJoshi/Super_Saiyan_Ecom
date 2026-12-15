using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Infrastructure.Configurations;

namespace SuperSaiyanEcom.Infrastructure;

public class AppDbContext: DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options): base(options) {}

  public DbSet<Product> Products { get; set; }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
  }
}
