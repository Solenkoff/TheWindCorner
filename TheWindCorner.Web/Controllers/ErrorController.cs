namespace TheWindCorner.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;


    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class ErrorController : Controller
    {
        [Route("Error/{statusCode:int}")]
        public IActionResult Index(int statusCode)
        {
            if (statusCode < 400 || statusCode > 599)
            {
                statusCode = 404;
            }

            Response.StatusCode = statusCode;

            return View(statusCode);
        }

    }

}