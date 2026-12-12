namespace VetClinic.Services
{
    // Saves pet photos on disk. The database only keeps the file name.
    public interface IPhotoStorage
    {
        // Returns an error message, or null when the photo is acceptable.
        Task<string?> ValidateAsync(IFormFile photo);

        // Saves the photo and returns its new file name.
        Task<string> SaveAsync(IFormFile photo);

        // Copies a photo file from disk (used for the sample data) and returns its new file name.
        string SaveCopy(string sourcePath);

        void Delete(string fileName);

        // Full path of a saved photo, or null if the file is missing.
        string? GetFilePath(string fileName);
    }
}
