namespace SupermarketPOS.Models;

public class StoreSetting
{
    public int Id { get; set; } = 1;
    public string StoreName { get; set; } = "SUPERMARKET POS PRO";
    public string Address { get; set; } = "No. 123, Main Street, Colombo";
    public string Phone { get; set; } = "011-2345678";
    public string FooterMessage { get; set; } = "Thank you for shopping with us! Come again!";
}