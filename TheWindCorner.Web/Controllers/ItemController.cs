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
    using TheWindCorner.Services.Core.Data.Shared.Response;

    using static TheWindCorner.Common.RoleConstants;
    using static TheWindCorner.Common.PaginationConstants;

    public class ItemController : BaseController
    {
        private readonly IItemService itemService;

        public ItemController(IItemService itemService)
        {
            this.itemService = itemService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? category, int page = DefaultPage)
        {
            PagedResult<GetAllItemsResponseModel> result =
                await this.itemService.GetAllItemsAsync(category, page);

            ItemCatalogViewModel viewModel = new ItemCatalogViewModel
            {
                Category = category,

                Items = result.Items.Select(i => new ItemCardViewModel
                {
                    Id = i.Id,
                    Title = i.Title,
                    Price = i.Price.ToString("F0"),
                    ImagePath = string.IsNullOrWhiteSpace(i.ImagePath)
                        ? "/images/no-image-provided.png"
                        : i.ImagePath,
                    DateAdded = i.DateAdded.ToString("dd.MM.yyyy"),
                    IsSold = i.IsSold
                }).ToList(),

                Pagination = new PaginationViewModel
                {
                    CurrentPage = result.CurrentPage,
                    PageSize = result.PageSize,
                    TotalItems = result.TotalItems
                }
            };

            if (!string.IsNullOrWhiteSpace(category))
            {
                viewModel.Pagination.RouteValues["category"] = category;
            }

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
                    StatusLabel = item.IsSold ? "SOLD" : null
                }
            };

            Guid? userId = this.GetUserId();

            if (userId.HasValue && !viewModel.IsOwner)
            {
                viewModel.IsFavorited = await this.itemService
                    .IsItemFavoritedAsync(id, userId.Value);
            }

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
                    return RedirectToAction(nameof(Details), new { id = response.ItemId });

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

                case ItemServiceStatus.UserNotFound: return Challenge();

                case ItemServiceStatus.ImageUploadFailed:
                    ModelState.AddModelError(nameof(inputModel.Images),
                        "Image upload failed. Please try again.");
                    break;

                case ItemServiceStatus.PersistenceFailed:
                    ModelState.AddModelError(string.Empty,
                        "The listing could not be saved. Please try again.");
                    break;

                default: ModelState.AddModelError(string.Empty,
                        "The listing could not be created. Please check your input.");
                    break;

            }

            return View(inputModel);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            var response = await this.itemService
                .GetItemForEditAsync(id, userId.Value);

            if (response.Status == ItemServiceStatus.ItemNotFound)
            {
                return NotFound();
            }

            if (response.Status == ItemServiceStatus.Forbidden)
            {
                return Forbid();
            }

            var inputModel = new ItemFormInputModel
            {
                Id = response.Id,
                Category = response.Category,
                ItemType = response.ItemType,
                Title = response.Title,
                Brand = response.Brand,
                Model = response.Model,
                Size = response.Size,
                Year = response.Year,
                Price = response.Price,
                Description = response.Description,

                ExistingImages = response.Images
                    .Select(img => new ItemFormImageViewModel
                    {
                        Id = img.Id,
                        Path = img.Path
                    })
                    .ToList(),

                ExistingImageIds = response.Images
                    .Select(img => img.Id)
                    .ToList(),

                ImageOrder = response.Images
                    .Select(img => $"existing:{img.Id}")
                    .ToList()
            };

            return View(inputModel);
        }

        [HttpPost]
        public async Task<IActionResult> Edit([FromRoute] Guid id, ItemFormInputModel inputModel)
        {
            if (inputModel.Id != id)
            {
                return BadRequest();
            }

            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return await this.RedisplayEditFormAsync(
                    id, userId.Value, inputModel);
            }

            var request = new EditItemRequestModel
            {
                Id = id,
                UserId = userId.Value,
                Category = inputModel.Category,
                ItemType = inputModel.ItemType,
                Title = inputModel.Title,
                Brand = inputModel.Brand,
                Model = inputModel.Model,
                Size = inputModel.Size,
                Year = inputModel.Year,
                Price = inputModel.Price!.Value,
                Description = inputModel.Description,
                ExistingImageIds = inputModel.ExistingImageIds ?? new(),
                ImageOrder = inputModel.ImageOrder ?? new()
            };

            EditItemResponseModel response;

            try
            {
                foreach (var image in inputModel.Images ?? new())
                {
                    request.Images.Add(new ImageUploadRequestModel
                    {
                        FileName = image.FileName,
                        Length = image.Length,
                        Content = image.OpenReadStream()
                    });
                }

                response = await this.itemService.EditItemAsync(request);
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
                    return RedirectToAction(nameof(Details), new { id });

                case ItemServiceStatus.ItemNotFound:
                    return NotFound();

                case ItemServiceStatus.Forbidden:
                    return Forbid();

                case ItemServiceStatus.InvalidCategory:
                    ModelState.AddModelError(
                        nameof(inputModel.Category),
                        "Please select a valid category.");
                    break;

                case ItemServiceStatus.InvalidItemType:
                    ModelState.AddModelError(
                        nameof(inputModel.ItemType),
                        "Please select a valid item type for this category.");
                    break;

                case ItemServiceStatus.InvalidImage:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        response.ErrorMessage ?? "Invalid images.");
                    break;

                case ItemServiceStatus.ImageUploadFailed:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        "Image upload failed. Please try again.");
                    break;

                case ItemServiceStatus.PersistenceFailed:
                    ModelState.AddModelError(
                        string.Empty,
                        "Unable to save the changes. Please try again.");
                    break;

                default:
                    ModelState.AddModelError(
                        string.Empty,
                        "Unable to update the listing.");
                    break;
            }

            return await this.RedisplayEditFormAsync(
                id, userId.Value, inputModel);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            GetItemDetailsResponseModel? item =
                await this.itemService.GetItemDetailsAsync(id);

            if (item == null)
            {
                return NotFound();
            }

            if (item.CreatedById != userId.Value
                && !this.IsPrivilegedUser())
            {
                return Forbid();
            }

            return View(item);
        }

        [HttpPost]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ItemServiceStatus status =
                await this.itemService.DeleteItemAsync(
                    id,
                    userId.Value,
                    this.IsPrivilegedUser());

            switch (status)
            {
                case ItemServiceStatus.Success:
                    return RedirectToAction(nameof(Index));

                case ItemServiceStatus.ItemNotFound:
                    return NotFound();

                case ItemServiceStatus.Forbidden:
                    return Forbid();

                default:
                    TempData["ErrorMessage"] =
                        "Unable to delete the listing. Please try again.";

                    return RedirectToAction(nameof(Delete), new { id });
            }
        }


        [HttpPost]
        [ActionName("MarkAsSold")]
        public async Task<IActionResult> MarkAsSoldConfirmed([FromRoute] Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ItemServiceStatus status =
                await this.itemService.MarkAsSoldAsync(id, userId.Value);

            switch (status)
            {
                case ItemServiceStatus.Success:
                    return RedirectToAction(nameof(Details), new { id });

                case ItemServiceStatus.ItemNotFound:
                    return NotFound();

                case ItemServiceStatus.Forbidden:
                    return Forbid();

                default:
                    TempData["ErrorMessage"] =
                        "Unable to mark the listing as sold. Please try again.";

                    return RedirectToAction(nameof(MarkAsSold), new { id });

            }

        }

        [HttpGet]
        public async Task<IActionResult> MarkAsSold(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            GetItemDetailsResponseModel? item =
                await this.itemService.GetItemDetailsAsync(id);

            if (item == null)
            {
                return NotFound();
            }

            if (item.CreatedById != userId.Value)
            {
                return Forbid();
            }

            if (item.IsSold)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(item);
        }

        [HttpGet]
        public async Task<IActionResult> ContactSeller(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            ContactSellerResponseModel response =
                await this.itemService.GetContactSellerAsync(id, userId.Value);

            switch (response.Status)
            {
                case ItemServiceStatus.ItemNotFound:
                    return NotFound();

                case ItemServiceStatus.UserNotFound:
                    return Challenge();

                case ItemServiceStatus.Forbidden:
                    return Forbid();

                case ItemServiceStatus.ItemSold:
                    return RedirectToAction(nameof(Details), new { id });

                case ItemServiceStatus.Success:
                    break;

                default:
                    return StatusCode(500);
            }

            var model = new ContactSellerInputModel
            {
                ItemId = response.ItemId,
                SellerUserName = response.SellerUserName,
                Subject = response.Subject,
                Message = string.Empty
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ContactSeller(
            [FromRoute] Guid id,
            ContactSellerInputModel inputModel)
        {
            if (id == Guid.Empty || inputModel.ItemId != id)
            {
                return BadRequest();
            }

            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            if (ModelState.IsValid)
            {
                var request = new ContactSellerRequestModel
                {
                    ItemId = id,
                    UserId = userId.Value,
                    Message = inputModel.Message
                };

                ItemServiceStatus status = await this.itemService.ContactSellerAsync(request);

                switch (status)
                {
                    case ItemServiceStatus.Success:

                        TempData["ContactSuccessMessage"] =
                            "Message submitted successfully. "
                            + "This was a simulated message. "
                            + "No actual email was sent.";

                        return RedirectToAction(
                            nameof(Details), new { id });

                    case ItemServiceStatus.ItemNotFound:

                        return NotFound();

                    case ItemServiceStatus.UserNotFound:

                        return Challenge();

                    case ItemServiceStatus.Forbidden:

                        return Forbid();

                    case ItemServiceStatus.ItemSold:

                        return RedirectToAction(
                            nameof(Details), new { id });

                    case ItemServiceStatus.InvalidRequest:

                        ModelState.AddModelError(
                            nameof(inputModel.Message),
                            "Please enter a valid message.");

                        break;

                    default:

                        ModelState.AddModelError(
                            string.Empty,
                            "Unable to submit the message.");

                        break;
                }
            }

            ContactSellerResponseModel response =
                await this.itemService.GetContactSellerAsync(id, userId.Value);

            switch (response.Status)
            {
                case ItemServiceStatus.ItemNotFound:
                    return NotFound();

                case ItemServiceStatus.UserNotFound:
                    return Challenge();

                case ItemServiceStatus.Forbidden:
                    return Forbid();

                case ItemServiceStatus.ItemSold:
                    return RedirectToAction(nameof(Details), new { id });

                case ItemServiceStatus.Success:
                    break;

                default:
                    return StatusCode(500);

            }

            inputModel.SellerUserName = response.SellerUserName;
            inputModel.Subject = response.Subject;

            return View(inputModel);
        }

        [HttpPost]
        public async Task<IActionResult> AddToFavorites([FromRoute] Guid id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            ItemServiceStatus status = await this.itemService
                .AddToFavoritesAsync(id, userId.Value);

            switch (status)
            {
                case ItemServiceStatus.Success:
                case ItemServiceStatus.AlreadyFavorited:
                    break;

                case ItemServiceStatus.ItemNotFound:
                    return NotFound();

                case ItemServiceStatus.UserNotFound:
                    return Challenge();

                case ItemServiceStatus.Forbidden:
                    return Forbid();

                case ItemServiceStatus.ItemSold:
                    TempData["FavoriteErrorMessage"] =
                        "This equipment has already been sold.";
                    break;

                default:
                    TempData["FavoriteErrorMessage"] =
                        "Unable to add this item to your favorites.";
                    break;
            }

            return RedirectToAction(nameof(Details), new { id });

        }



        [HttpPost]
        public async Task<IActionResult> RemoveFromFavorites(
            [FromRoute] Guid id,
            [FromForm] bool fromFavorites = false,
            [FromForm] int page = DefaultPage)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            ItemServiceStatus status = await this.itemService
                .RemoveFromFavoritesAsync(id, userId.Value);

            switch (status)
            {
                case ItemServiceStatus.Success:
                    break;

                case ItemServiceStatus.UserNotFound:
                    return Challenge();

                default:
                    TempData["FavoriteErrorMessage"] =
                        "Unable to remove this item from your favorites.";
                    break;
            }

            if (fromFavorites)
            {
                return RedirectToAction(nameof(Favorites), new { page });
            }

            return RedirectToAction(nameof(Details), new { id });

        }

        [HttpGet]
        public async Task<IActionResult> Favorites(int page = DefaultPage)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            var items = await this.itemService.GetFavoriteItemsAsync(userId.Value, page);

            var viewModel = new ItemCatalogViewModel
            {
                Items = items.Items.Select(i => new ItemCardViewModel
                {
                    Id = i.Id,
                    Title = i.Title,
                    Price = i.Price.ToString("F0"),
                    ImagePath = string.IsNullOrWhiteSpace(i.ImagePath)
                        ? "/images/no-image-provided.png"
                        : i.ImagePath,
                    DateAdded = i.DateAdded.ToString("dd.MM.yyyy"),
                    IsSold = i.IsSold
                }).ToList(),

                Pagination = new PaginationViewModel
                {
                    CurrentPage = items.CurrentPage,
                    PageSize = items.PageSize,
                    TotalItems = items.TotalItems
                }
            };

            return View(viewModel);
        }




        private async Task<IActionResult> RedisplayEditFormAsync(
            Guid id, 
            Guid userId, 
            ItemFormInputModel inputModel)
        {
            var response = await this.itemService
                .GetItemForEditAsync(id, userId);

            if (response.Status == ItemServiceStatus.ItemNotFound)
            {
                return NotFound();
            }

            if (response.Status == ItemServiceStatus.Forbidden)
            {
                return Forbid();
            }

            inputModel.ExistingImages = response.Images
                .Select(img => new ItemFormImageViewModel
                {
                    Id = img.Id,
                    Path = img.Path
                })
                .ToList();

            inputModel.ExistingImageIds = response.Images
                .Select(img => img.Id)
                .ToList();

            inputModel.ImageOrder = response.Images
                .Select(img => $"existing:{img.Id}")
                .ToList();

            inputModel.Images = new();

            ModelState.Remove(nameof(inputModel.ExistingImages));
            ModelState.Remove(nameof(inputModel.ExistingImageIds));
            ModelState.Remove(nameof(inputModel.ImageOrder));

            return View("Edit", inputModel);
        }

        private bool IsPrivilegedUser()
        {
            return User.IsInRole(AdminRoleName) ||
                   User.IsInRole(ModeratorRoleName);
        }

    }
}