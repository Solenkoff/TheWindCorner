namespace TheWindCorner.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data;
    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Web.Areas.Admin.ViewModels;

    using static TheWindCorner.Common.RoleConstants;


    [Authorize(Roles = AdminRoleName)]
    public class UserManagementController : BaseAdminController
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ApplicationDbContext dbContext;

        public UserManagementController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext dbContext)
        {
            this.userManager = userManager;
            this.dbContext = dbContext;
        }


        [HttpGet]
        public async Task<IActionResult> Index()
        {
            Guid? currentUserId = GetUserId();

            List<ApplicationUser> users = await this.userManager.Users
                .AsNoTracking()
                .Where(u => !u.IsDeleted)
                .OrderBy(u => u.UserName)
                .ToListAsync();

            List<UserManagementEntryViewModel> model = new();

            foreach (ApplicationUser user in users)
            {
                model.Add(new UserManagementEntryViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName ?? "Unknown",
                    Email = user.Email ?? "Not provided",
                    Roles = await this.userManager.GetRolesAsync(user),
                    IsCurrentUser = user.Id == currentUserId
                });
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(
            [FromForm] Guid userId,
            [FromForm] string roleName)
        {
            if (!ModelState.IsValid || userId == Guid.Empty)
            {
                return BadRequest();
            }

            if (roleName != UserRoleName &&
                roleName != ModeratorRoleName &&
                roleName != AdminRoleName)
            {
                return BadRequest();
            }

            Guid? currentUserId = GetUserId();

            if (currentUserId == null)
            {
                return Challenge();
            }

            if (userId == currentUserId.Value)
            {
                return Forbid();
            }

            ApplicationUser? user = await this.userManager
                .FindByIdAsync(userId.ToString());

            if (user == null || user.IsDeleted)
            {
                return NotFound();
            }

            IList<string> currentRoles = await this.userManager.GetRolesAsync(user);

            if (currentRoles.Count == 1 &&
                currentRoles.Contains(roleName))
            {
                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await this.dbContext.Database.BeginTransactionAsync();

            if (currentRoles.Count > 0)
            {
                IdentityResult removeResult =
                    await this.userManager.RemoveFromRolesAsync(user, currentRoles);

                if (!removeResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] = "Could not change the user's role.";

                    return RedirectToAction(nameof(Index));
                }
            }

            IdentityResult addResult =
                await this.userManager.AddToRoleAsync(user, roleName);

            if (!addResult.Succeeded)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] = "Could not assign the selected role.";

                return RedirectToAction(nameof(Index));
            }

            IdentityResult stampResult =
                await this.userManager.UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] = "Could not complete the role change.";

                return RedirectToAction(nameof(Index));
            }

            await transaction.CommitAsync();

            TempData["SuccessMessage"] = "User role changed successfully.";

            return RedirectToAction(nameof(Index));

        }

    }
}