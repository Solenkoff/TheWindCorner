namespace TheWindCorner.Web.ViewModels.WantedItem
{

    public class WantedItemCatalogViewModel
    {
        public IEnumerable<WantedItemCardViewModel> Items { get; set; }
            = new List<WantedItemCardViewModel>();

    }

}