namespace DavesShopAPI.Models
{
    public class CheckoutRequest
    {
        public required string ShippingAddress { get; set; }
        public required string PaymentMethod { get; set; }
    }
}
