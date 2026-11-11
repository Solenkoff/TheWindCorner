namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Item.Response;

    public class ItemService : IItemService
    {
        private readonly IRepository<Item, Guid> itemRepository;
        private readonly IRepository<Image, Guid> imageRepository;

        public ItemService(
            IRepository<Item, Guid> itemRepository,
            IRepository<Image, Guid> imageRepository)
        {
            this.itemRepository = itemRepository;
            this.imageRepository = imageRepository;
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

    }
}