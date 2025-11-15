var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache");

builder.AddProject<Projects.Melodiy_Web>("webapi")
       .WithExternalHttpEndpoints()
       .WithHttpHealthCheck("/health")
       .WithReference(cache)
       .WaitFor(cache);

builder.Build().Run();
