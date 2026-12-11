namespace TheWindCorner.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.ViewModels.Item;
    using TheWindCorner.Web.ViewModels.BlogPost;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.BlogPost.Enums;
    using TheWindCorner.Services.Core.Data.BlogPost.Request;
    using TheWindCorner.Services.Core.Data.BlogPost.Response;
    using TheWindCorner.Services.Core.Data.Shared.Request;


    public class BlogPostController : BaseAdminController
    {
        private readonly IBlogPostService blogPostService;

        public BlogPostController(IBlogPostService blogPostService)
        {
            this.blogPostService = blogPostService;
        }


        [HttpGet]
        public IActionResult Create()
        {
            return View(new BlogPostFormInputModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(BlogPostFormInputModel inputModel)
        {
            return await this.SaveBlogPostAsync(inputModel, null);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            GetBlogPostForEditResponseModel response =
                await this.blogPostService.GetBlogPostForEditAsync(id, userId.Value);

            switch (response.Status)
            {
                case BlogPostServiceStatus.BlogPostNotFound:
                    return NotFound();

                case BlogPostServiceStatus.Forbidden:
                    return Forbid();

                case BlogPostServiceStatus.Success:
                    break;

                default:
                    return StatusCode(500);
            }

            var model = new BlogPostFormInputModel
            {
                Id = response.Id,
                Title = response.Title,
                ShortText = response.ShortText,
                FullText = response.FullText
            };

            PopulateExistingImages(model, response);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(
            [FromRoute] Guid id,
            BlogPostFormInputModel inputModel)
        {
            if (id == Guid.Empty || inputModel.Id != id)
            {
                return BadRequest();
            }

            return await this.SaveBlogPostAsync(inputModel, id);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id)
        {
            GetBlogPostDetailsResponseModel? blogPost =
                await this.blogPostService.GetBlogPostDetailsAsync(id);

            if (blogPost == null)
            {
                return NotFound();
            }

            return View(blogPost);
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

            BlogPostServiceStatus status =
                await this.blogPostService.DeleteBlogPostAsync(id, userId.Value);

            switch (status)
            {
                case BlogPostServiceStatus.Success:

                    return RedirectToAction(
                        "Index",
                        "BlogPost",
                        new { area = "" });

                case BlogPostServiceStatus.BlogPostNotFound:

                    return NotFound();

                case BlogPostServiceStatus.Forbidden:

                    return Forbid();

                default:

                    TempData["ErrorMessage"] =
                        "Unable to delete the article. Please try again.";

                    return RedirectToAction(
                        nameof(Delete),
                        new { id });

            }
        }




        private async Task<IActionResult> SaveBlogPostAsync(
            BlogPostFormInputModel inputModel,
            Guid? id)
        {
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return await this.RedisplayFormAsync(inputModel, id, userId.Value);
            }

            var request = new SaveBlogPostRequestModel
            {
                Id = id,
                UserId = userId.Value,
                Title = inputModel.Title,
                ShortText = inputModel.ShortText,
                FullText = inputModel.FullText,
                ExistingImageIds = inputModel.ExistingImageIds ?? new(),
                ImageOrder = inputModel.ImageOrder ?? new()
            };

            SaveBlogPostResponseModel response;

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
                    ? await this.blogPostService.EditBlogPostAsync(request)
                    : await this.blogPostService.CreateBlogPostAsync(request);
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
                case BlogPostServiceStatus.Success:

                    return RedirectToAction(
                        "Details",
                        "BlogPost",
                        new
                        {
                            area = "",
                            id = response.BlogPostId
                        });

                case BlogPostServiceStatus.BlogPostNotFound:

                    return NotFound();

                case BlogPostServiceStatus.Forbidden:

                    return Forbid();

                case BlogPostServiceStatus.InvalidImage:

                    ModelState.AddModelError(
                        nameof(inputModel.Images),
                        response.ErrorMessage ?? "Invalid images.");

                    break;

                case BlogPostServiceStatus.ImageUploadFailed:

                    ModelState.AddModelError(
                        string.Empty,
                        "Image upload failed. Please try again.");

                    break;

                default:

                    ModelState.AddModelError(
                        string.Empty,
                        "Unable to save the article. Please try again.");

                    break;
            }

            return await this.RedisplayFormAsync(inputModel, id, userId.Value);

        }

        private async Task<IActionResult> RedisplayFormAsync(
            BlogPostFormInputModel inputModel,
            Guid? id,
            Guid userId)
        {
            if (id.HasValue)
            {
                GetBlogPostForEditResponseModel response =
                    await this.blogPostService.GetBlogPostForEditAsync(id.Value, userId);

                switch (response.Status)
                {
                    case BlogPostServiceStatus.BlogPostNotFound:
                        return NotFound();

                    case BlogPostServiceStatus.Forbidden:
                        return Forbid();

                    case BlogPostServiceStatus.Success:
                        break;

                    default:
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

            ModelState.Remove(nameof(inputModel.ExistingImages));
            ModelState.Remove(nameof(inputModel.ExistingImageIds));
            ModelState.Remove(nameof(inputModel.ImageOrder));

            return View(
                id.HasValue ? "Edit" : "Create",
                inputModel);

        }

        private static void PopulateExistingImages(
            BlogPostFormInputModel model,
            GetBlogPostForEditResponseModel response)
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

    }
}