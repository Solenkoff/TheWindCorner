namespace TheWindCorner.Web.ViewModels.WantedItem
{
    using TheWindCorner.Web.ViewModels.Shared;

    public class WantedItemCatalogViewModel
    {

        public PaginationViewModel Pagination { get; set; } = new();

        public IEnumerable<WantedItemCardViewModel> Items { get; set; }
            = new List<WantedItemCardViewModel>();


    }

}