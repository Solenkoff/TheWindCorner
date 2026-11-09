namespace TheWindCorner.Services.Core.Data.Item.Response
{

    public class GetAllItemsResponseModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public decimal Price { get; set; }

        public DateTime DateAdded { get; set; }

        public string? ImagePath { get; set; }

        public bool IsSold { get; set; }

    }

}