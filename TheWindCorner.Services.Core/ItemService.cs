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
                .AllAsNoTracking()
                .Where(i => i.IsApproved);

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
    }
}