namespace DavesShopAPI.Models
{
    public class SalesReportRequest
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string GroupBy { get; set; } = "month"; // "month", "year", "day"
    }
}
