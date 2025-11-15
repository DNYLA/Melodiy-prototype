var builder = DistributedApplication.CreateBuilder(args);

// Add MinIO for object storage (S3-compatible)
var minio = builder.AddMinio("minio")
    .WithDataVolume()
    .WithImage("minio/minio", "latest")
    .WithEnvironment("MINIO_ROOT_USER", "melodiy")
    .WithEnvironment("MINIO_ROOT_PASSWORD", "melodiy123")
    .WithHttpEndpoint(port: 9000, name: "api")
    .WithHttpEndpoint(port: 9001, name: "console");

// Add Redis for distributed caching
var redis = builder.AddRedis("redis")
    .WithDataVolume()
    .WithRedisCommander();

// Add PostgreSQL (if you need it for your database)
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var database = postgres.AddDatabase("melodiy");

// Add the main API project with all dependencies
var api = builder.AddProject<Projects.Melodiy_Web>("api")
    .WithReference(minio)
    .WithReference(redis)
    .WithReference(database)
    .WithEnvironment("ASPNETCORE_URLS", "http://+:5000")
    .WithHttpEndpoint(port: 5000);

builder.Build().Run();
