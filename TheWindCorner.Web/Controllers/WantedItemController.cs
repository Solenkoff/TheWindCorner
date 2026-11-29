namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Authorization;

    using TheWindCorner.Web.ViewModels.Shared;
    using TheWindCorner.Web.ViewModels.WantedItem;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;
    using TheWindCorner.Services.Core.Data.Shared.Request;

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

    }
}