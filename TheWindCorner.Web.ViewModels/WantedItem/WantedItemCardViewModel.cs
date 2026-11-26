namespace TheWindCorner.Web.ViewModels.WantedItem
{

    public class WantedItemCardViewModel
    {
        public Guid Id { get; set; }

        public string Category { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string DateAdded { get; set; } = null!;

        public bool IsFulfilled { get; set; }

        public string ImagePath { get; set; } = null!;

    }

}