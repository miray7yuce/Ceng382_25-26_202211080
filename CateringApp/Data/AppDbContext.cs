using CateringApp.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CateringApp.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Caterer> Caterers { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<CustomizationGroup> CustomizationGroups { get; set; }
        public DbSet<CustomizationOption> CustomizationOptions { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Rating> Ratings { get; set; }
        public DbSet<Log> Logs { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // DECIMALS
            builder.Entity<MenuItem>()
                .Property(x => x.BasePrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Order>()
                .Property(x => x.TotalAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<OrderItem>()
                .Property(x => x.UnitPrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<CustomizationOption>()
                .Property(x => x.PriceModifier)
                .HasColumnType("decimal(18,2)");

            // UNIQUE RATING
            builder.Entity<Rating>()
                .HasIndex(x => new { x.UserId, x.OrderId, x.MenuItemId, x.CatererId })
                .IsUnique();

            // ORDERITEM RELATIONS
            builder.Entity<OrderItem>()
                .HasOne(x => x.Order)
                .WithMany(x => x.OrderItems)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OrderItem>()
                .HasOne(x => x.MenuItem)
                .WithMany(x => x.OrderItems)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);

            // RATING RELATIONS
            builder.Entity<Rating>()
                .HasOne(x => x.Order)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Rating>()
                .HasOne(x => x.MenuItem)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.NoAction); // SetNull → NoAction

            builder.Entity<Rating>()
                .HasOne(x => x.Caterer)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.CatererId)
                .OnDelete(DeleteBehavior.NoAction); // SetNull → NoAction

            builder.Entity<Rating>()
                .HasOne(x => x.User)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // CATERER -> USER
            builder.Entity<Caterer>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // CHATMESSAGE -> ORDER
            builder.Entity<ChatMessage>()
                .HasOne(x => x.Order)
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}