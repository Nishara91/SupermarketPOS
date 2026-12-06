using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SupermarketPOS.Data;
using SupermarketPOS.Models;

namespace SupermarketPOS.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    // --- Navigation State ---
    [ObservableProperty] private string _currentPageTitle = "Dashboard Overview";
    [ObservableProperty] private bool _isDashboardVisible = true;
    [ObservableProperty] private bool _isPosVisible;
    [ObservableProperty] private bool _isInventoryVisible;
    [ObservableProperty] private bool _isSalesVisible;
    [ObservableProperty] private bool _isReportsVisible;

    // --- Dashboard Stats ---
    [ObservableProperty] private int _totalProductsCount;
    [ObservableProperty] private int _lowStockCount;
    [ObservableProperty] private decimal _todaySalesTotal;

    // --- POS Billing State ---
    [ObservableProperty] private string _barcodeInput = string.Empty;
    [ObservableProperty] private string _statusMessage = "Ready. Scan barcode (1001, 1002, 1003, 1004)";
    [ObservableProperty] private decimal _grandTotal;

    public ObservableCollection<CartItem> CartItems { get; } = new();

    public MainViewModel()
    {
        LoadDashboardStats();
    }

    private void LoadDashboardStats()
{
    using var db = new AppDbContext();
    db.Database.EnsureCreated();

    var products = db.Products.ToList();
    TotalProductsCount = products.Count;
    LowStockCount = products.Count(p => p.StockQty <= p.MinStockAlert);

    var today = DateTime.Today;
    var tomorrow = today.AddDays(1);
    TodaySalesTotal = db.Sales
        .Where(s => s.SaleDate >= today && s.SaleDate < tomorrow)
        .Select(s => s.GrandTotal)
        .AsEnumerable()
        .Sum();
}

    [RelayCommand]
    private void Navigate(string page)
    {
        IsDashboardVisible = page == "Dashboard";
        IsPosVisible = page == "POS";
        IsInventoryVisible = page == "Inventory";
        IsSalesVisible = page == "Sales";
        IsReportsVisible = page == "Reports";

        CurrentPageTitle = page switch
        {
            "Dashboard" => "Dashboard Overview",
            "POS" => "Cashier Billing Terminal",
            "Inventory" => "Inventory & Stock Management",
            "Sales" => "Sales History & Invoices",
            "Reports" => "Analytics & Profit Reports",
            _ => "Supermarket POS"
        };

        if (IsDashboardVisible) LoadDashboardStats();
    }

    [RelayCommand]
    private void AddItem()
    {
        if (string.IsNullOrWhiteSpace(BarcodeInput)) return;

        using var db = new AppDbContext();
        var product = db.Products.FirstOrDefault(p => p.Barcode == BarcodeInput.Trim());

        if (product == null)
        {
            StatusMessage = $"❌ Barcode '{BarcodeInput}' හමු වුණේ නෑ!";
            BarcodeInput = string.Empty;
            return;
        }

        var existingItem = CartItems.FirstOrDefault(c => c.ProductId == product.Id);
        if (existingItem != null)
        {
            existingItem.Quantity++;
        }
        else
        {
            CartItems.Add(new CartItem
            {
                ProductId = product.Id,
                Barcode = product.Barcode,
                Name = product.Name,
                UnitPrice = product.SellingPrice,
                Quantity = 1
            });
        }

        RecalculateTotal();
        StatusMessage = $"✅ Added: {product.Name}";
        BarcodeInput = string.Empty;
    }

    [RelayCommand]
    private void ClearBill()
    {
        CartItems.Clear();
        RecalculateTotal();
        StatusMessage = "Bill cleared. Ready for next customer.";
    }

    private void RecalculateTotal()
    {
        GrandTotal = CartItems.Sum(i => i.LineTotal);
    }
}