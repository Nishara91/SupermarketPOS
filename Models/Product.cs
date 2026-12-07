using System;

namespace SupermarketPOS.Models;

public class Product
{
    public int Id { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal DiscountPercent { get; set; } = 0;
    public decimal StockQty { get; set; } // Loose items (kg/g) වලට decimal දැම්මා
    public decimal MinStockAlert { get; set; } = 10;
    public DateTime? ExpiryDate { get; set; }
    public bool IsLooseItem { get; set; } // කිලෝ/ග්‍රෑම් වලින් විකුණන බඩුද?
}