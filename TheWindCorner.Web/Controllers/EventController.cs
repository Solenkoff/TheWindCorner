namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Event;
    using TheWindCorner.Web.ViewModels.Shared;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Event.Response;

    public class EventController : BaseController
    {
        private readonly IEventService eventService;

        private static readonly TimeZoneInfo EventTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");

        public EventController(IEventService eventService)
        {
            this.eventService = eventService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var events = await this.eventService.GetAllEventsAsync();

            IEnumerable<EventCardViewModel> modrl = events
                .Select(e => new EventCardViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    ShortDescription = e.ShortDescription,
                    Location = e.Location,
                    Start = TimeZoneInfo.ConvertTimeFromUtc(
                        e.Start, EventTimeZone),
                    End = TimeZoneInfo.ConvertTimeFromUtc(
                        e.End, EventTimeZone),
                    Status = e.Status,
                    ImagePath = e.ImagePath
                        ?? "/images/no-image-provided.png"
                })
                .ToList();

            return View(modrl);

        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            GetEventDetailsResponseModel? windEvent =
                await this.eventService.GetEventDetailsAsync(id);

            if (windEvent == null)
            {
                return NotFound();
            }

            var model = new EventDetailsViewModel
            {
                Id = windEvent.Id,
                Title = windEvent.Title,
                ShortDescription = windEvent.ShortDescription,
                FullDescription = windEvent.FullDescription,
                Location = windEvent.Location,
                Start = TimeZoneInfo.ConvertTimeFromUtc(windEvent.Start, EventTimeZone),
                End = TimeZoneInfo.ConvertTimeFromUtc(windEvent.End, EventTimeZone),
                Status = windEvent.Status,
                Gallery = new ImageGalleryViewModel
                {
                    ImagePaths = windEvent.ImagePaths,
                    AltText = windEvent.Title,
                    IsPortrait = false
                }
            };

            return View(model);

        }

    }
}