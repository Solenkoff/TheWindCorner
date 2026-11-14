namespace TheWindCorner.Services.Common.Utilities
{
    using System.ComponentModel.DataAnnotations;

    public static class BasicModelValidator
    {
        public static bool IsValid(object? model)
        {
            if (model == null)
            {
                return false;
            }

            ValidationContext validationContext = new(model);

            return Validator.TryValidateObject(
                model,
                validationContext,
                validationResults: null,
                validateAllProperties: true);
        }
    }
}