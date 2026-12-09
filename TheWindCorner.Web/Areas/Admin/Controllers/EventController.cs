namespace TheWindCorner.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Event.Enums;
    using TheWindCorner.Services.Core.Data.Event.Request;
    using TheWindCorner.Services.Core.Data.Shared.Request;
    using TheWindCorner.Services.Core.Data.Event.Response;
    using TheWindCorner.Web.ViewModels.Event;
    using TheWindCorner.Web.ViewModels.Item;


    public class EventController : BaseAdminController
    {
        private readonly IEventService eventService;

        private static readonly TimeZoneInfo EventTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");


        public EventController(IEventService eventService)
        {
            this.eventService = eventService;
        }


        [HttpGet]
        public IActionResult Create()
        {
            return View(new EventFormInputModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(EventFormInputModel inputModel)
        {
            return await this.SaveEventAsync(inputModel, null);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            GetEventForEditResponseModel response =
                await this.eventService.GetEventForEditAsync(id, userId.Value);

            if (response.Status == EventServiceStatus.EventNotFound)
            {
                return NotFound();
            }

            if (response.Status == EventServiceStatus.Forbidden)
            {
                return Forbid();
            }

            if (response.Status != EventServiceStatus.Success)
            {
                return StatusCode(500);
            }

            var model = new EventFormInputModel
            {
                Id = response.Id,
                Title = response.Title,
                ShortDescription = response.ShortDescription,
                FullDescription = response.FullDescription,
                Location = response.Location,
                Start = TimeZoneInfo.ConvertTimeFromUtc(response.Start, EventTimeZone),
                End = TimeZoneInfo.ConvertTimeFromUtc(response.End, EventTimeZone)
            };

            PopulateExistingImages(model, response);

            return View(model);

        }

        [HttpPost]
        public async Task<IActionResult> Edit(
            [FromRoute] Guid id,
            EventFormInputModel inputModel)
        {
            if (id == Guid.Empty || inputModel.Id != id)
            {
                return BadRequest();
            }

            return await this.SaveEventAsync(inputModel, id);
        }

        private async Task<IActionResult> SaveEventAsync(
            EventFormInputModel inputModel, 
            Guid? id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            DateTime? startUtc = this.ConvertToUtc(inputModel.Start, nameof(inputModel.Start));

            DateTime? endUtc = this.ConvertToUtc(inputModel.End, nameof(inputModel.End));

            if (startUtc.HasValue 
                && endUtc.HasValue 
                && endUtc.Value <= startUtc.Value)
            {
                ModelState.AddModelError(
                    nameof(inputModel.End),
                    "The end date must be after the start date.");
            }

            if (!ModelState.IsValid
                || !startUtc.HasValue
                || !endUtc.HasValue)
            {
                return await this.RedisplayFormAsync(inputModel, id, userId.Value);
            }

            var request = new SaveEventRequestModel
            {
                Id = id,
                UserId = userId.Value,
                Title = inputModel.Title,
                ShortDescription = inputModel.ShortDescription,
                FullDescription = inputModel.FullDescription,
                Location = inputModel.Location,
                Start = startUtc.Value,
                End = endUtc.Value,
                ExistingImageIds = inputModel.ExistingImageIds ?? new(),
                ImageOrder = inputModel.ImageOrder ?? new()
            };

            SaveEventResponseModel response;

            try
            {
                if (inputModel.Images != null)
                {
                    foreach (var image in inputModel.Images)
                    {
                        request.Images.Add(
                            new ImageUploadRequestModel
                            {
                                FileName = image.FileName,
                                Length = image.Length,
                                Content = image.OpenReadStream()
                            });

                    }
                }

                response = id.HasValue
                    ? await this.eventService.EditEventAsync(request)
                    : await this.eventService.CreateEventAsync(request);
            }
            finally
            {
                foreach (var image in request.Images)
                {
                    await image.Content.DisposeAsync();
                }
            }

            switch (response.Status)
            {
                case EventServiceStatus.Success:
                    return RedirectToAction("Details", "Event",
                        new
                        {
                            area = "",
                            id = response.EventId
                        });

                case EventServiceStatus.EventNotFound:
                    return NotFound();

                case EventServiceStatus.Forbidden:
                    return Forbid();

                case EventServiceStatus.UserNotFound:
                    return Challenge();

                case EventServiceStatus.InvalidDates:
                    ModelState.AddModelError(
                        nameof(inputModel.End), "Please enter valid event dates.");
                    break;

                case EventServiceStatus.InvalidImage:
                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        response.ErrorMessage ?? "Please provide valid images.");
                    break;

                case EventServiceStatus.ImageUploadFailed:
                    ModelState.AddModelError(
                        string.Empty, "Image upload failed. Please try again.");
                    break;

                default:
                    ModelState.AddModelError(
                        string.Empty, "The event could not be saved. Please try again.");
                    break;
            }

            return await this.RedisplayFormAsync(
                inputModel, id, userId.Value);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id)
        {
            return await this.ShowConfirmationAsync(id, "Delete");
        }

        [HttpPost]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] Guid id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            EventServiceStatus status =
                await this.eventService.DeleteEventAsync(id, userId.Value);

            switch (status)
            {
                case EventServiceStatus.Success:
                    return RedirectToAction("Index", "Event", new { area = "" });

                case EventServiceStatus.EventNotFound:
                    return NotFound();

                case EventServiceStatus.Forbidden:
                    return Forbid();

                default:
                    TempData["ErrorMessage"] =
                        "The event could not be deleted. Please try again.";

                    return RedirectToAction(nameof(Delete), new { id });

            }

        }

        [HttpGet]
        public async Task<IActionResult> Cancel(Guid id)
        {
            return await this.ShowConfirmationAsync(id, "Cancel");
        }

        [HttpPost]
        [ActionName("Cancel")]
        public async Task<IActionResult> CancelConfirmed([FromRoute] Guid id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            EventServiceStatus status =
                await this.eventService.CancelEventAsync(id, userId.Value);

            switch (status)
            {
                case EventServiceStatus.Success:
                case EventServiceStatus.InvalidStatus:
                    return RedirectToAction("Details", "Event", new { area = "", id });

                case EventServiceStatus.EventNotFound:
                    return NotFound();

                case EventServiceStatus.Forbidden:
                    return Forbid();

                default:
                    TempData["ErrorMessage"] =
                        "The event could not be cancelled. Please try again.";

                    return RedirectToAction(nameof(Cancel), new { id });

            }

        }



        private DateTime? ConvertToUtc(DateTime? value, string propertyName)
        {
            if (!value.HasValue)
            {
                return null;
            }

            DateTime localDate = DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified);

            if (EventTimeZone.IsInvalidTime(localDate)
                || EventTimeZone.IsAmbiguousTime(localDate))
            {
                ModelState.AddModelError(
                    propertyName,
                    "Please select a time outside the daylight saving time transition.");

                return null;
            }

            try
            {
                return TimeZoneInfo.ConvertTimeToUtc(localDate, EventTimeZone);
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(propertyName, "Please enter a valid date.");

                return null;
            }
        }

        private async Task<IActionResult> RedisplayFormAsync(
            EventFormInputModel inputModel,
            Guid? id,
            Guid userId)
        {
            if (id.HasValue)
            {
                GetEventForEditResponseModel response =
                    await this.eventService.GetEventForEditAsync(id.Value, userId);

                if (response.Status == EventServiceStatus.EventNotFound)
                {
                    return NotFound();
                }

                if (response.Status == EventServiceStatus.Forbidden)
                {
                    return Forbid();
                }

                if (response.Status != EventServiceStatus.Success)
                {
                    return StatusCode(500);
                }

                PopulateExistingImages(inputModel, response);
            }
            else
            {
                inputModel.ExistingImages = new();
                inputModel.ExistingImageIds = new();
                inputModel.ImageOrder = new();
            }

            inputModel.Images = new();

            ModelState.Remove(nameof(inputModel.ExistingImageIds));
            ModelState.Remove(nameof(inputModel.ExistingImages));
            ModelState.Remove(nameof(inputModel.ImageOrder));

            return View(
                id.HasValue ? "Edit" : "Create",
                inputModel);

        }

        private static void PopulateExistingImages(
            EventFormInputModel model,
            GetEventForEditResponseModel response)
        {
            model.ExistingImages = response.Images
                .Select(img => new ItemFormImageViewModel
                {
                    Id = img.Id,
                    Path = img.Path
                })
                .ToList();

            model.ExistingImageIds = response.Images
                .Select(img => img.Id)
                .ToList();

            model.ImageOrder = response.Images
                .Select(img => $"existing:{img.Id}")
                .ToList();

        }

        private async Task<IActionResult> ShowConfirmationAsync(Guid id, string viewName)
        {
            GetEventDetailsResponseModel? windEvent =
                await this.eventService.GetEventDetailsAsync(id);

            if (windEvent == null)
            {
                return NotFound();
            }

            if (viewName == "Cancel"
                && (windEvent.Status == "Cancelled"
                || windEvent.Status == "Finished"))
            {
                return RedirectToAction("Details", "Event", new { area = "", id });
            }

            windEvent.Start = TimeZoneInfo.ConvertTimeFromUtc(windEvent.Start, EventTimeZone);

            windEvent.End = TimeZoneInfo.ConvertTimeFromUtc(windEvent.End, EventTimeZone);

            return View(viewName, windEvent);

        }

    }
}