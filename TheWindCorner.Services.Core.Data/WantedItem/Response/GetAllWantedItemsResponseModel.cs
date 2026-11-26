namespace TheWindCorner.Services.Core.Data.WantedItem.Response
{

    public class GetAllWantedItemsResponseModel
    {
        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string Title { get; set; } = null!;

        public DateTime DateAdded { get; set; }

        public bool IsFulfilled { get; set; }

        public string? ImagePath { get; set; }

    }

}