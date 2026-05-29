namespace DavesShopAPI.xUnit.Tests.Models
{
    public class CheckoutRequest
    {
        public string ShippingAddress { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
    }
}

