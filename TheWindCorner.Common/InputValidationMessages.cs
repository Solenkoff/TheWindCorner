namespace TheWindCorner.Common
{

    public static class InputValidationMessages
    {
        public static class User
        {
            public const string PasswordLengthMessage = "Password must be between {2} and {1} characters long.";

            public const string PasswordConfirmationMessage = "Password and confirmation password must match.";
        }

        public static class Item
        {
            public const string CategoryRequiredMessage = "Please select a category.";

            public const string ItemTypeRequiredMessage = "Please select an item type.";

            public const string TitleRequiredMessage = "Please enter a title.";

            public const string TitleLengthMessage = "Title must be between {2} and {1} characters.";
            
            public const string BrandMaxLengthMessage = "Brand must be {1} characters or fewer.";

            public const string ModelMaxLengthMessage = "Model must be {1} characters or fewer.";

            public const string SizeMaxLengthMessage = "Size must be {1} characters or fewer.";

            public const string PriceRequiredMessage = "Please enter a price.";

            public const string PriceRangeMessage = "Price must be between {1} and {2} euros.";

            public const string DescriptionRequiredMessage = "Please enter a description.";

            public const string DescriptionLengthMessage = "Description must be between {2} and {1} characters.";

            public const string InvalidCategoryMessage = "Please select a valid category.";

            public const string InvalidItemTypeMessage = "Please select a valid item type for the selected category.";
        }

        public static class WantedItem
        {
            public const string CategoryRequiredMessage = "Please select a category.";

            public const string InvalidCategoryMessage = "Please select a valid category.";

            public const string TitleRequiredMessage = "Please enter a title.";

            public const string TitleLengthMessage = "Title must be between {2} and {1} characters.";

            public const string DescriptionRequiredMessage = "Please enter a description.";

            public const string DescriptionLengthMessage = "Description must be between {2} and {1} characters.";
        }

        public static class Image
        {
            public const string MaxImageCountMessage = "You can upload up to {0} images.";

            public const string MaxFileSizeMessage = "Each image must be {0} MB or smaller.";

            public const string InvalidImageFormatMessage = "Only JPEG, PNG and WebP images are supported.";

            public const string InvalidImageMessage = "Please upload a valid image.";
        }

    }

}
