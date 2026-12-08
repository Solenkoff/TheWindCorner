namespace TheWindCorner.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.Enums;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Event.Response;

    public class EventService : IEventService
    {
        private readonly IRepository<Event, Guid> eventRepository;
        private readonly IRepository<Image, Guid> imageRepository;

        public EventService(
            IRepository<Event, Guid> eventRepository,
            IRepository<Image, Guid> imageRepository)
        {
            this.eventRepository = eventRepository;
            this.imageRepository = imageRepository;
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

    }
}