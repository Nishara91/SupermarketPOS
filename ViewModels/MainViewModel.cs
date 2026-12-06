using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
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
    [ObservableProperty] private decimal _subTotal;
    [ObservableProperty] private string _discountInput = "0";
    [ObservableProperty] private decimal _grandTotal;
    [ObservableProperty] private string _paidInput = string.Empty;
    [ObservableProperty] private decimal _balanceAmount;
    [ObservableProperty] private string _selectedPaymentMethod = "Cash";

    public ObservableCollection<string> PaymentMethods { get; } = new() { "Cash", "Card", "Split" };
    public ObservableCollection<CartItem> CartItems { get; } = new();
    public ObservableCollection<Sale> SalesHistory { get; } = new();

    // --- Inventory State (Phase 3) ---
    [ObservableProperty] private string _inventorySearchText = string.Empty;
    [ObservableProperty] private int _editingProductId;
    [ObservableProperty] private string _prodBarcode = string.Empty;
    [ObservableProperty] private string _prodName = string.Empty;
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private string _prodCostPrice = string.Empty;
    [ObservableProperty] private string _prodSellingPrice = string.Empty;
    [ObservableProperty] private string _prodStockQty = string.Empty;
    [ObservableProperty] private string _prodMinStock = "10";
    [ObservableProperty] private string _inventoryStatus = "Add a new product or click Edit on an existing item.";

    public ObservableCollection<Product> ProductsList { get; } = new();
    public ObservableCollection<Category> CategoriesList { get; } = new();

    public MainViewModel()
    {
        LoadDashboardStats();
        LoadCategories();
    }

    partial void OnDiscountInputChanged(string value) => RecalculateTotal();
    partial void OnPaidInputChanged(string value) => RecalculateBalance();
    partial void OnInventorySearchTextChanged(string value) => LoadInventory();

    private void LoadCategories()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();
        CategoriesList.Clear();
        foreach (var cat in db.Categories.ToList())
        {
            CategoriesList.Add(cat);
        }
        SelectedCategory = CategoriesList.FirstOrDefault();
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

    private void LoadSalesHistory()
    {
        using var db = new AppDbContext();
        var sales = db.Sales
            .Include(s => s.Items)
            .OrderByDescending(s => s.SaleDate)
            .Take(50)
            .ToList();

        SalesHistory.Clear();
        foreach (var sale in sales)
        {
            SalesHistory.Add(sale);
        }
    }

    private void LoadInventory()
    {
        using var db = new AppDbContext();
        var query = db.Products.Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(InventorySearchText))
        {
            string search = InventorySearchText.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(search) || p.Barcode.ToLower().Contains(search));
        }

        ProductsList.Clear();
        foreach (var prod in query.OrderBy(p => p.Name).ToList())
        {
            ProductsList.Add(prod);
        }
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
        if (IsInventoryVisible) LoadInventory();
        if (IsSalesVisible) LoadSalesHistory();
    }

    // --- POS Commands ---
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
    private void IncreaseQty(CartItem item)
    {
        if (item == null) return;
        item.Quantity++;
        RecalculateTotal();
    }

    [RelayCommand]
    private void DecreaseQty(CartItem item)
    {
        if (item == null) return;
        if (item.Quantity > 1) item.Quantity--;
        else CartItems.Remove(item);
        RecalculateTotal();
    }

    [RelayCommand]
    private void RemoveItem(CartItem item)
    {
        if (item == null) return;
        CartItems.Remove(item);
        RecalculateTotal();
        StatusMessage = $"Removed: {item.Name}";
    }

    [RelayCommand]
    private void ClearBill()
    {
        CartItems.Clear();
        DiscountInput = "0";
        PaidInput = string.Empty;
        RecalculateTotal();
        StatusMessage = "Bill cleared. Ready for next customer.";
    }

    [RelayCommand]
    private void CompleteSale()
    {
        if (CartItems.Count == 0)
        {
            StatusMessage = "⚠️ Bill එකේ බඩු මුකුත් නෑ!";
            return;
        }

        decimal.TryParse(DiscountInput, out decimal discount);
        decimal.TryParse(PaidInput, out decimal paid);

        if (SelectedPaymentMethod == "Card" && paid == 0) paid = GrandTotal;

        if (paid < GrandTotal)
        {
            StatusMessage = $"❌ ගෙවපු මුදල මදි! අවම වශයෙන් Rs. {GrandTotal:N2} ක් අවශ්‍යයි.";
            return;
        }

        using var db = new AppDbContext();
        string invoiceNo = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}";

        var sale = new Sale
        {
            InvoiceNo = invoiceNo,
            SaleDate = DateTime.Now,
            SubTotal = SubTotal,
            Discount = discount,
            GrandTotal = GrandTotal,
            PaidAmount = paid,
            Balance = paid - GrandTotal,
            PaymentMethod = SelectedPaymentMethod,
            UserId = 1
        };

        foreach (var item in CartItems)
        {
            sale.Items.Add(new SaleItem
            {
                ProductId = item.ProductId,
                ProductName = item.Name,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal
            });

            var dbProduct = db.Products.FirstOrDefault(p => p.Id == item.ProductId);
            if (dbProduct != null) dbProduct.StockQty -= item.Quantity;
        }

        db.Sales.Add(sale);
        db.SaveChanges();

        decimal change = sale.Balance;
        CartItems.Clear();
        DiscountInput = "0";
        PaidInput = string.Empty;
        RecalculateTotal();
        LoadDashboardStats();

        StatusMessage = $"🎉 Sale Saved ({invoiceNo})! Balance: Rs. {change:N2}";
    }

    // --- Inventory Commands (Phase 3) ---
    [RelayCommand]
    private void SaveProduct()
    {
        if (string.IsNullOrWhiteSpace(ProdBarcode) || string.IsNullOrWhiteSpace(ProdName))
        {
            InventoryStatus = "⚠️ Barcode සහ Item Name අනිවාර්යයි!";
            return;
        }

        decimal.TryParse(ProdCostPrice, out decimal cost);
        decimal.TryParse(ProdSellingPrice, out decimal selling);
        decimal.TryParse(ProdStockQty, out decimal stock);
        decimal.TryParse(ProdMinStock, out decimal minStock);

        using var db = new AppDbContext();

        // Duplicate barcode check
        bool barcodeExists = db.Products.Any(p => p.Barcode == ProdBarcode.Trim() && p.Id != EditingProductId);
        if (barcodeExists)
        {
            InventoryStatus = $"❌ Barcode '{ProdBarcode}' දැනටමත් වෙන බඩුවකට තියෙනවා!";
            return;
        }

        if (EditingProductId == 0)
        {
            // Add New Product
            db.Products.Add(new Product
            {
                Barcode = ProdBarcode.Trim(),
                Name = ProdName.Trim(),
                CategoryId = SelectedCategory?.Id ?? 1,
                CostPrice = cost,
                SellingPrice = selling,
                StockQty = stock,
                MinStockAlert = minStock
            });
            InventoryStatus = $"✅ Added new product: {ProdName}";
        }
        else
        {
            // Update Existing Product
            var existing = db.Products.FirstOrDefault(p => p.Id == EditingProductId);
            if (existing != null)
            {
                existing.Barcode = ProdBarcode.Trim();
                existing.Name = ProdName.Trim();
                existing.CategoryId = SelectedCategory?.Id ?? 1;
                existing.CostPrice = cost;
                existing.SellingPrice = selling;
                existing.StockQty = stock;
                existing.MinStockAlert = minStock;
                InventoryStatus = $"✅ Updated product: {ProdName}";
            }
        }

        db.SaveChanges();
        ClearProductForm();
        LoadInventory();
        LoadDashboardStats();
    }

    [RelayCommand]
    private void EditProduct(Product product)
    {
        if (product == null) return;
        EditingProductId = product.Id;
        ProdBarcode = product.Barcode;
        ProdName = product.Name;
        SelectedCategory = CategoriesList.FirstOrDefault(c => c.Id == product.CategoryId) ?? CategoriesList.FirstOrDefault();
        ProdCostPrice = product.CostPrice.ToString();
        ProdSellingPrice = product.SellingPrice.ToString();
        ProdStockQty = product.StockQty.ToString();
        ProdMinStock = product.MinStockAlert.ToString();
        InventoryStatus = $"✏️ Editing: {product.Name}";
    }

    [RelayCommand]
    private void DeleteProduct(Product product)
    {
        if (product == null) return;
        using var db = new AppDbContext();
        var existing = db.Products.FirstOrDefault(p => p.Id == product.Id);
        if (existing != null)
        {
            db.Products.Remove(existing);
            db.SaveChanges();
            InventoryStatus = $"🗑️ Deleted: {product.Name}";
            LoadInventory();
            LoadDashboardStats();
        }
    }

    [RelayCommand]
    private void ClearProductForm()
    {
        EditingProductId = 0;
        ProdBarcode = string.Empty;
        ProdName = string.Empty;
        SelectedCategory = CategoriesList.FirstOrDefault();
        ProdCostPrice = string.Empty;
        ProdSellingPrice = string.Empty;
        ProdStockQty = string.Empty;
        ProdMinStock = "10";
    }

    private void RecalculateTotal()
    {
        SubTotal = CartItems.Sum(i => i.LineTotal);
        decimal.TryParse(DiscountInput, out decimal discount);
        if (discount < 0) discount = 0;
        if (discount > SubTotal) discount = SubTotal;

        GrandTotal = SubTotal - discount;
        RecalculateBalance();
    }

    private void RecalculateBalance()
    {
        decimal.TryParse(PaidInput, out decimal paid);
        BalanceAmount = paid >= GrandTotal ? paid - GrandTotal : 0;
    }
}