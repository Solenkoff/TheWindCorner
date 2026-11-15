namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Item;     
    using TheWindCorner.Web.ViewModels.Shared;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Item.Enums;
    using TheWindCorner.Services.Core.Data.Item.Request;
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.Shared.Request;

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


        [HttpGet]
        public IActionResult Create()
        {
            ItemFormInputModel model = new ItemFormInputModel();

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> Create(ItemFormInputModel inputModel)
        {
            if (!ModelState.IsValid)
            {
                return View(inputModel);
            }

            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            var request = new CreateItemRequestModel
            {
                Category = inputModel.Category,
                ItemType = inputModel.ItemType,
                Title = inputModel.Title,
                Brand = inputModel.Brand,
                Model = inputModel.Model,
                Size = inputModel.Size,
                Year = inputModel.Year,
                Price = inputModel.Price!.Value,
                Description = inputModel.Description,
                CreatedById = userId.Value
            };

            CreateItemResponseModel response;

            try
            {
                foreach (var image in inputModel.Images ?? new List<IFormFile>())
                {
                    request.Images.Add(new ImageUploadRequestModel
                    {
                        FileName = image.FileName,
                        Length = image.Length,
                        Content = image.OpenReadStream()
                    });
                }

                response = await this.itemService.CreateItemAsync(request);
            }
            finally
            {
                foreach (var image in request.Images)
                {
                    await image.Content.DisposeAsync();
                }
            }

            switch (response.Status)
            {
                case ItemServiceStatus.Success:
                    return RedirectToAction(nameof(Details),
                        new { id = response.ItemId });

                case ItemServiceStatus.InvalidCategory:
                    ModelState.AddModelError(nameof(inputModel.Category),
                        "Please select a valid category.");
                    break;

                case ItemServiceStatus.InvalidItemType:
                    ModelState.AddModelError(nameof(inputModel.ItemType),
                        "Please select a valid item type for the selected category.");
                    break;

                case ItemServiceStatus.InvalidImage:
                    ModelState.AddModelError(nameof(inputModel.Images),
                        response.ErrorMessage ?? "Invalid image.");
                    break;

                case ItemServiceStatus.UserNotFound:
                    return Challenge();

                case ItemServiceStatus.ImageUploadFailed:
                    ModelState.AddModelError(nameof(inputModel.Images),
                        "Image upload failed. Please try again.");
                    break;

                case ItemServiceStatus.PersistenceFailed:
                    ModelState.AddModelError(string.Empty,
                        "The listing could not be saved. Please try again.");
                    break;

                default:
                    ModelState.AddModelError(string.Empty,
                        "The listing could not be created. Please check your input.");
                    break;
            }

            return View(inputModel);
        }


    }
}