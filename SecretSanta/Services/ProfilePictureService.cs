
using SkiaSharp;

namespace SecretSanta.Services
{
    public class ProfilePictureService : IProfilePictureService
    {
        private const long MaxFileSize = 2 * 1024 * 1024;
        private const int MaxDimension = 4096;
        private const int OutputSize = 256;
        private const int ImageQuality = 85;

        private readonly string _storagePath;

        public ProfilePictureService(IWebHostEnvironment environment)
        {
            _storagePath = Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "ProfilePictures");
        }

        public async Task<string> SaveAsync(
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            if (file.Length == 0)
            {
                throw new InvalidDataException(
                    "Please select an image.");
            }

            if (file.Length > MaxFileSize)
            {
                throw new InvalidDataException(
                    "The image cannot exceed 2 MB.");
            }

            using var stream = file.OpenReadStream();
            using var codec = SKCodec.Create(stream);

            if (codec == null)
            {
                throw new InvalidDataException(
                    "The selected file is not a valid image.");
            }

            if (codec.EncodedFormat is not
                (SKEncodedImageFormat.Jpeg or
                 SKEncodedImageFormat.Png or
                 SKEncodedImageFormat.Webp))
            {
                throw new InvalidDataException(
                    "Only JPEG, PNG and WebP images are supported.");
            }

            if (codec.Info.Width <= 0 ||
                codec.Info.Height <= 0 ||
                codec.Info.Width > MaxDimension ||
                codec.Info.Height > MaxDimension)
            {
                throw new InvalidDataException(
                    "Image dimensions cannot exceed 4096 x 4096.");
            }

            if (codec.FrameCount > 1)
            {
                throw new InvalidDataException(
                    "Animated images are not supported.");
            }

            using var original = new SKBitmap(
                codec.Info.Width,
                codec.Info.Height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            var decodeResult = codec.GetPixels(
                original.Info,
                original.GetPixels());

            if (decodeResult != SKCodecResult.Success)
            {
                throw new InvalidDataException(
                    "The image could not be decoded.");
            }

            int cropSize = Math.Min(
                original.Width,
                original.Height);

            int x = (original.Width - cropSize) / 2;
            int y = (original.Height - cropSize) / 2;

            var sourceRect = new SKRect(
                x,
                y,
                x + cropSize,
                y + cropSize);

            var destinationRect = new SKRect(
                0, 0, OutputSize, OutputSize);

            using var resized = new SKBitmap(
                OutputSize,
                OutputSize,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

            using (var canvas = new SKCanvas(resized))
            {
                canvas.Clear(SKColors.Transparent);

                using var image = SKImage.FromBitmap(original);

                var sampling = new SKSamplingOptions(
                    SKFilterMode.Linear,
                    SKMipmapMode.None);

                canvas.DrawImage(
                    image,
                    sourceRect,
                    destinationRect,
                    sampling);

                canvas.Flush();
            }

            using var finalImage = SKImage.FromBitmap(resized);

            using var encoded = finalImage.Encode(
                SKEncodedImageFormat.Webp,
                ImageQuality);

            if (encoded == null)
            {
                throw new InvalidDataException(
                    "The image could not be processed.");
            }

            Directory.CreateDirectory(_storagePath);

            var fileName = $"{Guid.NewGuid():N}.webp";
            var filePath = Path.Combine(_storagePath, fileName);

            try
            {
                await using var output = new FileStream(
                    filePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None);

                await output.WriteAsync(
                    encoded.ToArray(),
                    cancellationToken);
            }
            catch
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }

                throw;
            }

            return fileName;
        }

        public Task DeleteAsync(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return Task.CompletedTask;
            }

            if (!fileName.EndsWith(
                    ".webp",
                    StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(
                    Path.GetFileNameWithoutExtension(fileName),
                    "N",
                    out _) ||
                fileName != Path.GetFileName(fileName))
            {
                throw new InvalidDataException(
                    "Invalid profile picture filename.");
            }

            var filePath = Path.Combine(_storagePath, fileName);

            File.Delete(filePath);

            return Task.CompletedTask;
        }
    }
}
