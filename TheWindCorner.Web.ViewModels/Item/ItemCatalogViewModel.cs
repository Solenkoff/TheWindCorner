namespace TheWindCorner.Web.ViewModels.Item
{
    using TheWindCorner.Web.ViewModels.Shared;


    public class ItemCatalogViewModel
    {
        public IEnumerable<ItemCardViewModel> Items { get; set; }
            = new List<ItemCardViewModel>();

        public string? Category { get; set; }

        public PaginationViewModel Pagination { get; set; } = new();

    }

}