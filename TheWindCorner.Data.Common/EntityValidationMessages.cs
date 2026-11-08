namespace TheWindCorner.Data.Common
{

    public static class EntityValidationMessages
    {
        public static class Item
        {
            public const string TitleMinLengthMessage = "Title must be at least {1} characters.";
            public const string TitleMaxLengthMessage = "Title must be {1} characters or fewer.";

            public const string DescriptionMinLengthMessage = "Description must be at least {1} characters.";
            public const string DescriptionMaxLengthMessage = "Description must be {1} characters or fewer.";

            public const string YearValidationMessage = "Year must be between {0} and {1}.";
        }

        public static class WantedItem
        {
            public const string TitleMinLengthMessage = "Title must be at least {1} characters.";
            public const string TitleMaxLengthMessage = "Title must be {1} characters or fewer.";

            public const string DescriptionMinLengthMessage = "Description must be at least {1} characters.";
            public const string DescriptionMaxLengthMessage = "Description must be {1} characters or fewer.";
        }

        public static class User
        {
            public const string FirstNameMinLengthMessage = "First name must be at least {1} characters.";
            public const string FirstNameMaxLengthMessage = "First name must be {1} characters or fewer.";

            public const string LastNameMinLengthMessage = "Last name must be at least {1} characters.";
            public const string LastNameMaxLengthMessage = "Last name must be {1} characters or fewer.";

            public const string UserNameRequiredMessage = "Please enter a username.";

            public const string UserNameLengthMessage = "Username must be between {2} and {1} characters.";

            public const string UserNameRegexMessage = "Username can contain letters, numbers, underscores and hyphens only.";
        }

        public static class Spot
        {
            public const string NameMinLengthMessage = "Name must be at least {1} characters.";
            public const string NameMaxLengthMessage = "Name must be {1} characters or fewer.";

            public const string DescriptionMinLengthMessage = "Description must be at least {1} characters.";
            public const string DescriptionMaxLengthMessage = "Description must be {1} characters or fewer.";

            public const string LatitudeValidationMessage = "Latitude must be between {1} and {2} degrees.";

            public const string LongitudeValidationMessage = "Longitude must be between {1} and {2} degrees.";
        }

        public static class Event
        {
            public const string TitleMinLengthMessage = "Title must be at least {1} characters.";
            public const string TitleMaxLengthMessage = "Title must be {1} characters or fewer.";

            public const string ShortDescriptionMinLengthMessage = "Short description must be at least {1} characters.";
            public const string ShortDescriptionMaxLengthMessage = "Short description must be {1} characters or fewer.";

            public const string FullDescriptionMinLengthMessage = "Full description must be at least {1} characters.";
            public const string FullDescriptionMaxLengthMessage = "Full description must be {1} characters or fewer.";

            public const string LocationMinLengthMessage = "Location must be at least {1} characters.";
            public const string LocationMaxLengthMessage = "Location must be {1} characters or fewer.";

            public const string EndDateMustBeAfterStartDateMessage = "Event end time must be after the start time.";
        }

        public static class BlogPost
        {
            public const string TitleMinLengthMessage = "Title must be at least {1} characters.";
            public const string TitleMaxLengthMessage = "Title must be {1} characters or fewer.";

            public const string ShortTextMinLengthMessage = "Short text must be at least {1} characters.";
            public const string ShortTextMaxLengthMessage = "Short text must be {1} characters or fewer.";

            public const string FullTextMinLengthMessage = "Full text must be at least {1} characters.";
            public const string FullTextMaxLengthMessage = "Full text must be {1} characters or fewer.";
        }

        public static class Comment
        {
            public const string ContentMinLengthMessage = "Comment must be at least {1} characters.";
            public const string ContentMaxLengthMessage = "Comment must be {1} characters or fewer.";
        }
    }

}
