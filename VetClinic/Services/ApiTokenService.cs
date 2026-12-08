using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public interface IApiTokenService
    {
        Task<List<ApiToken>> GetTokensAsync(string userId);

        // Token is the plain token. It is shown to the user once and never stored.
        Task<(ServiceResult Result, string? Token)> CreateAsync(string userId, string name);
        Task<ServiceResult> DeleteAsync(string userId, int id);

        // Returns the owner of a token, or null if the token is unknown.
        Task<string?> FindUserIdAsync(string token);
    }

    public class ApiTokenService(ApplicationDbContext db) : IApiTokenService
    {
        public const int MaxTokensPerUser = 10;

        // Every token starts with "vc_" so it is easy to recognize (VetClinic).
        private const string Prefix = "vc_";

        public Task<List<ApiToken>> GetTokensAsync(string userId) =>
            db.ApiTokens
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

        public async Task<(ServiceResult Result, string? Token)> CreateAsync(string userId, string name)
        {
            name = name.Trim();
            if (name.Length is 0 or > 50)
                return (ServiceResult.Fail("Name must be 1-50 characters."), null);

            if (await db.ApiTokens.CountAsync(t => t.UserId == userId) >= MaxTokensPerUser)
                return (ServiceResult.Fail($"You can have at most {MaxTokensPerUser} tokens. Delete one first."), null);

            // 32 random bytes from the operating system's secure random generator.
            var token = Prefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

            db.ApiTokens.Add(new ApiToken
            {
                UserId = userId,
                Name = name,
                TokenHash = Hash(token),
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
            return (ServiceResult.Success(), token);
        }

        public async Task<ServiceResult> DeleteAsync(string userId, int id)
        {
            var token = await db.ApiTokens.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (token is null)
                return ServiceResult.NotFound("Token not found.");

            db.ApiTokens.Remove(token);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<string?> FindUserIdAsync(string token)
        {
            if (!token.StartsWith(Prefix))
                return null;

            // The same token always gives the same hash, so it can be looked up.
            var hash = Hash(token);
            var saved = await db.ApiTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
            if (saved is null)
                return null;

            saved.LastUsedAt = DateTime.Now;
            await db.SaveChangesAsync();
            return saved.UserId;
        }

        // SHA-256 as 64 hex characters.
        private static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}
