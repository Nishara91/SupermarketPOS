using System;
using System.Diagnostics;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SupermarketPOS.Models;

namespace SupermarketPOS.Services;

public static class ReceiptService
{
    static ReceiptService()
    {
        // QuestPDF Community License (Free)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static string GenerateAndOpenReceipt(Sale sale, string cashierName)
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string folder = Path.Combine(desktop, "SupermarketPOS_Receipts");
        Directory.CreateDirectory(folder);

        string filePath = Path.Combine(folder, $"{sale.InvoiceNo}.pdf");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                // 80mm Thermal Paper (Continuous Roll)
                page.ContinuousSize(80, Unit.Millimetre);
                page.Margin(4, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontSize(8.5f).FontColor(Colors.Black));

                page.Content().Column(col =>
                {
                    col.Spacing(3);

                    // Store Header
                    col.Item().AlignCenter().Text("SUPERMARKET POS PRO").Bold().FontSize(12);
                    col.Item().AlignCenter().Text("No. 123, Main Street, Colombo").FontSize(8);
                    col.Item().AlignCenter().Text("Tel: 011-2345678").FontSize(8);
                    col.Item().PaddingVertical(2).LineHorizontal(0.8f);

                    // Invoice Details
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Inv: {sale.InvoiceNo}").FontSize(8);
                        row.AutoItem().Text($"{sale.SaleDate:yyyy-MM-dd HH:mm}").FontSize(8);
                    });
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Cashier: {cashierName}").FontSize(8);
                        row.AutoItem().Text($"Pay: {sale.PaymentMethod}").FontSize(8);
                    });
                    col.Item().PaddingVertical(2).LineHorizontal(0.8f);

                    // Items Table Header
                    col.Item().Row(row =>
                    {
                        row.RelativeItem(3).Text("Item").Bold();
                        row.RelativeItem(1).AlignCenter().Text("Qty").Bold();
                        row.RelativeItem(2).AlignRight().Text("Total").Bold();
                    });
                    col.Item().LineHorizontal(0.5f);

                    // Items List
                    foreach (var item in sale.Items)
                    {
                        col.Item().Text(item.ProductName).SemiBold();
                        col.Item().Row(row =>
                        {
                            row.RelativeItem(3).Text($"  @ {item.UnitPrice:N2}").FontSize(7.5f);
                            row.RelativeItem(1).AlignCenter().Text($"{item.Quantity:0.##}");
                            row.RelativeItem(2).AlignRight().Text($"{item.LineTotal:N2}");
                        });
                    }

                    col.Item().PaddingVertical(2).LineHorizontal(0.8f);

                    // Totals
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Subtotal:");
                        row.AutoItem().Text($"Rs. {sale.SubTotal:N2}");
                    });

                    if (sale.Discount > 0)
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Discount:");
                            row.AutoItem().Text($"- Rs. {sale.Discount:N2}");
                        });
                    }

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("GRAND TOTAL:").Bold().FontSize(10);
                        row.AutoItem().Text($"Rs. {sale.GrandTotal:N2}").Bold().FontSize(10);
                    });

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Paid:");
                        row.AutoItem().Text($"Rs. {sale.PaidAmount:N2}");
                    });

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Balance (Change):").Bold();
                        row.AutoItem().Text($"Rs. {sale.Balance:N2}").Bold();
                    });

                    col.Item().PaddingVertical(4).LineHorizontal(0.8f);

                    // Footer
                    col.Item().AlignCenter().Text("Thank you! Come again.").Bold().FontSize(9);
                    col.Item().AlignCenter().Text("Software by SupermarketPOS Pro").FontSize(7);
                });
            });
        }).GeneratePdf(filePath);

        // Windows & macOS දෙකේම Default PDF Viewer එකෙන් Auto Open කරමු
        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });

        return filePath;
    }
}