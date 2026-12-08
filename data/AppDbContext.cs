using booking_system.models;
using Microsoft.EntityFrameworkCore;

namespace booking_system.data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<City> Cities { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Property> Properties { get; set; } = null!;
    public DbSet<Booking> Bookings { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Review>()
            .HasOne(r => r.Reviewer)
            .WithMany()
            .HasForeignKey(r => r.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasOne(r => r.Property)
            .WithMany()
            .HasForeignKey(r => r.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasOne(r => r.Booking)
            .WithMany()
            .HasForeignKey(r => r.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        // 1. Cities
        modelBuilder.Entity<City>().HasData(
            new City { Id = 1, Name = "Vilnius", Country = "Lithuania" },
            new City { Id = 2, Name = "Kaunas", Country = "Lithuania" },
            new City { Id = 3, Name = "Klaipeda", Country = "Lithuania" }
        );

        // 2. Users (Admin, Confirmed Owner, Unconfirmed Owner, Guest)
        // Static deterministic hash placeholder for HasData; real registrations use PasswordHasher<User>
        const string seededPasswordHash = "AQAAAAIAAYagAAAAEPs9AC4kIbl0PfngZGEL3IzcirYAmuMHDO2uIFi8ODdLY/WP5KLzS5SO0ixfhu5Z4w==";

        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Name = "Admin",
                Surname = "System",
                Email = "admin@bookingsystem.local",
                PasswordHash = seededPasswordHash,
                Role = "Admin",
                IsConfirmedOwner = false
            },
            new User
            {
                Id = 2,
                Name = "Lukas",
                Surname = "Kazlauskas",
                Email = "lukas.owner@bookingsystem.local",
                PasswordHash = seededPasswordHash,
                Role = "Owner",
                IsConfirmedOwner = true
            },
            new User
            {
                Id = 3,
                Name = "Austeja",
                Surname = "Jankauskaite",
                Email = "austeja.pending@bookingsystem.local",
                PasswordHash = seededPasswordHash,
                Role = "Owner",
                IsConfirmedOwner = false
            },
            new User
            {
                Id = 4,
                Name = "Tomas",
                Surname = "Petrauskas",
                Email = "tomas.guest@bookingsystem.local",
                PasswordHash = seededPasswordHash,
                Role = "Guest",
                IsConfirmedOwner = false
            }
        );

        // 3. Properties
        modelBuilder.Entity<Property>().HasData(
            new Property
            {
                Id = 1,
                Title = "Old Town Loft",
                Description = "Bright apartment near Vilnius Cathedral Square with fast Wi-Fi.",
                Address = "Pilies g. 14",
                PricePerNight = 75.00m,
                MaxGuests = 4,
                IsApproved = true,
                CityId = 1,
                OwnerId = 2
            },
            new Property
            {
                Id = 2,
                Title = "Laisves Avenue Studio",
                Description = "Modern studio in central Kaunas within walking distance of cafes.",
                Address = "Laisves al. 42",
                PricePerNight = 55.00m,
                MaxGuests = 2,
                IsApproved = true,
                CityId = 2,
                OwnerId = 2
            },
            new Property
            {
                Id = 3,
                Title = "Baltic Sea Apartment",
                Description = "Cozy coastal flat in Klaipeda near the ferry terminal.",
                Address = "H. Manto g. 28",
                PricePerNight = 65.00m,
                MaxGuests = 3,
                IsApproved = false,
                CityId = 3,
                OwnerId = 2
            }
        );

        // 4. Bookings (3 nights * 75.00 = 225.00; 2 nights * 55.00 = 110.00)
        modelBuilder.Entity<Booking>().HasData(
            new Booking
            {
                Id = 1,
                PropertyId = 1,
                GuestId = 4,
                CheckInDate = new DateTime(2026, 10, 10, 0, 0, 0, DateTimeKind.Utc),
                CheckOutDate = new DateTime(2026, 10, 13, 0, 0, 0, DateTimeKind.Utc),
                GuestsCount = 2,
                TotalPrice = 225.00m,
                Status = "Completed",
                CreatedAt = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc)
            },
            new Booking
            {
                Id = 2,
                PropertyId = 2,
                GuestId = 4,
                CheckInDate = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
                CheckOutDate = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc),
                GuestsCount = 2,
                TotalPrice = 110.00m,
                Status = "Confirmed",
                CreatedAt = new DateTime(2026, 12, 2, 14, 30, 0, DateTimeKind.Utc)
            }
        );

        // 5. Reviews (linked to the Completed booking #1 on Property #1 by Guest #4)
        modelBuilder.Entity<Review>().HasData(
            new Review
            {
                Id = 1,
                BookingId = 1,
                ReviewerId = 4,
                PropertyId = 1,
                Rating = 5,
                Comment = "Great location and super clean apartment.",
                CreatedAt = new DateTime(2026, 10, 14, 9, 15, 0, DateTimeKind.Utc)
            }
        );
    }
}