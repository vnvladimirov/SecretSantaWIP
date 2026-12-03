using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace SecretSanta.Security
{
    public static class RateLimitingExtensions
    {
        public static IServiceCollection AddSecretSantaRateLimiting(
            this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode =
                    StatusCodes.Status429TooManyRequests;

                options.GlobalLimiter =
                    PartitionedRateLimiter.Create<HttpContext, string>(
                        context =>
                        {
                            if (!HttpMethods.IsPost(
                                context.Request.Method))
                            {
                                return RateLimitPartition.GetNoLimiter(
                                    "unrestricted");
                            }

                            var area = context.Request.RouteValues["area"]
                                ?.ToString();

                            var page = context.Request.RouteValues["page"]
                                ?.ToString()
                                ?.ToLowerInvariant();

                            if (!string.Equals(
                                area,
                                "Identity",
                                StringComparison.OrdinalIgnoreCase))
                            {
                                return RateLimitPartition.GetNoLimiter(
                                    "unrestricted");
                            }

                            var ipAddress = context.Connection
                                .RemoteIpAddress?.ToString() ?? "unknown";

                            var userId = context.User
                                .FindFirstValue(ClaimTypes.NameIdentifier);

                            return page switch
                            {
                                "/account/login" =>
                                    CreateLimiter(
                                        $"login:{ipAddress}",
                                        10,
                                        TimeSpan.FromMinutes(1)),

                                "/account/register" =>
                                    CreateLimiter(
                                        $"register:{ipAddress}",
                                        5,
                                        TimeSpan.FromMinutes(15)),

                                "/account/forgotpassword" =>
                                    CreateLimiter(
                                        $"forgot-password:{ipAddress}",
                                        3,
                                        TimeSpan.FromMinutes(15)),

                                "/account/resendemailconfirmation" =>
                                    CreateLimiter(
                                        $"resend-confirmation:{ipAddress}",
                                        3,
                                        TimeSpan.FromMinutes(15)),

                                "/account/manage/email" =>
                                    CreateLimiter(
                                        $"manage-email:{userId ?? ipAddress}",
                                        3,
                                        TimeSpan.FromMinutes(15)),

                                _ => RateLimitPartition.GetNoLimiter(
                                    "unrestricted")
                            };
                        });

                options.OnRejected = (context, cancellationToken) =>
                {
                    if (context.Lease.TryGetMetadata(
                        MetadataName.RetryAfter,
                        out var retryAfter))
                    {
                        context.HttpContext.Response.Headers["Retry-After"] =
                            Math.Ceiling(retryAfter.TotalSeconds)
                                .ToString(
                                    System.Globalization.CultureInfo.InvariantCulture);
                    }

                    return ValueTask.CompletedTask;
                };
            });

            return services;
        }

        private static RateLimitPartition<string> CreateLimiter(
            string partitionKey,
            int permitLimit,
            TimeSpan window)
        {
            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = window,
                    QueueLimit = 0,
                    AutoReplenishment = true,
                    QueueProcessingOrder =
                        QueueProcessingOrder.OldestFirst
                });
        }
    }
}
