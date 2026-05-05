using System.ComponentModel.DataAnnotations;

namespace DavesShopAPI.Attributes
{
    public class OptionalUrlAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return ValidationResult.Success;
            }

            var urlAttribute = new UrlAttribute();
            if (!urlAttribute.IsValid(value))
            {
                return new ValidationResult(ErrorMessage ?? "Must be a valid URL");
            }

            return ValidationResult.Success;
        }
    }
}
