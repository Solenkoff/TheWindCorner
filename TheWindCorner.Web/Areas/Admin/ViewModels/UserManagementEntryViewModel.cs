namespace TheWindCorner.Web.Areas.Admin.ViewModels
{
    public class UserManagementEntryViewModel
    {
        public Guid Id { get; set; }

        public string UserName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public IList<string> Roles { get; set; } = new List<string>();

        public bool IsCurrentUser { get; set; }

    }

}