namespace DavesShopAPI.Models
{
    public class DeleteCategoryResult
    {
        public bool Success { get; set; }
        public DeleteCategoryFailureReason? FailureReason { get; set; }

        public static DeleteCategoryResult Successful() => new DeleteCategoryResult { Success = true };
        public static DeleteCategoryResult NotFound() => new DeleteCategoryResult { Success = false, FailureReason = DeleteCategoryFailureReason.NotFound };
        public static DeleteCategoryResult HasProducts() => new DeleteCategoryResult { Success = false, FailureReason = DeleteCategoryFailureReason.HasProducts };
    }

    public enum DeleteCategoryFailureReason
    {
        NotFound,
        HasProducts
    }
}
