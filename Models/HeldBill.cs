using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketPOS.Models;

public class HeldBill
{
    public string HoldId { get; set; } = string.Empty;
    public DateTime HoldTime { get; set; } = DateTime.Now;
    public string DiscountInput { get; set; } = "0";
    public string DiscountPercentInput { get; set; } = "0";
    public List<CartItem> Items { get; set; } = new();

    public int ItemCount => Items.Count;
    public decimal TotalAmount => Items.Sum(i => i.LineTotal);
}