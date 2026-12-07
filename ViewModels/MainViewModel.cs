using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SupermarketPOS.Data;
using SupermarketPOS.Models;
using SupermarketPOS.Services;

namespace SupermarketPOS.ViewModels;

public class TopProductReport
{
    public string ProductName { get; set; } = string.Empty;
    public decimal TotalQty { get; set; }
    public decimal TotalRevenue { get; set; }
}

public partial class MainViewModel : ViewModelBase
{
    // --- Login & Auth State (Phase 4) ---
    [ObservableProperty] private bool _isLoggedIn;
    [ObservableProperty] private string _loginUsername = string.Empty;
    [ObservableProperty] private string _loginPassword = string.Empty;
    [ObservableProperty] private string _loginError = string.Empty;
    [ObservableProperty] private string _currentUserName = "Guest";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAdmin))]
    private string _currentUserRole = "Cashier";
    private int _currentUserId = 1;

    public bool IsAdmin => CurrentUserRole == "Admin";

    // --- Navigation State ---
    [ObservableProperty] private string _currentPageTitle = "Dashboard Overview";
    [ObservableProperty] private bool _isDashboardVisible = true;
    [ObservableProperty] private bool _isPosVisible;
    [ObservableProperty] private bool _isInventoryVisible;
    [ObservableProperty] private bool _isSalesVisible;
    [ObservableProperty] private bool _isReportsVisible;
    [ObservableProperty] private bool _isSettingsVisible;

    // --- Dashboard Stats ---
    [ObservableProperty] private int _totalProductsCount;
    [ObservableProperty] private int _lowStockCount;
    [ObservableProperty] private decimal _todaySalesTotal;

    // --- POS Billing State ---
    [ObservableProperty] private string _barcodeInput = string.Empty;
    [ObservableProperty] private string _statusMessage = "Ready. Scan barcode (1001, 1002, 1003, 1004)";
    [ObservableProperty] private decimal _subTotal;
    [ObservableProperty] private string _discountInput = "0";
    [ObservableProperty] private string _discountPercentInput = "0";
    [ObservableProperty] private decimal _grandTotal;
    [ObservableProperty] private string _paidInput = string.Empty;
    [ObservableProperty] private decimal _balanceAmount;
    [ObservableProperty] private string _selectedPaymentMethod = "Cash";

    public ObservableCollection<string> PaymentMethods { get; } = new() { "Cash", "Card", "Split" };
    public ObservableCollection<CartItem> CartItems { get; } = new();
    public ObservableCollection<Sale> SalesHistory { get; } = new();

    // --- Touch POS Tiles State ---
    public ObservableCollection<Product> PosProducts { get; } = new();

    // --- Hold & Recall Bill State ---
    [ObservableProperty] private bool _isHeldBillsOpen;
    [ObservableProperty] private int _heldBillsCount;
    public ObservableCollection<HeldBill> HeldBills { get; } = new();

    // --- Inventory State ---
    [ObservableProperty] private string _inventorySearchText = string.Empty;
    [ObservableProperty] private int _editingProductId;
    [ObservableProperty] private string _prodBarcode = string.Empty;
    [ObservableProperty] private string _prodName = string.Empty;
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private string _prodDiscountPercent = "0";
    [ObservableProperty] private string _prodCostPrice = string.Empty;
    [ObservableProperty] private string _prodSellingPrice = string.Empty;
    [ObservableProperty] private string _prodStockQty = string.Empty;
    [ObservableProperty] private string _prodMinStock = "10";
    [ObservableProperty] private string _inventoryStatus = "Add a new product or click Edit on an existing item.";

    public ObservableCollection<Product> ProductsList { get; } = new();
    public ObservableCollection<Category> CategoriesList { get; } = new();

    // --- Reports State (Phase 4) ---
    [ObservableProperty] private decimal _reportTotalRevenue;
    [ObservableProperty] private decimal _reportNetProfit;
    [ObservableProperty] private int _reportTotalInvoices;
    [ObservableProperty] private string _exportStatus = string.Empty;
    public ObservableCollection<TopProductReport> TopSellingProducts { get; } = new();

    // --- Store Settings & Users State ---
    [ObservableProperty] private string _storeName = string.Empty;
    [ObservableProperty] private string _storeAddress = string.Empty;
    [ObservableProperty] private string _storePhone = string.Empty;
    [ObservableProperty] private string _storeFooter = string.Empty;
    [ObservableProperty] private string _settingsStatus = string.Empty;

    [ObservableProperty] private int _editingUserId;
    [ObservableProperty] private string _userFullName = string.Empty;
    [ObservableProperty] private string _userUsername = string.Empty;
    [ObservableProperty] private string _userPassword = string.Empty;
    [ObservableProperty] private string _selectedUserRole = "Cashier";
    [ObservableProperty] private string _userStatus = string.Empty;

    public ObservableCollection<string> UserRoles { get; } = new() { "Cashier", "Admin" };
    public ObservableCollection<User> UsersList { get; } = new();

    public MainViewModel()
    {
        LoadCategories();
        LoadDashboardStats();
    }

    partial void OnDiscountInputChanged(string value) => RecalculateTotal();
    partial void OnDiscountPercentInputChanged(string value) => RecalculateTotal();
    partial void OnPaidInputChanged(string value) => RecalculateBalance();
    partial void OnInventorySearchTextChanged(string value) => LoadInventory();

    // --- Auth Commands ---
    [RelayCommand]
    private void Login()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        var user = db.Users.FirstOrDefault(u =>
            u.Username.ToLower() == LoginUsername.Trim().ToLower() &&
            u.PasswordHash == LoginPassword.Trim());

        if (user == null)
        {
            LoginError = "❌ Username හෝ Password වැරදියි! (Try: admin / admin123)";
            return;
        }

        _currentUserId = user.Id;
        CurrentUserName = user.FullName;
        CurrentUserRole = user.Role;
        LoginError = string.Empty;
        LoginPassword = string.Empty;
        IsLoggedIn = true;

        Navigate(IsAdmin ? "Dashboard" : "POS");
    }

    [RelayCommand]
    private void Logout()
    {
        IsLoggedIn = false;
        LoginUsername = string.Empty;
        LoginPassword = string.Empty;
        CartItems.Clear();
        RecalculateTotal();
    }

    private void LoadCategories()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();
        CategoriesList.Clear();
        foreach (var cat in db.Categories.ToList()) CategoriesList.Add(cat);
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
        var sales = db.Sales.Include(s => s.Items).OrderByDescending(s => s.SaleDate).Take(50).ToList();
        SalesHistory.Clear();
        foreach (var sale in sales) SalesHistory.Add(sale);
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
        foreach (var prod in query.OrderBy(p => p.Name).ToList()) ProductsList.Add(prod);
    }

    private void LoadReports()
    {
        using var db = new AppDbContext();
        var sales = db.Sales.Include(s => s.Items).ToList();
        var products = db.Products.ToDictionary(p => p.Id, p => p.CostPrice);

        ReportTotalInvoices = sales.Count;
        ReportTotalRevenue = sales.Sum(s => s.GrandTotal);

        decimal totalCost = 0;
        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                decimal unitCost = products.TryGetValue(item.ProductId, out var cost) ? cost : 0;
                totalCost += unitCost * item.Quantity;
            }
        }
        ReportNetProfit = ReportTotalRevenue - totalCost;

        var topItems = sales
            .SelectMany(s => s.Items)
            .GroupBy(i => i.ProductName)
            .Select(g => new TopProductReport
            {
                ProductName = g.Key,
                TotalQty = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .Take(10)
            .ToList();

        TopSellingProducts.Clear();
        foreach (var item in topItems) TopSellingProducts.Add(item);
        ExportStatus = string.Empty;
    }

    [RelayCommand]
    private void ExportSalesCsv()
    {
        using var db = new AppDbContext();
        var sales = db.Sales.OrderByDescending(s => s.SaleDate).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("InvoiceNo,Date,PaymentMethod,SubTotal,Discount,GrandTotal");
        foreach (var s in sales)
        {
            sb.AppendLine($"{s.InvoiceNo},{s.SaleDate:yyyy-MM-dd HH:mm},{s.PaymentMethod},{s.SubTotal},{s.Discount},{s.GrandTotal}");
        }

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string fileName = $"SalesReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        string fullPath = Path.Combine(desktop, fileName);
        File.WriteAllText(fullPath, sb.ToString());

        ExportStatus = $"✅ Exported to Desktop: {fileName}";
    }

    [RelayCommand]
    private void Navigate(string page)
    {
        IsDashboardVisible = page == "Dashboard";
        IsPosVisible = page == "POS";
        IsInventoryVisible = page == "Inventory";
        IsSalesVisible = page == "Sales";
        IsReportsVisible = page == "Reports";
        IsSettingsVisible = page == "Settings";

        CurrentPageTitle = page switch
        {
            "Dashboard" => "Dashboard Overview",
            "POS" => "Cashier Billing Terminal",
            "Inventory" => "Inventory & Stock Management",
            "Sales" => "Sales History & Invoices",
            "Reports" => "Analytics & Profit Reports",
            "Settings" => "Store Settings & User Management",
            _ => "Supermarket POS"
        };

        if (IsDashboardVisible) LoadDashboardStats();
        if (IsPosVisible) FilterPosCategory(0);
        if (IsInventoryVisible) LoadInventory();
        if (IsSalesVisible) LoadSalesHistory();
        if (IsReportsVisible) LoadReports();
        if (IsSettingsVisible) LoadSettingsAndUsers();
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
        if (existingItem != null) existingItem.Quantity++;
        else
        {
            CartItems.Add(new CartItem
            {
                ProductId = product.Id,
                Barcode = product.Barcode,
                Name = product.Name,
                UnitPrice = product.SellingPrice,
                DiscountPercent = product.DiscountPercent,
                Quantity = 1
            });
        }

        RecalculateTotal();
        StatusMessage = $"✅ Added: {product.Name}";
        BarcodeInput = string.Empty;
    }

    [RelayCommand]
    private void FilterPosCategory(object? categoryIdObj)
    {
        int categoryId = 0;
        if (categoryIdObj != null) int.TryParse(categoryIdObj.ToString(), out categoryId);

        using var db = new AppDbContext();
        var query = db.Products.AsQueryable();
        if (categoryId > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        PosProducts.Clear();
        foreach (var prod in query.OrderBy(p => p.Name).ToList())
        {
            PosProducts.Add(prod);
        }
    }

    [RelayCommand]
    private void TapProductTile(Product product)
    {
        if (product == null) return;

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
                DiscountPercent = product.DiscountPercent,
                Quantity = 1
            });
        }

        RecalculateTotal();
        StatusMessage = $"✅ Added: {product.Name}";
    }

    [RelayCommand]
    private void NumpadPress(string key)
    {
        if (key == "C")
        {
            PaidInput = string.Empty;
        }
        else if (key == "BACK")
        {
            if (!string.IsNullOrEmpty(PaidInput))
                PaidInput = PaidInput[..^1];
        }
        else if (key == "EXACT")
        {
            PaidInput = GrandTotal.ToString("0.##");
        }
        else
        {
            PaidInput += key;
        }
    }

    [RelayCommand]
    private void QuickCash(string amount)
    {
        PaidInput = amount;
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
        DiscountPercentInput = "0";
        PaidInput = string.Empty;
        RecalculateTotal();
        StatusMessage = "Bill cleared. Ready for next customer.";
    }

    [RelayCommand]
    private void HoldBill()
    {
        if (CartItems.Count == 0)
        {
            StatusMessage = "⚠️ Hold කරන්න බඩු මුකුත් Bill එකේ නෑ!";
            return;
        }

        var held = new HeldBill
        {
            HoldId = $"HOLD-{DateTime.Now:HHmmss}",
            HoldTime = DateTime.Now,
            DiscountInput = DiscountInput,
            DiscountPercentInput = DiscountPercentInput,
            Items = CartItems.ToList()
        };

        HeldBills.Insert(0, held);
        HeldBillsCount = HeldBills.Count;

        CartItems.Clear();
        DiscountInput = "0";
        DiscountPercentInput = "0";
        PaidInput = string.Empty;
        RecalculateTotal();

        StatusMessage = $"⏸ Bill Held ({held.HoldId}). Ready for next customer.";
    }

    [RelayCommand]
    private void OpenHeldBills()
    {
        if (HeldBills.Count == 0)
        {
            StatusMessage = "ℹ️ දැනට Hold කරපු Bills මුකුත් නෑ.";
            return;
        }
        IsHeldBillsOpen = true;
    }

    [RelayCommand]
    private void CloseHeldBills() => IsHeldBillsOpen = false;

    [RelayCommand]
    private void RecallBill(HeldBill held)
    {
        if (held == null) return;

        if (CartItems.Count > 0)
        {
            StatusMessage = "⚠️ දැනට තියෙන Bill එක Clear හෝ Hold කරලා ඉන්න!";
            IsHeldBillsOpen = false;
            return;
        }

        CartItems.Clear();
        foreach (var item in held.Items) CartItems.Add(item);

        DiscountInput = held.DiscountInput;
        DiscountPercentInput = held.DiscountPercentInput;
        PaidInput = string.Empty;
        RecalculateTotal();

        HeldBills.Remove(held);
        HeldBillsCount = HeldBills.Count;
        IsHeldBillsOpen = false;

        StatusMessage = $"📂 Recalled Bill: {held.HoldId}";
    }

    [RelayCommand]
    private void DeleteHeldBill(HeldBill held)
    {
        if (held == null) return;
        HeldBills.Remove(held);
        HeldBillsCount = HeldBills.Count;
        if (HeldBills.Count == 0) IsHeldBillsOpen = false;
    }

    [RelayCommand]
    private void CompleteSale()
    {
        if (CartItems.Count == 0)
        {
            StatusMessage = "⚠️ Bill එකේ බඩු මුකුත් නෑ!";
            return;
        }

        decimal discount = CalculateDiscountAmount(SubTotal);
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
            UserId = _currentUserId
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
        ReceiptService.GenerateAndOpenReceipt(sale, CurrentUserName);

        decimal change = sale.Balance;
        CartItems.Clear();
        DiscountInput = "0";
        DiscountPercentInput = "0";
        PaidInput = string.Empty;
        RecalculateTotal();
        LoadDashboardStats();

        StatusMessage = $"🎉 Sale Saved ({invoiceNo})! Balance: Rs. {change:N2}";
    }

    [RelayCommand]
    private void PrintReceipt(Sale sale)
    {
        if (sale == null) return;
        ReceiptService.GenerateAndOpenReceipt(sale, CurrentUserName);
    }

    // --- Inventory Commands ---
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
        decimal.TryParse(ProdDiscountPercent, out decimal itemDiscount);
        decimal.TryParse(ProdStockQty, out decimal stock);
        decimal.TryParse(ProdMinStock, out decimal minStock);

        using var db = new AppDbContext();

        bool barcodeExists = db.Products.Any(p => p.Barcode == ProdBarcode.Trim() && p.Id != EditingProductId);
        if (barcodeExists)
        {
            InventoryStatus = $"❌ Barcode '{ProdBarcode}' දැනටමත් වෙන බඩුවකට තියෙනවා!";
            return;
        }

        if (EditingProductId == 0)
        {
            db.Products.Add(new Product
            {
                Barcode = ProdBarcode.Trim(),
                Name = ProdName.Trim(),
                CategoryId = SelectedCategory?.Id ?? 1,
                CostPrice = cost,
                SellingPrice = selling,
                DiscountPercent = itemDiscount,
                StockQty = stock,
                MinStockAlert = minStock
            });
            InventoryStatus = $"✅ Added new product: {ProdName}";
        }
        else
        {
            var existing = db.Products.FirstOrDefault(p => p.Id == EditingProductId);
            if (existing != null)
            {
                existing.Barcode = ProdBarcode.Trim();
                existing.Name = ProdName.Trim();
                existing.CategoryId = SelectedCategory?.Id ?? 1;
                existing.CostPrice = cost;
                existing.SellingPrice = selling;
                existing.DiscountPercent = itemDiscount;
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
        ProdDiscountPercent = product.DiscountPercent.ToString();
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
        ProdDiscountPercent = "0";
        ProdStockQty = string.Empty;
        ProdMinStock = "10";
    }

    // --- Store Settings & User Management Commands ---
    private void LoadSettingsAndUsers()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        var store = db.StoreSettings.FirstOrDefault();
        if (store == null)
        {
            store = new StoreSetting();
            db.StoreSettings.Add(store);
            db.SaveChanges();
        }

        StoreName = store.StoreName;
        StoreAddress = store.Address;
        StorePhone = store.Phone;
        StoreFooter = store.FooterMessage;
        SettingsStatus = string.Empty;

        UsersList.Clear();
        foreach (var u in db.Users.OrderBy(u => u.Id).ToList()) UsersList.Add(u);
        UserStatus = string.Empty;
    }

    [RelayCommand]
    private void SaveStoreSettings()
    {
        if (string.IsNullOrWhiteSpace(StoreName))
        {
            SettingsStatus = "⚠️ Store Name එක අනිවාර්යයි!";
            return;
        }

        using var db = new AppDbContext();
        var store = db.StoreSettings.FirstOrDefault();
        if (store == null)
        {
            store = new StoreSetting();
            db.StoreSettings.Add(store);
        }

        store.StoreName = StoreName.Trim();
        store.Address = StoreAddress.Trim();
        store.Phone = StorePhone.Trim();
        store.FooterMessage = StoreFooter.Trim();
        db.SaveChanges();

        SettingsStatus = "✅ Store Settings Saved! (Next receipt will use these details)";
    }

    [RelayCommand]
    private void SaveUser()
    {
        if (string.IsNullOrWhiteSpace(UserFullName) || string.IsNullOrWhiteSpace(UserUsername) || string.IsNullOrWhiteSpace(UserPassword))
        {
            UserStatus = "⚠️ Full Name, Username, සහ Password අනිවාර්යයි!";
            return;
        }

        using var db = new AppDbContext();
        bool exists = db.Users.Any(u => u.Username.ToLower() == UserUsername.Trim().ToLower() && u.Id != EditingUserId);
        if (exists)
        {
            UserStatus = $"❌ Username '{UserUsername}' දැනටමත් තියෙනවා!";
            return;
        }

        if (EditingUserId == 0)
        {
            db.Users.Add(new User
            {
                FullName = UserFullName.Trim(),
                Username = UserUsername.Trim(),
                PasswordHash = UserPassword.Trim(),
                Role = SelectedUserRole
            });
            UserStatus = $"✅ Added user: {UserUsername}";
        }
        else
        {
            var existing = db.Users.FirstOrDefault(u => u.Id == EditingUserId);
            if (existing != null)
            {
                existing.FullName = UserFullName.Trim();
                existing.Username = UserUsername.Trim();
                existing.PasswordHash = UserPassword.Trim();
                existing.Role = SelectedUserRole;
                UserStatus = $"✅ Updated user: {UserUsername}";
            }
        }

        db.SaveChanges();
        ClearUserForm();
        LoadSettingsAndUsers();
    }

    [RelayCommand]
    private void EditUser(User user)
    {
        if (user == null) return;
        EditingUserId = user.Id;
        UserFullName = user.FullName;
        UserUsername = user.Username;
        UserPassword = user.PasswordHash;
        SelectedUserRole = user.Role;
        UserStatus = $"✏️ Editing: {user.Username}";
    }

    [RelayCommand]
    private void DeleteUser(User user)
    {
        if (user == null) return;
        if (user.Id == _currentUserId)
        {
            UserStatus = "❌ දැනට log වෙලා ඉන්න account එක delete කරන්න බෑ!";
            return;
        }

        using var db = new AppDbContext();
        var existing = db.Users.FirstOrDefault(u => u.Id == user.Id);
        if (existing != null)
        {
            db.Users.Remove(existing);
            db.SaveChanges();
            UserStatus = $"🗑️ Deleted user: {user.Username}";
            LoadSettingsAndUsers();
        }
    }

    [RelayCommand]
    private void ClearUserForm()
    {
        EditingUserId = 0;
        UserFullName = string.Empty;
        UserUsername = string.Empty;
        UserPassword = string.Empty;
        SelectedUserRole = "Cashier";
    }

    private decimal CalculateDiscountAmount(decimal subTotal)
    {
        decimal.TryParse(DiscountInput, out decimal fixedDiscount);
        decimal.TryParse(DiscountPercentInput, out decimal percent);

        decimal percentDiscount = subTotal * (percent / 100m);
        decimal totalDiscount = fixedDiscount + percentDiscount;

        if (totalDiscount < 0) totalDiscount = 0;
        if (totalDiscount > subTotal) totalDiscount = subTotal;
        return Math.Round(totalDiscount, 2);
    }

    private void RecalculateTotal()
    {
        SubTotal = CartItems.Sum(i => i.LineTotal);
        decimal discount = CalculateDiscountAmount(SubTotal);
        GrandTotal = SubTotal - discount;
        RecalculateBalance();
    }

    private void RecalculateBalance()
    {
        decimal.TryParse(PaidInput, out decimal paid);
        BalanceAmount = paid >= GrandTotal ? paid - GrandTotal : 0;
    }
}