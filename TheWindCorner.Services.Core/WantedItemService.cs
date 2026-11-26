namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.WantedItem.Response;

    public class WantedItemService : IWantedItemService
    {
        private readonly IRepository<WantedItem, Guid> wantedItemRepository;
        private readonly IRepository<Image, Guid> imageRepository;

        public WantedItemService(
            IRepository<WantedItem, Guid> wantedItemRepository,
            IRepository<Image, Guid> imageRepository)
        {
            this.wantedItemRepository = wantedItemRepository;
            this.imageRepository = imageRepository;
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

    }

}