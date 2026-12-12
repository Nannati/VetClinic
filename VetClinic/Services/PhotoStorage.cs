namespace VetClinic.Services
{
    // Photos are kept in App_Data, not in wwwroot. Files in wwwroot can be opened by
    // anyone, but these are only sent by PetsController after it checks the owner.
    public class PhotoStorage(IWebHostEnvironment env) : IPhotoStorage
    {
        public const int MaxSizeMb = 2;

        private string Folder => Path.Combine(env.ContentRootPath, "App_Data", "PetPhotos");

        public Task<string?> ValidateAsync(IFormFile photo) => CheckAsync(photo);

        // Shared with VetPhotoStorage: size, extension and the file's first bytes.
        public static async Task<string?> CheckAsync(IFormFile photo)
        {
            if (photo.Length == 0)
                return "The photo file is empty.";

            if (photo.Length > MaxSizeMb * 1024 * 1024)
                return $"The photo can be at most {MaxSizeMb} MB.";

            var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

            // Every JPG or PNG file starts with the same few bytes. Checking them
            // catches another kind of file that was only renamed to ".jpg".
            byte[]? signature = extension switch
            {
                ".jpg" or ".jpeg" => [0xFF, 0xD8, 0xFF],
                ".png" => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
                _ => null
            };
            if (signature is null)
                return "The photo must be a JPG or PNG file.";

            var start = new byte[signature.Length];
            await using var stream = photo.OpenReadStream();
            var read = await stream.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false);

            return read == start.Length && start.SequenceEqual(signature)
                ? null
                : "This file is not a valid JPG or PNG photo.";
        }

        public async Task<string> SaveAsync(IFormFile photo)
        {
            Directory.CreateDirectory(Folder);

            // A random name: two photos never clash, and the user's file name is not trusted.
            var fileName = Guid.NewGuid() + Path.GetExtension(photo.FileName).ToLowerInvariant();
            await using var file = File.Create(Path.Combine(Folder, fileName));
            await photo.CopyToAsync(file);
            return fileName;
        }

        public string SaveCopy(string sourcePath)
        {
            Directory.CreateDirectory(Folder);
            var fileName = Guid.NewGuid() + Path.GetExtension(sourcePath).ToLowerInvariant();
            File.Copy(sourcePath, Path.Combine(Folder, fileName));
            return fileName;
        }

        public void Delete(string fileName)
        {
            // File.Delete would throw if the folder itself is missing, so check first.
            var path = GetFilePath(fileName);
            if (path is not null)
                File.Delete(path);
        }

        public string? GetFilePath(string fileName)
        {
            var path = Path.Combine(Folder, fileName);
            return File.Exists(path) ? path : null;
        }
    }
}
