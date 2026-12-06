using System;
using System.Collections.Generic;

namespace SupermarketPOS.Models;

public class Sale
{
    public int Id { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; } = DateTime.Now;
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Balance { get; set; }
    public string PaymentMethod { get; set; } = "Cash"; // Cash, Card, Split
    public int UserId { get; set; }
    public User? User { get; set; }
    public List<SaleItem> Items { get; set; } = new();
}