namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Item;     
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Item.Response;

    public class ItemController : BaseController
    {
        private readonly IItemService itemService;

        public ItemController(IItemService itemService)
        {
            this.itemService = itemService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? category)
        {
            IEnumerable<GetAllItemsResponseModel> items =
                await this.itemService.GetAllItemsAsync(category);

            ItemCatalogViewModel viewModel = new ItemCatalogViewModel
            {
                Category = category,
                Items = items.Select(i => new ItemCardViewModel
                {
                    Id = i.Id,
                    Title = i.Title,
                    Price = i.Price.ToString("F0"),
                    ImagePath = string.IsNullOrWhiteSpace(i.ImagePath) 
                        ? "/images/no-image-provided.png" 
                        : i.ImagePath,
                    DateAdded = i.DateAdded.ToString("dd.MM.yyyy"),
                    IsSold = i.IsSold
                }).ToList()
            };

            return View(viewModel);
        }
    }
}