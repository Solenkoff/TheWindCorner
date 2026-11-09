namespace TheWindCorner.Web.ViewModels.Item
{

    public class ItemCardViewModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string Price { get; set; } = null!;

        public string ImagePath { get; set; } = null!;

        public string DateAdded { get; set; } = null!;

        public bool IsSold { get; set; }

    }

}