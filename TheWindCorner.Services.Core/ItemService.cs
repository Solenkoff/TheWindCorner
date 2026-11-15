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
    using TheWindCorner.Services.Common.Utilities;

    public class ItemService : IItemService
    {
        private readonly IRepository<Item, Guid> itemRepository;
        private readonly IRepository<Image, Guid> imageRepository;
        private readonly IRepository<ApplicationUser, Guid> userRepository;
        private readonly IImageStorageService imageStorageService;

        public ItemService(
            IRepository<Item, Guid> itemRepository,
            IRepository<Image, Guid> imageRepository,
            IRepository<ApplicationUser, Guid> userRepository,
            IImageStorageService imageStorageService)
        {
            this.itemRepository = itemRepository;
            this.imageRepository = imageRepository;
            this.userRepository = userRepository;
            this.imageStorageService = imageStorageService;
        }


        public async Task<IEnumerable<GetAllItemsResponseModel>> GetAllItemsAsync(
            string? category = null)
        {
            IQueryable<Item> items = this.itemRepository
                .AllAsNoTracking();

            if (!string.IsNullOrWhiteSpace(category))
            {
                if (!Enum.TryParse(category, true, out Category parsedCategory)
                    || !Enum.IsDefined(parsedCategory)
                    || parsedCategory == Category.Unknown)
                {
                    return Array.Empty<GetAllItemsResponseModel>();
                }

                items = items.Where(i => i.Category == parsedCategory);
            }

            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Item
                    && img.DisplayOrder == 0);

            IEnumerable<GetAllItemsResponseModel> result = await items
                .OrderBy(i => i.IsSold)
                .ThenByDescending(i => i.DateAdded)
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

            return result;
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
                        extension);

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

    }
}