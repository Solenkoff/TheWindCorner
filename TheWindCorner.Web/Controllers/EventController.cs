namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Event;
    using TheWindCorner.Services.Core.Contracts;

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

    }
}