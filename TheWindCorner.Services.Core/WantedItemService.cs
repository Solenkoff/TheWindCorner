namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;
    using TheWindCorner.Services.Common.Utilities;

    public class WantedItemService : IWantedItemService
    {
        private readonly IRepository<WantedItem, Guid> wantedItemRepository;
        private readonly IRepository<Image, Guid> imageRepository;
        private readonly IRepository<ApplicationUser, Guid> userRepository;
        private readonly IImageStorageService imageStorageService;


        public WantedItemService(
            IRepository<WantedItem, Guid> wantedItemRepository,
            IRepository<Image, Guid> imageRepository,
            IRepository<ApplicationUser, Guid> userRepository,
            IImageStorageService imageStorageService)
        {
            this.wantedItemRepository = wantedItemRepository;
            this.imageRepository = imageRepository;
            this.userRepository = userRepository;
            this.imageStorageService = imageStorageService;
        }


        public async Task<IEnumerable<GetAllWantedItemsResponseModel>>
            GetAllWantedItemsAsync()
        {
            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.WantedItem
                    && img.DisplayOrder == 0);

            IEnumerable<GetAllWantedItemsResponseModel> result =
                await this.wantedItemRepository
                    .AllAsNoTracking()
                    .OrderBy(wi => wi.IsFulfilled)
                    .ThenByDescending(wi => wi.DateAdded)
                    .Select(wi => new GetAllWantedItemsResponseModel
                    {
                        Id = wi.Id,
                        Category = wi.Category.ToString(),
                        Title = wi.Title,
                        DateAdded = wi.DateAdded,
                        IsFulfilled = wi.IsFulfilled,
                        ImagePath = images
                            .Where(img => img.EntityId == wi.Id)
                            .Select(img => img.Path)
                            .FirstOrDefault()
                    })
                    .ToListAsync();

            return result;
        }

        public async Task<GetWantedItemDetailsResponseModel?> GetWantedItemDetailsAsync(
            Guid id)
        {
            IQueryable<string> imagePaths = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.WantedItem
                           && img.EntityId == id)
                .OrderBy(img => img.DisplayOrder)
                .Select(img => img.Path);

            GetWantedItemDetailsResponseModel? wantedItem =
                await this.wantedItemRepository
                    .AllAsNoTracking()
                    .Where(wi => wi.Id == id)
                    .Select(wi => new GetWantedItemDetailsResponseModel
                    {
                        Id = wi.Id,
                        Category = wi.Category.ToString(),
                        Title = wi.Title,
                        Description = wi.Description,
                        DateAdded = wi.DateAdded,
                        IsFulfilled = wi.IsFulfilled,
                        CreatedById = wi.CreatedById,
                        AuthorUserName = wi.CreatedBy.UserName!,
                        AuthorProfileImagePath = wi.CreatedBy.ProfileImagePath,
                        ImagePaths = imagePaths.ToList()
                    })
                    .FirstOrDefaultAsync();

            return wantedItem;
        }

        public async Task<CreateWantedItemResponseModel> CreateWantedItemAsync(
            CreateWantedItemRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidRequest
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            if (!Enum.TryParse(request.Category, true, out Category category)
                || !Enum.IsDefined(category)
                || category == Category.Unknown)
            {
                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidCategory
                };
            }

            ApplicationUser? user = await this.userRepository
                .GetByIdAsync(request.CreatedById);

            if (user == null)
            {
                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.UserNotFound
                };
            }

            var uploadedImagePaths = new List<string>();

            try
            {
                foreach (var image in request.Images)
                {
                    string extension = Path.GetExtension(image.FileName);

                    string imagePath = await this.imageStorageService.UploadAsync(
                        image.Content,
                        extension,
                        ImageStorageFolder.WantedItem);

                    uploadedImagePaths.Add(imagePath);
                }
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.ImageUploadFailed
                };
            }

            try
            {
                var wantedItem = new WantedItem
                {
                    Category = category,
                    Title = request.Title,
                    Description = request.Description,
                    CreatedById = request.CreatedById
                };

                await this.wantedItemRepository.AddAsync(wantedItem);

                var images = uploadedImagePaths
                    .Select((path, index) => new Image
                    {
                        Path = path,
                        EntityType = ImageEntityType.WantedItem,
                        EntityId = wantedItem.Id,
                        DisplayOrder = index
                    })
                    .ToList();

                await this.imageRepository.AddRangeAsync(images);

                await this.wantedItemRepository.SaveChangesAsync();

                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.Success,
                    WantedItemId = wantedItem.Id
                };
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new CreateWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.PersistenceFailed
                };
            }
        }



        private async Task CleanupUploadedImagesAsync(
            IEnumerable<string> uploadedImagePaths)
        {
            foreach (string imagePath in uploadedImagePaths)
            {
                try
                {
                    await this.imageStorageService.DeleteAsync(imagePath);
                }
                catch
                {
                    // Cleanup failure should not hide the original operation failure.
                }
            }
        }

    }

}