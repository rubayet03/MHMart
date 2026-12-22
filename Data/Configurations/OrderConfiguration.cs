using MHMart.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MHMart.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", t =>
        {
            t.HasCheckConstraint("CK_Orders_DeliveryFee_NonNegative", "\"DeliveryFee\" >= 0");
            t.HasCheckConstraint("CK_Orders_SubTotal_NonNegative", "\"SubTotal\" >= 0");
            t.HasCheckConstraint("CK_Orders_GrandTotal_NonNegative", "\"GrandTotal\" >= 0");
        });

        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderDate).HasColumnType("timestamptz");
        builder.Property(o => o.PaidAt).HasColumnType("timestamptz");
        builder.Property(o => o.UpdatedAt).HasColumnType("timestamptz");

        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.DeliveryZone).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.PaymentStatus).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Property(o => o.ShippingName).IsRequired().HasMaxLength(100);
        builder.Property(o => o.ShippingPhone).IsRequired().HasMaxLength(20);
        builder.Property(o => o.ShippingAddress).IsRequired().HasMaxLength(300);
        builder.Property(o => o.PaymentMethod).IsRequired().HasMaxLength(30);
        builder.Property(o => o.TransactionId).HasMaxLength(64);
        builder.Property(o => o.GatewayReference).HasMaxLength(100);

        builder.Property(o => o.DeliveryFee).HasColumnType("numeric(12,2)");
        builder.Property(o => o.SubTotal).HasColumnType("numeric(12,2)");
        builder.Property(o => o.GrandTotal).HasColumnType("numeric(12,2)");

        builder.Property(o => o.Version).IsRowVersion();   // xmin

        builder.HasOne(o => o.User)
               .WithMany(u => u.Orders)
               .HasForeignKey(o => o.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => o.OrderDate).HasDatabaseName("IX_Orders_OrderDate");
        builder.HasIndex(o => o.Status).HasDatabaseName("IX_Orders_Status");
        builder.HasIndex(o => o.PaymentStatus).HasDatabaseName("IX_Orders_PaymentStatus");
        builder.HasIndex(o => o.TransactionId).IsUnique().HasDatabaseName("UX_Orders_TransactionId");
        builder.HasIndex(o => new { o.UserId, o.OrderDate })
               .IsDescending(false, true)
               .HasDatabaseName("IX_Orders_UserId_OrderDate");
    }
}
