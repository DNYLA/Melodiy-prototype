# Melodiy.Integration.Tests

This project contains **integration tests** for the Melodiy application.

## Overview

Integration tests verify that different parts of the application work correctly together, including:
- API endpoints
- Database interactions
- Authentication flows
- Full request/response cycles

Unlike unit tests, integration tests use **real dependencies** including a real PostgreSQL database (via TestContainers).

## Technologies Used

- **xUnit 2.9.2** - Testing framework
- **TestContainers 3.11.0** - Provides disposable PostgreSQL containers for testing
- **Microsoft.AspNetCore.Mvc.Testing 8.0.11** - WebApplicationFactory for in-memory API testing
- **FluentAssertions 7.0.0** - Readable assertion library

## Prerequisites

### Docker Required
TestContainers requires Docker to be running on your machine:
- **Windows/Mac**: Install [Docker Desktop](https://www.docker.com/products/docker-desktop)
- **Linux**: Install Docker Engine

Verify Docker is running:
```bash
docker --version
docker ps
```

## Running Tests

### Command Line
```bash
# Run all integration tests
dotnet test Melodiy.Integration.Tests

# Run with detailed output
dotnet test Melodiy.Integration.Tests --logger "console;verbosity=detailed"

# Run specific test class
dotnet test --filter "FullyQualifiedName~AuthenticationIntegrationTests"
```

### Visual Studio / Rider
- Open Test Explorer
- Click "Run All" to execute all tests
- Right-click individual tests to run or debug specific tests

**Note**: Integration tests are slower than unit tests because they:
- Start a PostgreSQL container
- Run database migrations
- Make actual HTTP requests
- Clean up resources

## Test Structure

```
Melodiy.Integration.Tests/
├── Infrastructure/
│   ├── IntegrationTestWebAppFactory.cs  # Custom WebApplicationFactory with TestContainers
│   └── IntegrationTestBase.cs           # Base class for all integration tests
├── Authentication/
│   └── AuthenticationIntegrationTests.cs # End-to-end authentication tests
├── Track/
│   └── TrackCreationIntegrationTests.cs  # End-to-end track creation tests
└── README.md
```

## How It Works

### 1. TestContainers
TestContainers automatically:
- Downloads PostgreSQL Docker image (postgres:16-alpine)
- Starts a container before tests run
- Runs database migrations
- Provides a connection string
- Stops and removes the container after tests complete

### 2. WebApplicationFactory
Creates an in-memory version of your API that:
- Uses the TestContainers database
- Runs the full ASP.NET Core pipeline
- Allows making HTTP requests to your controllers
- Isolates tests from external dependencies

### 3. Test Lifecycle
```
Test Suite Start
  → Start PostgreSQL Container
  → Run Migrations
  → Execute Tests
  → Cleanup Database
  → Stop Container
Test Suite End
```

## Writing Integration Tests

### Example: Testing an API Endpoint

```csharp
public class MyFeatureIntegrationTests : IntegrationTestBase
{
    public MyFeatureIntegrationTests(IntegrationTestWebAppFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task CreateItem_WithValidData_ReturnsCreated()
    {
        // Arrange
        var (accessToken, userId) = await CreateAuthenticatedUser();
        SetAuthorizationHeader(accessToken);

        var request = new CreateItemRequest
        {
            Name = "Test Item"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/items", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ItemResponse>();
        result.Should().NotBeNull();
        result!.Name.Should().Be(request.Name);

        // Verify in database
        var itemExists = await ExecuteDbAsync(async db =>
            await db.Items.AnyAsync(i => i.Name == request.Name));
        itemExists.Should().BeTrue();

        // Cleanup
        ClearAuthorizationHeader();
    }
}
```

### Example: Testing with Database Setup

```csharp
[Fact]
public async Task GetItem_WithExistingItem_ReturnsItem()
{
    // Arrange - Create test data in database
    var itemId = await ExecuteDbAsync(async db =>
    {
        var item = new Item { Name = "Test Item" };
        db.Items.Add(item);
        await db.SaveChangesAsync();
        return item.Id;
    });

    var (accessToken, _) = await CreateAuthenticatedUser();
    SetAuthorizationHeader(accessToken);

    // Act
    var response = await Client.GetAsync($"/api/items/{itemId}");

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);

    ClearAuthorizationHeader();
}
```

## Base Class Helpers

The `IntegrationTestBase` class provides helpful methods:

### HTTP Client Helpers
```csharp
// Set authorization header for authenticated requests
SetAuthorizationHeader(token);

// Clear authorization header
ClearAuthorizationHeader();

// The HTTP client is available via the Client property
var response = await Client.GetAsync("/api/endpoint");
```

### Database Helpers
```csharp
// Execute database operations
await ExecuteDbAsync(async db =>
{
    var user = new User { Username = "test" };
    db.Users.Add(user);
    await db.SaveChangesAsync();
});

// Execute database queries
var result = await ExecuteDbAsync(async db =>
{
    return await db.Users.FirstOrDefaultAsync(u => u.Username == "test");
});
```

## Best Practices

### 1. Use Unique Test Data
Always use unique identifiers to avoid test conflicts:
```csharp
var username = $"testuser_{Guid.NewGuid()}";
```

### 2. Test Complete Workflows
Integration tests should test realistic user scenarios:
```csharp
[Fact]
public async Task UserWorkflow_RegisterLoginCreateContent_WorksEndToEnd()
{
    // 1. Register
    var registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);

    // 2. Login
    var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginRequest);

    // 3. Create content
    SetAuthorizationHeader(token);
    var createResponse = await Client.PostAsJsonAsync("/api/content", contentRequest);

    // All steps should succeed
    registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
}
```

### 3. Verify Database State
Always verify that database changes happened correctly:
```csharp
var itemExists = await ExecuteDbAsync(async db =>
    await db.Items.AnyAsync(i => i.Id == expectedId));
itemExists.Should().BeTrue();
```

### 4. Clean Up Authorization
Always clear authorization headers after tests:
```csharp
// At the end of each test that uses authentication
ClearAuthorizationHeader();
```

### 5. Test Error Scenarios
Don't just test happy paths:
```csharp
[Fact]
public async Task CreateItem_WithoutAuthentication_ReturnsUnauthorized()
{
    var response = await Client.PostAsJsonAsync("/api/items", new { });
    response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
}

[Fact]
public async Task GetItem_WithInvalidId_ReturnsNotFound()
{
    SetAuthorizationHeader(token);
    var response = await Client.GetAsync("/api/items/invalid-id");
    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
}
```

## What to Test

### ✅ DO Test:
- Complete API workflows (register → login → create content)
- Authentication and authorization
- Database constraints and relationships
- API endpoint responses and status codes
- Error handling across layers
- Data persistence and retrieval

### ❌ DON'T Test:
- Individual business logic (use unit tests)
- Every possible input combination (use unit tests)
- Third-party integrations (use mocks in unit tests)

## Performance Considerations

### Test Execution Time
- Integration tests are slower than unit tests (typically 2-10 seconds each)
- Container startup adds ~5-15 seconds to the first test
- Subsequent tests reuse the same container (faster)

### Tips for Faster Tests
1. **Minimize database operations**: Only create necessary test data
2. **Run unit tests first**: Catch issues quickly before running integration tests
3. **Use parallel test execution** (xUnit does this by default for different classes)
4. **Keep integration tests focused**: Test workflows, not every edge case

## Common Issues

### Docker Not Running
```
Error: Docker is not running
```
**Solution**: Start Docker Desktop or Docker Engine

### Port Conflicts
```
Error: Port 5432 is already in use
```
**Solution**: TestContainers automatically assigns random ports, but ensure no PostgreSQL is running on default ports

### Slow First Run
The first test run downloads the PostgreSQL Docker image (~80MB). Subsequent runs are much faster.

## Existing Test Examples

### Authentication Integration Tests
See `Authentication/AuthenticationIntegrationTests.cs` for examples of:
- User registration flow
- Token refresh workflow
- Logout and token cleanup
- Authentication error scenarios

### Track Integration Tests
See `Track/TrackCreationIntegrationTests.cs` for examples of:
- Complete CRUD workflows
- Search functionality
- Authorization checks
- Database relationship verification

## CI/CD Considerations

When running in CI/CD pipelines:
1. Ensure Docker is available in the build environment
2. Use docker-in-docker or privileged containers if needed
3. Consider using a real test database for faster CI runs
4. Set appropriate timeouts for container startup

### GitHub Actions Example
```yaml
name: Integration Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest

    steps:
      - uses: actions/checkout@v3

      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'

      - name: Run Integration Tests
        run: dotnet test Melodiy.Integration.Tests --logger "trx"
```

## Next Steps

1. Write integration tests for critical user workflows
2. Run both unit and integration tests before deploying
3. Set up CI/CD to run tests automatically
4. Monitor test execution time and optimize slow tests

## Additional Resources

- [TestContainers Documentation](https://dotnet.testcontainers.org/)
- [ASP.NET Core Integration Tests](https://docs.microsoft.com/en-us/aspnet/core/test/integration-tests)
- [xUnit Documentation](https://xunit.net/)
- [Testing Best Practices](https://docs.microsoft.com/en-us/dotnet/core/testing/)
