namespace TheWindCorner.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using TheWindCorner.Web.Controllers;

    using static TheWindCorner.Common.RoleConstants;

    [Area("Admin")]
    [Authorize(Roles = AdminOrModeratorRoles)]
    [AutoValidateAntiforgeryToken]
    public abstract class BaseAdminController : BaseController
    {

    }

}