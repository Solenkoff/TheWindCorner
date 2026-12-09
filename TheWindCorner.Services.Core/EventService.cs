namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.AspNetCore.Identity;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Event.Enums;
    using TheWindCorner.Services.Core.Data.Event.Request;
    using TheWindCorner.Services.Core.Data.Event.Response;
    using TheWindCorner.Services.Core.Data.Item.Response;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Enums;
    using TheWindCorner.Services.Core.Data.Shared.Utilities;
    using TheWindCorner.Services.Common.Utilities;

    using static TheWindCorner.Common.RoleConstants;
    using static TheWindCorner.Common.InputValidationConstants.Image;

    public class EventService : IEventService
    {
        private readonly IRepository<Event, Guid> eventRepository;
        private readonly IRepository<Image, Guid> imageRepository;
        private readonly IImageStorageService imageStorageService;
        private readonly UserManager<ApplicationUser> userManager;


        public EventService(
            IRepository<Event, Guid> eventRepository,
            IRepository<Image, Guid> imageRepository,
            UserManager<ApplicationUser> userManager,
            IImageStorageService imageStorageService)
        {
            this.eventRepository = eventRepository;
            this.imageRepository = imageRepository;
            this.userManager = userManager;
            this.imageStorageService = imageStorageService;
        }


        public async Task<IEnumerable<GetAllEventsResponseModel>> GetAllEventsAsync()
        {
            DateTime now = DateTime.UtcNow;

            IQueryable<Image> images = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Event
                           && img.DisplayOrder == 0);

            var events = await this.eventRepository
                .AllAsNoTracking()
                .OrderBy(e => e.Status == EventStatus.Cancelled)
                .ThenBy(e => e.End <= now)
                .ThenBy(e => e.End <= now ? DateTime.MinValue : e.Start)
                .ThenByDescending(e => e.End <= now ? e.Start : DateTime.MinValue)
                .ThenBy(e => e.Id)
                .Select(e => new GetAllEventsResponseModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    ShortDescription = e.ShortDescription,
                    Location = e.Location,
                    Start = e.Start,
                    End = e.End,
                    Status = e.Status == EventStatus.Cancelled
                        ? nameof(EventStatus.Cancelled)
                        : e.End <= now
                            ? nameof(EventStatus.Finished)
                            : e.Start <= now
                                ? nameof(EventStatus.Ongoing)
                                : nameof(EventStatus.Upcoming),
                    ImagePath = images
                        .Where(img => img.EntityId == e.Id)
                        .Select(img => img.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return events;
        }

        public async Task<GetEventDetailsResponseModel?> GetEventDetailsAsync(Guid id)
        {
            DateTime now = DateTime.UtcNow;

            IQueryable<string> imagePaths = this.imageRepository
                .AllAsNoTracking()
                .Where(img => img.EntityType == ImageEntityType.Event
                           && img.EntityId == id)
                .OrderBy(img => img.DisplayOrder)
                .Select(img => img.Path);

            GetEventDetailsResponseModel? windEvent =
                await this.eventRepository
                    .AllAsNoTracking()
                    .Where(e => e.Id == id)
                    .Select(e => new GetEventDetailsResponseModel
                    {
                        Id = e.Id,
                        Title = e.Title,
                        ShortDescription = e.ShortDescription,
                        FullDescription = e.FullDescription,
                        Location = e.Location,
                        Start = e.Start,
                        End = e.End,
                        Status = e.Status == EventStatus.Cancelled
                            ? nameof(EventStatus.Cancelled)
                            : e.End <= now
                                ? nameof(EventStatus.Finished)
                                : e.Start <= now
                                    ? nameof(EventStatus.Ongoing)
                                    : nameof(EventStatus.Upcoming),
                        ImagePaths = imagePaths.ToList()
                    })
                    .FirstOrDefaultAsync();

            return windEvent;
        }

        public async Task<SaveEventResponseModel> CreateEventAsync(SaveEventRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request))
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidRequest
                };
            }

            if (!await this.CanManageEventsAsync(request.UserId))
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.Forbidden
                };
            }

            if (request.Start == default
                || request.End <= request.Start
                || request.Start.Kind != DateTimeKind.Utc
                || request.End.Kind != DateTimeKind.Utc)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidDates
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            var uploadedImagePaths = new List<string>();

            try
            {
                foreach (var image in request.Images)
                {
                    string extension = Path.GetExtension(image.FileName);

                    string imagePath =
                        await this.imageStorageService.UploadAsync(
                            image.Content,
                            extension,
                            ImageStorageFolder.Event);

                    uploadedImagePaths.Add(imagePath);
                }
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.ImageUploadFailed
                };
            }

            try
            {
                var windEvent = new Event
                {
                    Title = request.Title,
                    ShortDescription = request.ShortDescription,
                    FullDescription = request.FullDescription,
                    Location = request.Location,
                    Start = request.Start,
                    End = request.End,
                    CreatedById = request.UserId,
                    Status = CalculateEventStatus(request.Start, request.End)
                };

                await this.eventRepository.AddAsync(windEvent);

                var images = uploadedImagePaths
                    .Select((path, index) => new Image
                    {
                        Path = path,
                        EntityType = ImageEntityType.Event,
                        EntityId = windEvent.Id,
                        DisplayOrder = index
                    })
                    .ToList();

                await this.imageRepository.AddRangeAsync(images);

                await this.eventRepository.SaveChangesAsync();

                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.Success,
                    EventId = windEvent.Id
                };
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.PersistenceFailed
                };
            }

        }

        public async Task<GetEventForEditResponseModel> GetEventForEditAsync(Guid id, Guid userId)
        {
            if (!await this.CanManageEventsAsync(userId))
            {
                return new GetEventForEditResponseModel
                {
                    Status = EventServiceStatus.Forbidden
                };
            }

            Event? windEvent = await this.eventRepository
                .AllAsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (windEvent == null)
            {
                return new GetEventForEditResponseModel
                {
                    Status = EventServiceStatus.EventNotFound
                };
            }

            List<ItemImageResponseModel> images = await this.imageRepository
                    .AllAsNoTracking()
                    .Where(img => img.EntityType == ImageEntityType.Event
                               && img.EntityId == id)
                    .OrderBy(img => img.DisplayOrder)
                    .Select(img => new ItemImageResponseModel
                    {
                        Id = img.Id,
                        Path = img.Path,
                        DisplayOrder = img.DisplayOrder
                    })
                    .ToListAsync();

            return new GetEventForEditResponseModel
            {
                Status = EventServiceStatus.Success,
                Id = windEvent.Id,
                Title = windEvent.Title,
                ShortDescription = windEvent.ShortDescription,
                FullDescription = windEvent.FullDescription,
                Location = windEvent.Location,
                Start = windEvent.Start,
                End = windEvent.End,
                Images = images
            };

        }

        public async Task<SaveEventResponseModel> EditEventAsync(SaveEventRequestModel request)
        {
            if (!BasicModelValidator.IsValid(request)
                || !request.Id.HasValue
                || request.Id.Value == Guid.Empty)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidRequest
                };
            }

            if (!await this.CanManageEventsAsync(request.UserId))
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.Forbidden
                };
            }

            Event? windEvent = await this.eventRepository
                .All()
                .FirstOrDefaultAsync(e => e.Id == request.Id.Value);

            if (windEvent == null)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.EventNotFound
                };
            }

            if (request.Start == default
                || request.End <= request.Start
                || request.Start.Kind != DateTimeKind.Utc
                || request.End.Kind != DateTimeKind.Utc)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidDates
                };
            }

            var imageValidation = ImageUploadValidator.Validate(request.Images);

            if (!imageValidation.IsValid)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidImage,
                    ErrorMessage = imageValidation.ErrorMessage
                };
            }

            List<Image> existingImages = await this.imageRepository
                .All()
                .Where(img => img.EntityType == ImageEntityType.Event
                           && img.EntityId == windEvent.Id)
                .ToListAsync();

            if (request.ExistingImageIds == null
                || request.ImageOrder == null
                || request.ExistingImageIds.Count + request.Images.Count > ItemMaxImageCount)
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidImage,
                    ErrorMessage = $"An event can contain up to {ItemMaxImageCount} images."
                };
            }

            var existingImagesById = existingImages.ToDictionary(img => img.Id);

            if (request.ExistingImageIds.Distinct().Count() != request.ExistingImageIds.Count
                || request.ExistingImageIds.Any(id => !existingImagesById.ContainsKey(id)))
            {
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidImage,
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
                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.InvalidImage,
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

                    string imagePath = await this.imageStorageService
                        .UploadAsync(
                            image.Content,
                            extension,
                            ImageStorageFolder.Event);

                    uploadedImagePaths.Add(imagePath);
                }
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.ImageUploadFailed
                };
            }

            try
            {
                windEvent.Title = request.Title;
                windEvent.ShortDescription = request.ShortDescription;
                windEvent.FullDescription = request.FullDescription;
                windEvent.Location = request.Location;
                windEvent.Start = request.Start;
                windEvent.End = request.End;

                if (windEvent.Status != EventStatus.Cancelled)
                {
                    windEvent.Status = CalculateEventStatus(
                        request.Start, request.End);
                }

                foreach (Image image in imagesToRemove)
                {
                    this.imageRepository.Delete(image);
                }

                for (int i = 0; i < request.ImageOrder.Count; i++)
                {
                    string imageKey = request.ImageOrder[i];

                    if (imageKey.StartsWith("existing:", StringComparison.OrdinalIgnoreCase))
                    {
                        Guid imageId = Guid.Parse(imageKey.Substring("existing:".Length));

                        existingImagesById[imageId].DisplayOrder = i;
                    }
                    else
                    {
                        int newImageIndex = int.Parse(imageKey.Substring("new:".Length));

                        var image = new Image
                        {
                            Path = uploadedImagePaths[newImageIndex],
                            EntityType = ImageEntityType.Event,
                            EntityId = windEvent.Id,
                            DisplayOrder = i
                        };

                        await this.imageRepository.AddAsync(image);
                    }
                }

                await this.eventRepository.SaveChangesAsync();
            }
            catch
            {
                await this.CleanupUploadedImagesAsync(uploadedImagePaths);

                return new SaveEventResponseModel
                {
                    Status = EventServiceStatus.PersistenceFailed
                };
            }

            await this.CleanupUploadedImagesAsync(imagesToRemove.Select(img => img.Path));

            return new SaveEventResponseModel
            {
                Status = EventServiceStatus.Success,
                EventId = windEvent.Id
            };

        }

        public async Task<EventServiceStatus> DeleteEventAsync(Guid id, Guid userId)
        {
            if (!await this.CanManageEventsAsync(userId))
            {
                return EventServiceStatus.Forbidden;
            }

            Event? windEvent = await this.eventRepository
                .All()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (windEvent == null)
            {
                return EventServiceStatus.EventNotFound;
            }

            try
            {
                this.eventRepository.SoftDelete(windEvent);

                await this.eventRepository.SaveChangesAsync();

                return EventServiceStatus.Success;
            }
            catch
            {
                return EventServiceStatus.PersistenceFailed;
            }

        }
        public async Task<EventServiceStatus> CancelEventAsync(Guid id, Guid userId)
        {
            if (!await this.CanManageEventsAsync(userId))
            {
                return EventServiceStatus.Forbidden;
            }

            Event? windEvent = await this.eventRepository
                .All()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (windEvent == null)
            {
                return EventServiceStatus.EventNotFound;
            }

            if (windEvent.Status == EventStatus.Cancelled)
            {
                return EventServiceStatus.Success;
            }

            if (windEvent.End <= DateTime.UtcNow)
            {
                return EventServiceStatus.InvalidStatus;
            }

            try
            {
                windEvent.Status = EventStatus.Cancelled;

                await this.eventRepository.SaveChangesAsync();

                return EventServiceStatus.Success;
            }
            catch
            {
                return EventServiceStatus.PersistenceFailed;
            }

        }





        private async Task<bool> CanManageEventsAsync(Guid userId)
        {
            ApplicationUser? user = await this.userManager
                .FindByIdAsync(userId.ToString());

            if (user == null || user.IsDeleted)
            {
                return false;
            }

            return await this.userManager.IsInRoleAsync(
                       user, AdminRoleName)
                || await this.userManager.IsInRoleAsync(
                       user, ModeratorRoleName);

        }

        private async Task CleanupUploadedImagesAsync(IEnumerable<string> uploadedImagePaths)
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

        private static EventStatus CalculateEventStatus(DateTime start, DateTime end)
        {
            DateTime now = DateTime.UtcNow;

            if (end <= now)
            {
                return EventStatus.Finished;
            }

            if (start <= now)
            {
                return EventStatus.Ongoing;
            }

            return EventStatus.Upcoming;
        }

    }
}