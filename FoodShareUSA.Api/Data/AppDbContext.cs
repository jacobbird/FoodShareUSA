using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.HasKey(entity => entity.Id);
        order.Property(entity => entity.UserId).IsRequired();
        order.Property(entity => entity.CustomerId);
        order.Property(entity => entity.Status).IsRequired();
        order.Property(entity => entity.CreatedAt).IsRequired();
        order.Property(entity => entity.TotalPrice).HasPrecision(18, 2).IsRequired();
        order.Property(entity => entity.PaymentStatus).IsRequired();
        order.OwnsOne(entity => entity.PickupAddress);
        order.Ignore(entity => entity.Items);

        var orderItem = modelBuilder.Entity<OrderItem>();
        orderItem.HasKey(entity => entity.Id);
        orderItem.Property(entity => entity.OrderId).IsRequired();
        orderItem.Property(entity => entity.RestaurantName).IsRequired();
        orderItem.Property(entity => entity.Name).IsRequired();
        orderItem.Property(entity => entity.UnitPrice).HasPrecision(18, 2).IsRequired();
        orderItem.Property(entity => entity.Quantity).IsRequired();
        orderItem.Ignore(entity => entity.TotalPrice);
        orderItem.HasIndex(entity => entity.OrderId);
    }
}
