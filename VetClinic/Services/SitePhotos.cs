using VetClinic.Models;

namespace VetClinic.Services
{
    // Finds the photo of a service or a vet in wwwroot/images by name, so the
    // same picture shows on the home page, in the admin tables and on appointment cards.
    //   "Dental Cleaning" -> ~/images/services/dental-cleaning.jpg
    //   "Ayşe Yılmaz"     -> ~/images/vets/ayse-yilmaz.jpg
    // An uploaded vet photo (Veterinarian.PhotoPath) wins over the file found by name.
    // Returns null when there is no such file; the page then shows an icon or initials.
    public class SitePhotos(IWebHostEnvironment env)
    {
        public string? Service(string name) => Find("services", name);

        public string? Vet(Veterinarian vet) =>
            vet.PhotoPath is not null
                ? VetPhotoStorage.UrlFolder + vet.PhotoPath
                : vet.User is null ? null : Find("vets", vet.User.FullName);

        private string? Find(string folder, string name)
        {
            var file = Slug(name) + ".jpg";
            return File.Exists(Path.Combine(env.WebRootPath, "images", folder, file))
                ? $"~/images/{folder}/{file}"
                : null;
        }

        // "Ayşe Yılmaz" -> "ayse-yilmaz": lower case, Turkish letters without their marks,
        // words joined by "-".
        public static string Slug(string name)
        {
            var plain = name.Replace('ı', 'i').Replace('İ', 'I')
                .Normalize(System.Text.NormalizationForm.FormD);
            var letters = plain.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark);
            return string.Join('-', string.Concat(letters).ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
