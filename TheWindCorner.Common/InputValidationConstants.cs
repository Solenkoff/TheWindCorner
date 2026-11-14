namespace TheWindCorner.Common
{

    public static class InputValidationConstants
    {

        public static class User
        {
            public const int PasswordMinLength = 6;
            public const int PasswordMaxLength = 100;

        }

        public static class Image
        {
            public const int ItemMaxImageCount = 5;

            public const long MaxFileSize = 5 * 1024 * 1024;

            public static readonly IReadOnlyCollection<string> AllowedExtensions =
                Array.AsReadOnly(new[] { ".jpg", ".jpeg", ".png", ".webp" });
        }

    }
}
