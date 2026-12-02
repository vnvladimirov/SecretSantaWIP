using Microsoft.AspNetCore.Http;

namespace SecretSanta.Services
{
    public interface IProfilePictureService
    {
        Task<string> SaveAsync(
            IFormFile file,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(string? fileName);
    }
}