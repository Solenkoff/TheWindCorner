namespace TheWindCorner.Services.Core
{
    using System.IO;
    using System.Linq;
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Models.Mappings;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Item.Enums;
    using TheWindCorner.Services.Core.Data.Item.Request;
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Response;
    using TheWindCorner.Services.Common.Utilities;

    using static TheWindCorner.Common.PaginationConstants;
    using static TheWindCorner.Common.InputValidationConstants.Image;

    public class ItemService : IItemService
    {
        private readonly IRepository<Item, Guid> itemRepository;
        private readonly IRepository<Image, Guid> imageRepository;
        private readonly IRepository<ApplicationUser, Guid> userRepository;
        private readonly IImageStorageService imageStorageService;
        private readonly IRepository<UserFavoriteItem, (Guid, Guid)> favoriteItemRepository;

        public ItemService(
            IRepository<Item, Guid> itemRepository,
            IRepository<Image, Guid> imageRepository,
            IRepository<ApplicationUser, Guid> userRepository,
            IImageStorageService imageStorageService,
            IRepository<UserFavoriteItem, (Guid, Guid)> favoriteItemRepository)
        {
            this.itemRepository = itemRepository;
            this.imageRepository = imageRepository;
            this.userRepository = userRepository;
            this.imageStorageService = imageStorageService;
            this.favoriteItemRepository = favoriteItemRepository;
        }


        public async Task<PagedResult<GetAllItemsResponseModel>> GetAllItemsAsync(
            string? category = null, 
            int page = DefaultPage)
        {
            IQueryable<Item> items = this.itemRepository
                .AllAsNoTracking();

            if (!string.IsNullOrWhiteSpace(category))
            {
                if (!Enum.TryParse(category, true, out Category parsedCategory)
                    || !Enum.IsDefined(parsedCategory)
                    || parsedCategory == Category.Unknown)
                {
                    return new PagedResult<GetAllItemsResponseModel>
                    {
                        CurrentPage = DefaultPage,
                        PageSize = DefaultPageSize,
                        TotalItems = 0
                    };
                }

                items = items.Where(i => i.Category == parsedCategory);
            }

            int totalItems = await items.CountAsync();

            int totalPages = (int)Math.Ceiling(
                (double)totalItems / DefaultPageSize);

            page = Math.Clamp(page, DefaultPage, Math.Max(DefaultPage, totalPages));

            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Item
                           && img.DisplayOrder == 0);

            List<GetAllItemsResponseModel> result = await items
                .OrderBy(i => i.IsSold)
                .ThenByDescending(i => i.DateAdded)
                .ThenBy(i => i.Id)
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
                .Select(i => new GetAllItemsResponseModel
                {
                    Id = i.Id,
                    Title = i.Title,
                    Price = i.Price,
                    DateAdded = i.DateAdded,
                    IsSold = i.IsSold,
                    ImagePath = images
                        .Where(img => img.EntityId == i.Id)
                        .Select(img => img.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return new PagedResult<GetAllItemsResponseModel>
            {
                Items = result,
                CurrentPage = page,
                PageSize = DefaultPageSize,
                TotalItems = totalItems
            };

        }

        public async Task<GetItemDetailsResponseModel?> GetItemDetailsAsync(Guid id)
        {

            IQueryable<string> imagePaths = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Item
                           && img.EntityId == id)
                .OrderBy(img => img.DisplayOrder)
                .Select(img => img.Path);

            GetItemDetailsResponseModel? item = await this.itemRepository
                .AllAsNoTracking()
                .Where(i => i.Id == id)
                .Select(i => new GetItemDetailsResponseModel
                {
                    Id = i.Id,
                    Category = i.Category.ToString(),
                    ItemType = i.ItemType.ToString(),
                    Title = i.Title,
                    Brand = i.Brand,
                    Model = i.Model,
                    Size = i.Size,
                    Year = i.Year,
                    Price = i.Price,
                    Description = i.Description,
                    DateAdded = i.DateAdded,
                    IsSold = i.IsSold,
                    CreatedById = i.CreatedById,
                    SellerUserName = i.CreatedBy.UserName!,
                    SellerProfileImagePath = i.CreatedBy.ProfileImagePath,
                    ImagePaths = imagePaths.ToList()
                })
                .FirstOrDefaultAsync();

            return item;

        }

        public async Task<CreateItemResponseModel> CreateItemAsync(
            CreateItemRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidRequest
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            if (!Enum.TryParse(request.Category, true, out Category category)
                || !Enum.IsDefined(category)
                || category == Category.Unknown)
            {
                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidCategory
                };
            }

            if (!Enum.TryParse(request.ItemType, true, out ItemType itemType)
                || !Enum.IsDefined(itemType)
                || itemType == ItemType.Unknown)
            {
                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidItemType
                };
            }

            if (!CategoryItemTypeMapping.IsValidCombination(category, itemType))
            {
                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidItemType
                };
            }

            ApplicationUser? user = await this.userRepository
                .GetByIdAsync(request.CreatedById);

            if (user == null)
            {
                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.UserNotFound
                };
            }

            var uploadedImagePaths = new List<string>();

            try
            {
                // Upload 
                for (int i = 0; i < request.Images.Count; i++)
                {
                    var image = request.Images[i];

                    string extension = Path.GetExtension(image.FileName);

                    string imagePath = await this.imageStorageService.UploadAsync(
                        image.Content,
                        extension,
                        ImageStorageFolder.Item);

                    uploadedImagePaths.Add(imagePath);
                }
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.ImageUploadFailed
                };
            }


            try
            {
                var item = new Item
                {
                    Category = category,
                    ItemType = itemType,
                    Title = request.Title,
                    Brand = request.Brand,
                    Model = request.Model,
                    Size = request.Size,
                    Year = request.Year,
                    Price = request.Price,
                    Description = request.Description,
                    CreatedById = request.CreatedById
                };

                await this.itemRepository.AddAsync(item);

                var images = uploadedImagePaths
                    .Select((path, index) => new Image
                    {
                        Path = path,
                        EntityType = ImageEntityType.Item,
                        EntityId = item.Id,
                        DisplayOrder = index
                    })
                    .ToList();

                await this.imageRepository.AddRangeAsync(images);

                await this.itemRepository.SaveChangesAsync();

                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.Success,
                    ItemId = item.Id
                };
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new CreateItemResponseModel
                {
                    Status = ItemServiceStatus.PersistenceFailed
                };
            }

        }


        public async Task<GetItemForEditResponseModel> GetItemForEditAsync(
            Guid id, Guid userId)
        {
            Item? item = await this.itemRepository
                .AllAsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
            {
                return new GetItemForEditResponseModel
                {
                    Status = ItemServiceStatus.ItemNotFound
                };
            }

            if (item.CreatedById != userId)
            {
                return new GetItemForEditResponseModel
                {
                    Status = ItemServiceStatus.Forbidden
                };
            }

            List<ItemImageResponseModel> images = await this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Item
                           && img.EntityId == id)
                .OrderBy(img => img.DisplayOrder)
                .Select(img => new ItemImageResponseModel
                {
                    Id = img.Id,
                    Path = img.Path,
                    DisplayOrder = img.DisplayOrder
                })
                .ToListAsync();

            return new GetItemForEditResponseModel
            {
                Status = ItemServiceStatus.Success,
                Id = item.Id,
                Category = item.Category.ToString(),
                ItemType = item.ItemType.ToString(),
                Title = item.Title,
                Brand = item.Brand,
                Model = item.Model,
                Size = item.Size,
                Year = item.Year,
                Price = (int)item.Price,
                Description = item.Description,
                Images = images
            };
        }

        public async Task<EditItemResponseModel> EditItemAsync(
            EditItemRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidRequest
                };
            }

            Item? item = await this.itemRepository
                .All()
                .FirstOrDefaultAsync(i => i.Id == request.Id);

            if (item == null)
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.ItemNotFound
                };
            }

            if (item.CreatedById != request.UserId)
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.Forbidden
                };
            }

            if (!Enum.TryParse(request.Category, true, out Category category)
                || !Enum.IsDefined(category)
                || category == Category.Unknown)
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidCategory
                };
            }

            if (!Enum.TryParse(request.ItemType, true, out ItemType itemType)
                || !Enum.IsDefined(itemType)
                || itemType == ItemType.Unknown
                || !CategoryItemTypeMapping.IsValidCombination(category, itemType))
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidItemType
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            List<Image> existingImages = await this.imageRepository
                .All()
                .Where(img => img.EntityType == ImageEntityType.Item
                           && img.EntityId == item.Id)
                .ToListAsync();

            if (request.ExistingImageIds == null
                || request.ImageOrder == null
                || request.ExistingImageIds.Count + request.Images.Count
                    > ItemMaxImageCount)
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidImage,
                    ErrorMessage = $"A listing can contain up to {ItemMaxImageCount} images."
                };
            }

            var existingImagesById = existingImages
                .ToDictionary(img => img.Id);

            if (request.ExistingImageIds.Distinct().Count()
                    != request.ExistingImageIds.Count
                || request.ExistingImageIds.Any(id =>
                    !existingImagesById.ContainsKey(id)))
            {
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidImage,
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
                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.InvalidImage,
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
                        ImageStorageFolder.Item);

                    uploadedImagePaths.Add(imagePath);
                }
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.ImageUploadFailed
                };
            }

            try
            {
                item.Category = category;
                item.ItemType = itemType;
                item.Title = request.Title;
                item.Brand = request.Brand;
                item.Model = request.Model;
                item.Size = request.Size;
                item.Year = request.Year;
                item.Price = request.Price;
                item.Description = request.Description;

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
                            EntityType = ImageEntityType.Item,
                            EntityId = item.Id,
                            DisplayOrder = i
                        };

                        await this.imageRepository.AddAsync(image);
                    }
                }

                await this.itemRepository.SaveChangesAsync();
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new EditItemResponseModel
                {
                    Status = ItemServiceStatus.PersistenceFailed
                };
            }

            await this.CleanupUploadedImagesAsync(
                imagesToRemove.Select(img => img.Path));

            return new EditItemResponseModel
            {
                Status = ItemServiceStatus.Success
            };
        }

        public async Task<ItemServiceStatus> DeleteItemAsync(
            Guid id,
            Guid userId,
            bool isPrivilegedUser)
        {
            Item? item = await this.itemRepository
                .All()
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
            {
                return ItemServiceStatus.ItemNotFound;
            }

            if (item.CreatedById != userId && !isPrivilegedUser)
            {
                return ItemServiceStatus.Forbidden;
            }

            try
            {
                this.itemRepository.SoftDelete(item);

                await this.itemRepository.SaveChangesAsync();

                return ItemServiceStatus.Success;
            }
            catch
            {
                return ItemServiceStatus.PersistenceFailed;
            }
        }

        public async Task<ItemServiceStatus> MarkAsSoldAsync(
            Guid id,
            Guid userId)
        {
            Item? item = await this.itemRepository
                .All()
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
            {
                return ItemServiceStatus.ItemNotFound;
            }

            if (item.CreatedById != userId)
            {
                return ItemServiceStatus.Forbidden;
            }

            if (item.IsSold)
            {
                return ItemServiceStatus.Success;
            }

            try
            {
                item.IsSold = true;

                await this.itemRepository.SaveChangesAsync();

                return ItemServiceStatus.Success;
            }
            catch
            {
                return ItemServiceStatus.PersistenceFailed;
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
                    // !!! Cleanup failure should not hide the original operation failure
                }
            }
        }

        public async Task<ContactSellerResponseModel> GetContactSellerAsync(Guid itemId, Guid userId)
        {
            bool userExists = await this.userRepository
                .AllAsNoTracking()
                .AnyAsync(u => u.Id == userId && !u.IsDeleted);

            if (!userExists)
            {
                return new ContactSellerResponseModel
                {
                    Status = ItemServiceStatus.UserNotFound
                };
            }

            var item = await this.itemRepository
                .AllAsNoTracking()
                .Where(i => i.Id == itemId)
                .Select(i => new
                {
                    i.Id,
                    i.Title,
                    i.IsSold,
                    i.CreatedById,
                    SellerUserName = i.CreatedBy.UserName,
                    SellerIsDeleted = i.CreatedBy.IsDeleted
                })
                .FirstOrDefaultAsync();

            if (item == null)
            {
                return new ContactSellerResponseModel
                {
                    Status = ItemServiceStatus.ItemNotFound
                };
            }

            if (item.CreatedById == userId || item.SellerIsDeleted)
            {
                return new ContactSellerResponseModel
                {
                    Status = ItemServiceStatus.Forbidden
                };
            }

            if (item.IsSold)
            {
                return new ContactSellerResponseModel
                {
                    Status = ItemServiceStatus.ItemSold
                };
            }

            return new ContactSellerResponseModel
            {
                Status = ItemServiceStatus.Success,
                ItemId = item.Id,
                SellerUserName = item.SellerUserName!,
                Subject = item.Title
            };
        }

        public async Task<ItemServiceStatus> ContactSellerAsync(ContactSellerRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return ItemServiceStatus.InvalidRequest;
            }

            if (request.ItemId == Guid.Empty
                || request.UserId == Guid.Empty
                || request.Message.Trim().Length < 10)
            {
                return ItemServiceStatus.InvalidRequest;
            }

            ContactSellerResponseModel contact =
                await this.GetContactSellerAsync(request.ItemId, request.UserId);

            if (contact.Status != ItemServiceStatus.Success)
            {
                return contact.Status;
            }

            // Examination version:
            // Message delivery is intentionally simulated.
            // No email is sent and no correspondence is stored.

            return ItemServiceStatus.Success;

        }

        public async Task<bool> IsItemFavoritedAsync(Guid itemId, Guid userId)
        {
            return await this.favoriteItemRepository
                .AllAsNoTracking()
                .AnyAsync(ufi => ufi.ItemId == itemId
                              && ufi.UserId == userId);

        }

        public async Task<ItemServiceStatus> AddToFavoritesAsync(Guid itemId, Guid userId)
        {
            bool userExists = await this.userRepository
                .AllAsNoTracking()
                .AnyAsync(u => u.Id == userId && !u.IsDeleted);

            if (!userExists)
            {
                return ItemServiceStatus.UserNotFound;
            }

            Item? item = await this.itemRepository
                .AllAsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == itemId);

            if (item == null)
            {
                return ItemServiceStatus.ItemNotFound;
            }

            if (item.CreatedById == userId)
            {
                return ItemServiceStatus.Forbidden;
            }

            if (item.IsSold)
            {
                return ItemServiceStatus.ItemSold;
            }

            bool alreadyFavorited = await this.IsItemFavoritedAsync(itemId, userId);

            if (alreadyFavorited)
            {
                return ItemServiceStatus.AlreadyFavorited;
            }

            try
            {
                var favoriteItem = new UserFavoriteItem
                {
                    UserId = userId,
                    ItemId = itemId,
                    DateAdded = DateTime.UtcNow
                };

                await this.favoriteItemRepository.AddAsync(favoriteItem);

                await this.favoriteItemRepository.SaveChangesAsync();

                return ItemServiceStatus.Success;
            }
            catch
            {
                return ItemServiceStatus.PersistenceFailed;
            }

        }

        public async Task<ItemServiceStatus> RemoveFromFavoritesAsync(Guid itemId, Guid userId)
        {
            bool userExists = await this.userRepository
                .AllAsNoTracking()
                .AnyAsync(u => u.Id == userId && !u.IsDeleted);

            if (!userExists)
            {
                return ItemServiceStatus.UserNotFound;
            }

            UserFavoriteItem? favoriteItem =await this.favoriteItemRepository
                    .FirstOrDefaultAsync(ufi => ufi.ItemId == itemId
                                             && ufi.UserId == userId);

            if (favoriteItem == null)
            {
                return ItemServiceStatus.Success;
            }

            try
            {
                this.favoriteItemRepository.Delete(favoriteItem);

                await this.favoriteItemRepository.SaveChangesAsync();

                return ItemServiceStatus.Success;
            }
            catch
            {
                return ItemServiceStatus.PersistenceFailed;
            }

        }

        public async Task<PagedResult<GetAllItemsResponseModel>> GetFavoriteItemsAsync(
            Guid userId, 
            int page = DefaultPage)
        {
            IQueryable<UserFavoriteItem> favorites = this.favoriteItemRepository
                    .AllAsNoTracking()
                    .Where(ufi => ufi.UserId == userId
                              && !ufi.User.IsDeleted
                              && !ufi.Item.IsDeleted);

            int totalItems = await favorites.CountAsync();

            int totalPages = (int)Math.Ceiling((double)totalItems / DefaultPageSize);

            page = Math.Clamp(page, DefaultPage, Math.Max(DefaultPage, totalPages));

            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Item
                           && img.DisplayOrder == 0);

            List<GetAllItemsResponseModel> result = await favorites
                .OrderByDescending(ufi => ufi.DateAdded)
                .ThenBy(ufi => ufi.ItemId)
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
                .Select(ufi => new GetAllItemsResponseModel
                {
                    Id = ufi.ItemId,
                    Title = ufi.Item.Title,
                    Price = ufi.Item.Price,
                    DateAdded = ufi.Item.DateAdded,
                    IsSold = ufi.Item.IsSold,
                    ImagePath = images
                        .Where(img => img.EntityId == ufi.ItemId)
                        .Select(img => img.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return new PagedResult<GetAllItemsResponseModel>
            {
                Items = result,
                CurrentPage = page,
                PageSize = DefaultPageSize,
                TotalItems = totalItems
            };

        }

        public async Task<IEnumerable<GetAllItemsResponseModel>> GetLatestItemsAsync()
        {
            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Item
                           && img.DisplayOrder == 0);

            return await this.itemRepository
                .AllAsNoTracking()
                .Where(i => !i.IsSold)
                .OrderByDescending(i => i.DateAdded)
                .ThenBy(i => i.Id)
                .Take(4)
                .Select(i => new GetAllItemsResponseModel
                {
                    Id = i.Id,
                    Title = i.Title,
                    Price = i.Price,
                    DateAdded = i.DateAdded,
                    IsSold = i.IsSold,
                    ImagePath = images
                        .Where(img => img.EntityId == i.Id)
                        .Select(img => img.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

        }


    }
}