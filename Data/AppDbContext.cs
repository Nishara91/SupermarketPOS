using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using SupermarketPOS.Models;

namespace SupermarketPOS.Data;

public class AppDbContext : DbContext
{
    public DbSet<Category> Categories { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Sale> Sales { get; set; }
    public DbSet<SaleItem> SaleItems { get; set; }
    public DbSet<StoreSetting> StoreSettings { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "supermarket.db");
        optionsBuilder.UseSqlite($"Data Source={dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasIndex(p => p.Barcode).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();

        // Default Categories
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Groceries" },
            new Category { Id = 2, Name = "Dairy & Beverages" },
            new Category { Id = 3, Name = "Household" }
        );

        // Default Users (Admin & Cashier)
        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Username = "admin", PasswordHash = "admin123", FullName = "Store Manager", Role = "Admin" },
            new User { Id = 2, Username = "cashier", PasswordHash = "1234", FullName = "Counter 01", Role = "Cashier" }
        );

        // Sample Products
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Barcode = "1001", Name = "Anchor Milk Powder 400g", CategoryId = 2, CostPrice = 950, SellingPrice = 1080, StockQty = 50, MinStockAlert = 10 },
            new Product { Id = 2, Barcode = "1002", Name = "Sunlight Soap 110g", CategoryId = 3, CostPrice = 140, SellingPrice = 165, StockQty = 100, MinStockAlert = 20 },
            new Product { Id = 3, Barcode = "1003", Name = "Red Rice 1kg", CategoryId = 1, CostPrice = 210, SellingPrice = 240, StockQty = 8, MinStockAlert = 15, IsLooseItem = true },
            new Product { Id = 4, Barcode = "1004", Name = "Coca-Cola 1.5L", CategoryId = 2, CostPrice = 340, SellingPrice = 400, StockQty = 35, MinStockAlert = 10 }
        );

        modelBuilder.Entity<StoreSetting>().HasData(new StoreSetting
        {
            Id = 1,
            StoreName = "SUPERMARKET POS PRO",
            Address = "No. 123, Main Street, Colombo",
            Phone = "011-2345678",
            FooterMessage = "Thank you for shopping with us! Come again!"
        });
    }
}