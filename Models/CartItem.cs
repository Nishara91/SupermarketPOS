using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SupermarketPOS.Models;

public partial class CartItem : ObservableObject
{
    public int ProductId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; } = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LineTotal))]
    [NotifyPropertyChangedFor(nameof(DiscountAmount))]
    private decimal _quantity = 1;

    public decimal DiscountAmount => Math.Round((UnitPrice * Quantity) * (DiscountPercent / 100m), 2);
    public decimal LineTotal => (UnitPrice * Quantity) - DiscountAmount;
    public string PriceInfo => DiscountPercent > 0
        ? $"Rs. {UnitPrice:N2} (-{DiscountPercent:0.##}%)"
        : $"Rs. {UnitPrice:N2}";
}