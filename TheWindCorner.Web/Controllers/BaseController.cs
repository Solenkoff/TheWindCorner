namespace TheWindCorner.Web.Controllers
{
    using System.Security.Claims;

    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Authorize]
    [AutoValidateAntiforgeryToken]
    public abstract class BaseController : Controller
    {
        protected Guid? GetUserId()
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(userId, out Guid id) ? id : null;
        }

        protected string? GetUserEmail()
            => User.FindFirstValue(ClaimTypes.Email);

        protected bool IsUserAuthenticated
            => User.Identity?.IsAuthenticated ?? false;
    }
}