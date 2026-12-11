namespace TheWindCorner.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Mvc;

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
            Guid? userId = this.GetUserId();

            if (!userId.HasValue)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return View(inputModel);
            }

            var request = new SaveBlogPostRequestModel
            {
                UserId = userId.Value,
                Title = inputModel.Title,
                ShortText = inputModel.ShortText,
                FullText = inputModel.FullText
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

                response = await this.blogPostService.CreateBlogPostAsync(request);
            }
            finally
            {
                foreach (var imsge in request.Images)
                {
                    await imsge.Content.DisposeAsync();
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
                        "Unable to publish the article. Please try again.");

                    break;

            }

            inputModel.Images = new();

            return View(inputModel);
        }
    }
}