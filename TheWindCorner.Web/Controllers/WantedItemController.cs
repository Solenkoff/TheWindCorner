namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Authorization;

    using TheWindCorner.Web.ViewModels.Shared;
    using TheWindCorner.Web.ViewModels.Item;
    using TheWindCorner.Web.ViewModels.WantedItem;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;
    using TheWindCorner.Services.Core.Data.Shared.Request;
    using TheWindCorner.Services.Core.Data.Shared.Response;

    using static TheWindCorner.Common.RoleConstants;
    using static TheWindCorner.Common.PaginationConstants;
    using static TheWindCorner.Common.InputValidationMessages.WantedItem;

    public class WantedItemController : BaseController
    {
        private readonly IWantedItemService wantedItemService;

        public WantedItemController(IWantedItemService wantedItemService)
        {
            this.wantedItemService = wantedItemService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(int page = DefaultPage)
        {
            PagedResult<GetAllWantedItemsResponseModel> result =
                await this.wantedItemService.GetAllWantedItemsAsync(page);

            WantedItemCatalogViewModel viewModrl = new WantedItemCatalogViewModel
            {
                Items = result.Items.Select(wi => new WantedItemCardViewModel
                {
                    Id = wi.Id,
                    Category = wi.Category,
                    Title = wi.Title,
                    ImagePath = string.IsNullOrWhiteSpace(wi.ImagePath)
                        ? "/images/no-image-provided.png"
                        : wi.ImagePath,
                    DateAdded = wi.DateAdded.ToString("dd.MM.yyyy"),
                    IsFulfilled = wi.IsFulfilled
                }).ToList(),

                Pagination = new PaginationViewModel
                {
                    CurrentPage = result.CurrentPage,
                    PageSize = result.PageSize,
                    TotalItems = result.TotalItems
                }
            };

            return View(viewModrl);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            GetWantedItemDetailsResponseModel? wantedItem =
                await this.wantedItemService.GetWantedItemDetailsAsync(id);

            if (wantedItem == null)
            {
                return NotFound();
            }

            WantedItemDetailsViewModel viewModel = new WantedItemDetailsViewModel
            {
                Id = wantedItem.Id,
                Category = wantedItem.Category,
                Title = wantedItem.Title,
                Description = wantedItem.Description,
                DateAdded = wantedItem.DateAdded.ToString("dd.MM.yyyy"),
                IsFulfilled = wantedItem.IsFulfilled,
                IsOwner = this.GetUserId() == wantedItem.CreatedById,
                AuthorUserName = wantedItem.AuthorUserName,
                AuthorProfileImagePath = wantedItem.AuthorProfileImagePath,
                Gallery = new ImageGalleryViewModel
                {
                    ImagePaths = wantedItem.ImagePaths,
                    AltText = wantedItem.Title,
                    IsPortrait = true,
                    StatusLabel = wantedItem.IsFulfilled ? "FOUND" : null
                }
            };

            return View(viewModel);
        }

        [HttpGet]
        public Task<IActionResult> ContactAuthor(Guid id)
        {
            return this.HandleContactAuthorAsync(id, null);
        }

        [HttpPost]
        public Task<IActionResult> ContactAuthor(
            [FromRoute] Guid id, ContactAuthorInputModel inputModel)
        {
            if (id == Guid.Empty || inputModel.WantedItemId != id)
            {
                return Task.FromResult<IActionResult>(BadRequest());
            }

            return this.HandleContactAuthorAsync(id, inputModel);
        }

        private async Task<IActionResult> HandleContactAuthorAsync(
            Guid id, ContactAuthorInputModel? inputModel)
        {
            Guid? userId = this.GetUserId();
            if (!userId.HasValue)
            {
                return Challenge();
            }

            var wantedItem = await this.wantedItemService.GetWantedItemDetailsAsync(id);
            if (wantedItem == null)
            {
                return NotFound();
            }

            if (wantedItem.CreatedById == userId.Value)
            {
                return Forbid();
            }

            if (wantedItem.IsFulfilled)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            if (inputModel != null && ModelState.IsValid)
            {
                TempData["ContactSuccessMessage"] =
                    "Message submitted successfully. This was a simulated message. No actual email was sent.";

                return RedirectToAction(nameof(Details), new { id });
            }

            inputModel ??= new ContactAuthorInputModel { Message = string.Empty };
            inputModel.WantedItemId = wantedItem.Id;
            inputModel.AuthorUserName = wantedItem.AuthorUserName;
            inputModel.Subject = $"Enquiry about: {wantedItem.Title}";

            return View("ContactAuthor", inputModel);
        }

        [HttpGet]
        public IActionResult Create()
        {
            WantedItemFormInputModel model = new WantedItemFormInputModel();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(WantedItemFormInputModel inputModel)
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

            var request = new CreateWantedItemRequestModel
            {
                Category = inputModel.Category,
                Title = inputModel.Title,
                Description = inputModel.Description,
                CreatedById = userId.Value
            };

            CreateWantedItemResponseModel response;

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

                response = await this.wantedItemService
                    .CreateWantedItemAsync(request);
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
                case WantedItemServiceStatus.Success:
                    return RedirectToAction(nameof(Details),
                        new { id = response.WantedItemId });

                case WantedItemServiceStatus.InvalidCategory:
                    ModelState.AddModelError(
                        nameof(inputModel.Category),
                        InvalidCategoryMessage);
                    break;

                case WantedItemServiceStatus.InvalidImage:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        response.ErrorMessage ?? "Invalid images.");
                    break;

                case WantedItemServiceStatus.UserNotFound:
                    return Challenge();

                case WantedItemServiceStatus.ImageUploadFailed:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        "Image upload failed. Please try again.");
                    break;

                case WantedItemServiceStatus.PersistenceFailed:
                    ModelState.AddModelError(
                        string.Empty,
                        "The listing could not be saved. Please try again.");
                    break;

                default:
                    ModelState.AddModelError(
                        string.Empty,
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

            var response = await this.wantedItemService
                .GetWantedItemForEditAsync(id, userId.Value);

            if (response.Status == WantedItemServiceStatus.WantedItemNotFound)
            {
                return NotFound();
            }

            if (response.Status == WantedItemServiceStatus.Forbidden)
            {
                return Forbid();
            }

            var inputModel = new WantedItemFormInputModel
            {
                Id = response.Id,
                Category = response.Category,
                Title = response.Title,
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
        public async Task<IActionResult> Edit(
            [FromRoute] Guid id,
            WantedItemFormInputModel inputModel)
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

            var request = new EditWantedItemRequestModel
            {
                Id = id,
                UserId = userId.Value,
                Category = inputModel.Category,
                Title = inputModel.Title,
                Description = inputModel.Description,
                ExistingImageIds = inputModel.ExistingImageIds ?? new(),
                ImageOrder = inputModel.ImageOrder ?? new()
            };

            EditWantedItemResponseModel response;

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

                response = await this.wantedItemService
                    .EditWantedItemAsync(request);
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
                case WantedItemServiceStatus.Success:
                    return RedirectToAction(nameof(Details), new { id });

                case WantedItemServiceStatus.WantedItemNotFound:
                    return NotFound();

                case WantedItemServiceStatus.Forbidden:
                    return Forbid();

                case WantedItemServiceStatus.InvalidCategory:
                    ModelState.AddModelError(
                        nameof(inputModel.Category),
                        InvalidCategoryMessage);
                    break;

                case WantedItemServiceStatus.InvalidImage:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        response.ErrorMessage ?? "Invalid images.");
                    break;

                case WantedItemServiceStatus.ImageUploadFailed:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        "Image upload failed. Please try again.");
                    break;

                case WantedItemServiceStatus.PersistenceFailed:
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

            GetWantedItemDetailsResponseModel? wantedItem =
                await this.wantedItemService.GetWantedItemDetailsAsync(id);

            if (wantedItem == null)
            {
                return NotFound();
            }

            if (wantedItem.CreatedById != userId.Value
                && !this.IsPrivilegedUser())
            {
                return Forbid();
            }

            return View(wantedItem);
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

            WantedItemServiceStatus status =
                await this.wantedItemService.DeleteWantedItemAsync(
                    id,
                    userId.Value,
                    this.IsPrivilegedUser());

            switch (status)
            {
                case WantedItemServiceStatus.Success:
                    return RedirectToAction(nameof(Index));

                case WantedItemServiceStatus.WantedItemNotFound:
                    return NotFound();

                case WantedItemServiceStatus.Forbidden:
                    return Forbid();

                default:
                    TempData["ErrorMessage"] =
                        "Unable to delete the listing. Please try again.";

                    return RedirectToAction(nameof(Delete), new { id });
            }

        }

        [HttpGet]
        public async Task<IActionResult> MarkAsFulfilled(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            GetWantedItemDetailsResponseModel? wantedItem =
                await this.wantedItemService.GetWantedItemDetailsAsync(id);

            if (wantedItem == null)
            {
                return NotFound();
            }

            if (wantedItem.CreatedById != userId.Value)
            {
                return Forbid();
            }

            if (wantedItem.IsFulfilled)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(wantedItem);

        }

        [HttpPost]
        [ActionName("MarkAsFulfilled")]
        public async Task<IActionResult> MarkAsFulfilledConfirmed([FromRoute] Guid id)
        {
            Guid? userId = this.GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            WantedItemServiceStatus status = await this.wantedItemService
                .MarkAsFulfilledAsync(id, userId.Value);

            switch (status)
            {
                case WantedItemServiceStatus.Success:
                    return RedirectToAction(nameof(Details), new { id });

                case WantedItemServiceStatus.WantedItemNotFound:
                    return NotFound();

                case WantedItemServiceStatus.Forbidden:
                    return Forbid();

                default:
                    TempData["ErrorMessage"] =
                        "Unable to mark the listing as found. Please try again.";

                    return RedirectToAction(
                        nameof(MarkAsFulfilled), new { id });

            }

        }



        private async Task<IActionResult> RedisplayEditFormAsync(
            Guid id,
            Guid userId,
            WantedItemFormInputModel inputModel)
        {
            var response = await this.wantedItemService
                .GetWantedItemForEditAsync(id, userId);

            if (response.Status == WantedItemServiceStatus.WantedItemNotFound)
            {
                return NotFound();
            }

            if (response.Status == WantedItemServiceStatus.Forbidden)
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