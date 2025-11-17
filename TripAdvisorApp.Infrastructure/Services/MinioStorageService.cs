using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel;
using Minio.DataModel.Args;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TripAdvisorApp.Application.Services;

namespace TripAdvisorApp.Infrastructure.Services
{
    public class MinioOptions
    {
        public string Endpoint { get; set; } = "";
        public string AccessKey { get; set; } = "";
        public string SecretKey { get; set; } = "";
        public string Bucket { get; set; } = "";
        public bool UseSSL { get; set; } = false;
    }

    public class MinioStorageService : IStorageService
    {
        private readonly IMinioClient _client;
        private readonly MinioOptions _options;

        public MinioStorageService(IConfiguration configuration)
        {
            _options = configuration.GetSection("Minio").Get<MinioOptions>() ?? throw new ArgumentNullException(nameof(configuration));

            _client = new MinioClient()
                .WithEndpoint(_options.Endpoint)
                .WithCredentials(_options.AccessKey, _options.SecretKey)
                .WithSSL(_options.UseSSL)
                .Build();

            // Ensure bucket exists at startup (synchronous wait)
            EnsureBucketExistsAsync().GetAwaiter().GetResult();
        }

        private async Task EnsureBucketExistsAsync()
        {
            bool exists = await _client.BucketExistsAsync(new BucketExistsArgs().WithBucket(_options.Bucket));
            if (!exists)
            {
                await _client.MakeBucketAsync(new MakeBucketArgs().WithBucket(_options.Bucket));
            }
        }

        public async Task<string> UploadAsync(Stream data, string contentType, string? objectName = null, CancellationToken cancellationToken = default)
        {
            objectName ??= Guid.NewGuid().ToString();

            Stream uploadStream = data;
            long size;
            if (data.CanSeek)
            {
                data.Position = 0;
                size = data.Length;
            }
            else
            {
                // Copy to MemoryStream to determine length
                var ms = new MemoryStream();
                await data.CopyToAsync(ms, cancellationToken);
                ms.Position = 0;
                uploadStream = ms;
                size = ms.Length;
            }

            var putArgs = new PutObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectName)
                .WithStreamData(uploadStream)
                .WithObjectSize(size)
                .WithContentType(contentType);

            await _client.PutObjectAsync(putArgs, CancellationToken.None);
            return objectName;
        }

        public async Task<Uri> GetPresignedUrlAsync(string objectName, TimeSpan expires)
        {
            string url = await _client.PresignedGetObjectAsync(new PresignedGetObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectName)
                .WithExpiry((int)expires.TotalSeconds));

            return new Uri(url);
        }

        public async Task<Uri> GetPresignedPutUrlAsync(string objectName, TimeSpan expires, string? contentType = null)
        {
            string url = await _client.PresignedPutObjectAsync(new PresignedPutObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectName)
                .WithExpiry((int)expires.TotalSeconds));

            return new Uri(url);
        }

        public async Task DeleteAsync(string objectName, CancellationToken cancellationToken = default)
        {
            await _client.RemoveObjectAsync(new RemoveObjectArgs().WithBucket(_options.Bucket).WithObject(objectName));
        }
    }
}
