using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using SupermarketPOS.Data;
using SupermarketPOS.Models;

namespace SupermarketPOS.Services;

public static class ReceiptService
{
    public static void GenerateAndOpenReceipt(Sale sale, string cashierName)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        using var db = new AppDbContext();
        var store = db.StoreSettings.FirstOrDefault() ?? new StoreSetting();

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string folder = Path.Combine(desktop, "SupermarketPOS_Receipts");
        Directory.CreateDirectory(folder);

        string filePath = Path.Combine(folder, $"{sale.InvoiceNo}.pdf");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                // 80mm Thermal Receipt Width (~226 points)
                page.ContinuousSize(226, Unit.Point);
                page.Margin(10);
                page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Lato"));

                page.Content().Column(col =>
                {
                    // Dynamic Store Header
                    col.Item().AlignCenter().Text(store.StoreName).Bold().FontSize(11);
                    if (!string.IsNullOrWhiteSpace(store.Address))
                        col.Item().AlignCenter().Text(store.Address).FontSize(7.5f);
                    if (!string.IsNullOrWhiteSpace(store.Phone))
                        col.Item().AlignCenter().Text($"Tel: {store.Phone}").FontSize(7.5f);

                    col.Item().PaddingVertical(4).LineHorizontal(0.5f);

                    // Invoice Info
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Inv: {sale.InvoiceNo}").FontSize(7.5f);
                        row.AutoItem().Text($"{sale.SaleDate:yyyy-MM-dd HH:mm}").FontSize(7.5f);
                    });
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Cashier: {cashierName}").FontSize(7.5f);
                        row.AutoItem().Text($"Pay: {sale.PaymentMethod}").FontSize(7.5f);
                    });

                    col.Item().PaddingVertical(4).LineHorizontal(0.5f);

                    // Items Table
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.ConstantColumn(28);
                            columns.ConstantColumn(52);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Item").Bold();
                            header.Cell().AlignCenter().Text("Qty").Bold();
                            header.Cell().AlignRight().Text("Total").Bold();
                            header.Cell().ColumnSpan(3).PaddingTop(2).LineHorizontal(0.5f);
                        });

                        foreach (var item in sale.Items)
                        {
                            table.Cell().PaddingTop(3).Column(c =>
                            {
                                c.Item().Text(item.ProductName).SemiBold();
                                c.Item().Text($"@ {item.UnitPrice:N2}").FontSize(6.5f);
                            });
                            table.Cell().PaddingTop(3).AlignCenter().Text($"{item.Quantity:0.##}");
                            table.Cell().PaddingTop(3).AlignRight().Text($"{item.LineTotal:N2}");
                        }
                    });

                    col.Item().PaddingVertical(4).LineHorizontal(0.5f);

                    // Totals
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text("Subtotal:");
                        r.AutoItem().Text($"Rs. {sale.SubTotal:N2}");
                    });
                    if (sale.Discount > 0)
                    {
                        col.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Discount:");
                            r.AutoItem().Text($"- Rs. {sale.Discount:N2}");
                        });
                    }
                    col.Item().PaddingTop(2).Row(r =>
                    {
                        r.RelativeItem().Text("GRAND TOTAL:").Bold().FontSize(9.5f);
                        r.AutoItem().Text($"Rs. {sale.GrandTotal:N2}").Bold().FontSize(9.5f);
                    });
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text("Paid:");
                        r.AutoItem().Text($"Rs. {sale.PaidAmount:N2}");
                    });
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text("Balance (Change):").SemiBold();
                        r.AutoItem().Text($"Rs. {sale.Balance:N2}").SemiBold();
                    });

                    col.Item().PaddingVertical(6).LineHorizontal(0.5f);

                    // Dynamic Footer
                    col.Item().AlignCenter().Text(store.FooterMessage).Bold().FontSize(8);
                    col.Item().AlignCenter().Text("Powered by SupermarketPOS Pro").FontSize(6.5f);
                });
            });
        }).GeneratePdf(filePath);

        // Open PDF automatically
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true
            });
        }
        catch { }
    }
}