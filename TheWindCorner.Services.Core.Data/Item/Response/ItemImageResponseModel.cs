namespace TheWindCorner.Services.Core.Data.Item.Response
{
    public class ItemImageResponseModel
    {
        public Guid Id { get; set; }

        public string Path { get; set; } = null!;

        public int DisplayOrder { get; set; }

    }

}