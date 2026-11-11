namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Item;     
    using TheWindCorner.Web.ViewModels.Shared;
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

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            GetItemDetailsResponseModel? item =
                await this.itemService.GetItemDetailsAsync(id);

            if (item == null)
            {
                return NotFound();
            }

            ItemDetailsViewModel viewModel = new ItemDetailsViewModel
            {
                Id = item.Id,
                Category = item.Category,
                ItemType = item.ItemType,
                Title = item.Title,
                Brand = string.IsNullOrWhiteSpace(item.Brand) ? "-" : item.Brand,
                Model = string.IsNullOrWhiteSpace(item.Model) ? "-" : item.Model,
                Size = string.IsNullOrWhiteSpace(item.Size) ? "-" : item.Size,
                Year = item.Year?.ToString() ?? "-",
                Price = item.Price.ToString("F0"),
                Description = item.Description,
                DateAdded = item.DateAdded.ToString("dd.MM.yyyy"),
                IsSold = item.IsSold,
                CreatedById = item.CreatedById,
                SellerUserName = item.SellerUserName,
                SellerProfileImagePath = item.SellerProfileImagePath,
                IsOwner = this.GetUserId() == item.CreatedById,
                Gallery = new ImageGalleryViewModel
                {
                    ImagePaths = item.ImagePaths,
                    AltText = item.Title,
                    IsPortrait = true,
                    IsSold = item.IsSold
                }
            };

            return View(viewModel);
        }

    }
}