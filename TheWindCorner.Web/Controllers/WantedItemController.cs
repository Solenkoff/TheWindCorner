namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Authorization;

    using TheWindCorner.Web.ViewModels.WantedItem;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;

    public class WantedItemController : BaseController
    {
        private readonly IWantedItemService wantedItemService;

        public WantedItemController(IWantedItemService wantedItemService)
        {
            this.wantedItemService = wantedItemService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            IEnumerable<GetAllWantedItemsResponseModel> items =
                await this.wantedItemService.GetAllWantedItemsAsync();

            WantedItemCatalogViewModel viewModel = new WantedItemCatalogViewModel
            {
                Items = items.Select(wi => new WantedItemCardViewModel
                {
                    Id = wi.Id,
                    Category = wi.Category,
                    Title = wi.Title,
                    ImagePath = string.IsNullOrWhiteSpace(wi.ImagePath)
                        ? "/images/no-image-provided.png"
                        : wi.ImagePath,
                    DateAdded = wi.DateAdded.ToString("dd.MM.yyyy"),
                    IsFulfilled = wi.IsFulfilled
                }).ToList()
            };

            return View(viewModel);
        }
    }
}