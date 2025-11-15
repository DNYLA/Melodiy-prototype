namespace Melodiy.Integrations.Minio;

using Microsoft.Extensions.Diagnostics.HealthChecks;

using Minio;
using Minio.DataModel.Args;

/// <summary>
/// Health check for MinIO connectivity
/// </summary>
public class MinioHealthCheck : IHealthCheck
{
    private readonly IMinioClient _minioClient;

    public MinioHealthCheck(IMinioClient minioClient)
    {
        _minioClient = minioClient;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Try to list buckets to verify connectivity
            await _minioClient.ListBucketsAsync(cancellationToken);

            return HealthCheckResult.Healthy("MinIO is accessible");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "MinIO is not accessible",
                exception: ex);
        }
    }
}
