namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.WantedItem.Enums;
    using TheWindCorner.Services.Core.Data.WantedItem.Request;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Response;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;
    using TheWindCorner.Services.Common.Utilities;

    using static TheWindCorner.Common.PaginationConstants;
    using static TheWindCorner.Common.InputValidationConstants.Image;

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


        public async Task<PagedResult<GetAllWantedItemsResponseModel>> 
            GetAllWantedItemsAsync(int page = DefaultPage)
        {
            IQueryable<WantedItem> wantedItems = this.wantedItemRepository
                .AllAsNoTracking();

            int totalItems = await wantedItems.CountAsync();

            int totalPages = (int)Math.Ceiling((double)totalItems / DefaultPageSize);

            page = Math.Clamp(page, DefaultPage, Math.Max(DefaultPage, totalPages));

            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.WantedItem
                           && img.DisplayOrder == 0);

            List<GetAllWantedItemsResponseModel> result = await wantedItems
                .OrderBy(wi => wi.IsFulfilled)
                .ThenByDescending(wi => wi.DateAdded)
                .ThenBy(wi => wi.Id)
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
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

            return new PagedResult<GetAllWantedItemsResponseModel>
            {
                Items = result,
                CurrentPage = page,
                PageSize = DefaultPageSize,
                TotalItems = totalItems
            };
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

        public async Task<GetWantedItemForEditResponseModel> GetWantedItemForEditAsync(
            Guid id, 
            Guid userId)
        {
            WantedItem? wantedItem = await this.wantedItemRepository
                .AllAsNoTracking()
                .FirstOrDefaultAsync(wi => wi.Id == id);

            if (wantedItem == null)
            {
                return new GetWantedItemForEditResponseModel
                {
                    Status = WantedItemServiceStatus.WantedItemNotFound
                };
            }

            if (wantedItem.CreatedById != userId)
            {
                return new GetWantedItemForEditResponseModel
                {
                    Status = WantedItemServiceStatus.Forbidden
                };
            }

            List<ItemImageResponseModel> images = await this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.WantedItem
                           && img.EntityId == id)
                .OrderBy(img => img.DisplayOrder)
                .Select(img => new ItemImageResponseModel
                {
                    Id = img.Id,
                    Path = img.Path,
                    DisplayOrder = img.DisplayOrder
                })
                .ToListAsync();

            return new GetWantedItemForEditResponseModel
            {
                Status = WantedItemServiceStatus.Success,
                Id = wantedItem.Id,
                Category = wantedItem.Category.ToString(),
                Title = wantedItem.Title,
                Description = wantedItem.Description,
                Images = images
            };
        }

        public async Task<EditWantedItemResponseModel> EditWantedItemAsync(
            EditWantedItemRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidRequest
                };
            }

            WantedItem? wantedItem = await this.wantedItemRepository
                .All()
                .FirstOrDefaultAsync(wi => wi.Id == request.Id);

            if (wantedItem == null)
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.WantedItemNotFound
                };
            }

            if (wantedItem.CreatedById != request.UserId)
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.Forbidden
                };
            }

            if (!Enum.TryParse(request.Category, true, out Category category)
                || !Enum.IsDefined(category)
                || category == Category.Unknown)
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidCategory
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            List<Image> existingImages = await this.imageRepository
                .All()
                .Where(img => img.EntityType == ImageEntityType.WantedItem
                           && img.EntityId == wantedItem.Id)
                .ToListAsync();

            if (request.ExistingImageIds == null
                || request.ImageOrder == null
                || request.ExistingImageIds.Count + request.Images.Count
                    > ItemMaxImageCount)
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidImage,
                    ErrorMessage =
                        $"A listing can contain up to {ItemMaxImageCount} images."
                };
            }

            var existingImagesById = existingImages
                .ToDictionary(img => img.Id);

            if (request.ExistingImageIds.Distinct().Count()
                    != request.ExistingImageIds.Count
                || request.ExistingImageIds.Any(id =>
                    !existingImagesById.ContainsKey(id)))
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidImage,
                    ErrorMessage = "Invalid existing images."
                };
            }

            var expectedImageOrder = request.ExistingImageIds
                .Select(id => $"existing:{id}")
                .Concat(Enumerable.Range(0, request.Images.Count)
                    .Select(index => $"new:{index}"))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (request.ImageOrder.Count != expectedImageOrder.Count
                || !expectedImageOrder.SetEquals(request.ImageOrder))
            {
                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.InvalidImage,
                    ErrorMessage = "Invalid image order."
                };
            }

            var imagesToRemove = existingImages
                .Where(img => !request.ExistingImageIds.Contains(img.Id))
                .ToList();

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

                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.ImageUploadFailed
                };
            }

            try
            {
                wantedItem.Category = category;
                wantedItem.Title = request.Title;
                wantedItem.Description = request.Description;

                foreach (Image image in imagesToRemove)
                {
                    this.imageRepository.Delete(image);
                }

                for (int i = 0; i < request.ImageOrder.Count; i++)
                {
                    string imageKey = request.ImageOrder[i];

                    if (imageKey.StartsWith(
                        "existing:", StringComparison.OrdinalIgnoreCase))
                    {
                        Guid imageId = Guid.Parse(
                            imageKey.Substring("existing:".Length));

                        existingImagesById[imageId].DisplayOrder = i;
                    }
                    else
                    {
                        int newImageIndex = int.Parse(
                            imageKey.Substring("new:".Length));

                        var image = new Image
                        {
                            Path = uploadedImagePaths[newImageIndex],
                            EntityType = ImageEntityType.WantedItem,
                            EntityId = wantedItem.Id,
                            DisplayOrder = i
                        };

                        await this.imageRepository.AddAsync(image);
                    }
                }

                await this.wantedItemRepository.SaveChangesAsync();
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new EditWantedItemResponseModel
                {
                    Status = WantedItemServiceStatus.PersistenceFailed
                };
            }

            await this.CleanupUploadedImagesAsync(
                imagesToRemove.Select(img => img.Path));

            return new EditWantedItemResponseModel
            {
                Status = WantedItemServiceStatus.Success
            };
        }

        public async Task<WantedItemServiceStatus> DeleteWantedItemAsync(
            Guid id,
            Guid userId,
            bool isPrivilegedUser)
        {
            WantedItem? wantedItem = await this.wantedItemRepository
                .All()
                .FirstOrDefaultAsync(wi => wi.Id == id);

            if (wantedItem == null)
            {
                return WantedItemServiceStatus.WantedItemNotFound;
            }

            if (wantedItem.CreatedById != userId && !isPrivilegedUser)
            {
                return WantedItemServiceStatus.Forbidden;
            }

            try
            {
                this.wantedItemRepository.SoftDelete(wantedItem);

                await this.wantedItemRepository.SaveChangesAsync();

                return WantedItemServiceStatus.Success;
            }
            catch
            {
                return WantedItemServiceStatus.PersistenceFailed;
            }
        }

        public async Task<WantedItemServiceStatus> MarkAsFulfilledAsync(Guid id, Guid userId)
        {
            WantedItem? wantedItrm = await this.wantedItemRepository
                .All()
                .FirstOrDefaultAsync(wi => wi.Id == id);

            if (wantedItrm == null)
            {
                return WantedItemServiceStatus.WantedItemNotFound;
            }

            if (wantedItrm.CreatedById != userId)
            {
                return WantedItemServiceStatus.Forbidden;
            }

            if (wantedItrm.IsFulfilled)
            {
                return WantedItemServiceStatus.Success;
            }

            try
            {
                wantedItrm.IsFulfilled = true;

                await this.wantedItemRepository.SaveChangesAsync();

                return WantedItemServiceStatus.Success;
            }
            catch
            {
                return WantedItemServiceStatus.PersistenceFailed;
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