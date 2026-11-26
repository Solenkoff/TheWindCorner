namespace TheWindCorner.Services.Core.Data.WantedItem.Response
{

    public class GetWantedItemDetailsResponseModel
    {
        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        public DateTime DateAdded { get; set; }

        public bool IsFulfilled { get; set; }

        public Guid CreatedById { get; set; }

        public string AuthorUserName { get; set; } = null!;

        public string? AuthorProfileImagePath { get; set; }

        public List<string> ImagePaths { get; set; } = new();

    }

}