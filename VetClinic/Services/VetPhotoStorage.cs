namespace VetClinic.Services
{
    // Saves vet profile photos in wwwroot/uploads/vets. Unlike pet photos these are public
    // (the home page shows them), so they can be served as normal static files.
    // The checks are the same as for pet photos (PhotoStorage.CheckAsync).
    public class VetPhotoStorage(IWebHostEnvironment env)
    {
        public const string UrlFolder = "~/uploads/vets/";

        private string Folder => Path.Combine(env.WebRootPath, "uploads", "vets");

        public Task<string?> ValidateAsync(IFormFile photo) => PhotoStorage.CheckAsync(photo);

        public async Task<string> SaveAsync(IFormFile photo)
        {
            Directory.CreateDirectory(Folder);

            // A random name: two photos never clash, and the uploaded file name is not trusted.
            var fileName = Guid.NewGuid() + Path.GetExtension(photo.FileName).ToLowerInvariant();
            await using var file = File.Create(Path.Combine(Folder, fileName));
            await photo.CopyToAsync(file);
            return fileName;
        }

        public void Delete(string fileName)
        {
            // Only a plain file name is accepted, never a path.
            var path = Path.Combine(Folder, Path.GetFileName(fileName));
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
