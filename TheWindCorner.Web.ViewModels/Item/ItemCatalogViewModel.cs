namespace TheWindCorner.Web.ViewModels.Item
{

    public class ItemCatalogViewModel
    {
        public IEnumerable<ItemCardViewModel> Items { get; set; }
            = new List<ItemCardViewModel>();

        public string? Category { get; set; }

    }

}