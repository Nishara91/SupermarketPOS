using CommunityToolkit.Mvvm.ComponentModel;

namespace SupermarketPOS.Models;

public partial class CartItem : ObservableObject
{
    public int ProductId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LineTotal))]
    private decimal _quantity = 1;

    public decimal LineTotal => UnitPrice * Quantity;
}