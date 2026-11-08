using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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

        var payment = modelBuilder.Entity<PaymentRecord>();
        payment.HasKey(entity => entity.IdempotencyKey);
        payment.Property(entity => entity.IdempotencyKey).HasMaxLength(200).IsRequired();
        payment.Property(entity => entity.Status).IsRequired();
        payment.Property(entity => entity.PaymentMethod).IsRequired();
        payment.Property(entity => entity.ProcessedAt).IsRequired();
        payment.HasIndex(entity => entity.OrderId);

        var refreshToken = modelBuilder.Entity<RefreshToken>();
        refreshToken.HasKey(entity => entity.Id);
        refreshToken.Property(entity => entity.UserId).IsRequired();
        refreshToken.Property(entity => entity.Token).HasMaxLength(200).IsRequired();
        refreshToken.Property(entity => entity.CreatedAt).IsRequired();
        refreshToken.Property(entity => entity.ExpiresAt).IsRequired();
        refreshToken.HasIndex(entity => entity.Token).IsUnique();
        refreshToken.HasIndex(entity => entity.UserId);

        var appUser = modelBuilder.Entity<ApplicationUser>();
        appUser.Property(entity => entity.DisplayName).HasMaxLength(200);
        appUser.Property(entity => entity.Address).HasMaxLength(400);
        appUser.Property(entity => entity.Vehicle).HasMaxLength(200);
        appUser.Property(entity => entity.AvatarContentType).HasMaxLength(100);
    }
}