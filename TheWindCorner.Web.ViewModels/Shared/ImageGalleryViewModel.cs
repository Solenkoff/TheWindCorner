namespace TheWindCorner.Web.ViewModels.Shared
{

    public class ImageGalleryViewModel
    {
        public IEnumerable<string> ImagePaths { get; set; }
            = new List<string>();

        public string AltText { get; set; } = null!;

        public bool IsPortrait { get; set; }

        public string? StatusLabel { get; set; }

    }

}