# Testing Guide for Melodiy

This guide explains the testing strategy for the Melodiy server and helps you choose the right testing approach.

## Testing Philosophy

> "Write tests that give you confidence your code works, not tests that give you 100% coverage."

Our testing strategy follows the **Testing Pyramid**:

```
        /\
       /  \
      / E2E \         Small number of end-to-end tests
     /-------\
    /         \
   / Integration\    Moderate number of integration tests
  /-------------\
 /               \
/   Unit Tests    \  Large number of fast unit tests
-------------------
```

## Test Projects

### 1. Melodiy.Features.Tests (Unit Tests)
**Purpose**: Test individual components in isolation

**When to use**:
- Testing business logic in services
- Testing MediatR command/query handlers
- Testing validation logic
- Testing error handling
- Testing edge cases

**Characteristics**:
- ⚡ Fast (milliseconds)
- 🔒 Isolated (no database, no external dependencies)
- 🎯 Focused (one component at a time)
- 🔄 Mocked dependencies

**Example**:
```csharp
// Testing AuthenticationService.Register method
[Fact]
public async Task Register_WithExistingUsername_ThrowsApiException()
{
    // Mock repository returns true for username exists
    _mockUserRepository
        .Setup(x => x.ExistsAsync(username))
        .ReturnsAsync(true);

    // Act & Assert
    await act.Should().ThrowAsync<ApiException>();
}
```

### 2. Melodiy.Integration.Tests (Integration Tests)
**Purpose**: Test that different parts work together correctly

**When to use**:
- Testing API endpoints end-to-end
- Testing authentication flows
- Testing database interactions
- Testing complete user workflows
- Verifying data persistence

**Characteristics**:
- 🐢 Slower (seconds)
- 🔗 Connected (real database via TestContainers)
- 🌐 Full stack (API → Service → Database)
- ✅ High confidence

**Example**:
```csharp
// Testing full registration workflow
[Fact]
public async Task Register_WithValidData_CreatesUserAndReturnsTokens()
{
    // Make actual HTTP request to API
    var response = await Client.PostAsJsonAsync("/api/auth/register", request);

    // Verify response
    response.StatusCode.Should().Be(HttpStatusCode.OK);

    // Verify database
    var userExists = await ExecuteDbAsync(async db =>
        await db.Users.AnyAsync(u => u.Username == request.Username));
}
```

## Decision Matrix: Which Test Should I Write?

| Scenario | Unit Test | Integration Test |
|----------|-----------|------------------|
| Testing business logic | ✅ | ❌ |
| Testing validation rules | ✅ | ❌ |
| Testing error handling | ✅ | ⚠️ (optional) |
| Testing MediatR handlers | ✅ | ❌ |
| Testing API endpoints | ❌ | ✅ |
| Testing authentication flows | ⚠️ (partial) | ✅ |
| Testing database queries | ❌ | ✅ |
| Testing full user workflows | ❌ | ✅ |
| Testing edge cases | ✅ | ❌ |
| Testing third-party integrations | ✅ (mocked) | ⚠️ (if needed) |

## Quick Start

### Running All Tests
```bash
# Run all tests (unit + integration)
dotnet test

# Run only unit tests (fast)
dotnet test Melodiy.Features.Tests

# Run only integration tests
dotnet test Melodiy.Integration.Tests

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Prerequisites

**Unit Tests**:
- ✅ .NET 8 SDK
- ✅ That's it!

**Integration Tests**:
- ✅ .NET 8 SDK
- ✅ Docker (for TestContainers)

## Test Organization

### Folder Structure
```
server/
├── Melodiy.Features.Tests/           # Unit tests
│   ├── Authentication/
│   │   └── AuthenticationServiceTests.cs
│   ├── Track/
│   │   └── CreateTrackCommandHandlerTests.cs
│   ├── Helpers/
│   │   └── TestDataBuilder.cs
│   └── README.md
├── Melodiy.Integration.Tests/        # Integration tests
│   ├── Infrastructure/
│   │   ├── IntegrationTestWebAppFactory.cs
│   │   └── IntegrationTestBase.cs
│   ├── Authentication/
│   │   └── AuthenticationIntegrationTests.cs
│   ├── Track/
│   │   └── TrackCreationIntegrationTests.cs
│   └── README.md
└── TESTING.md                         # This file
```

### Naming Conventions

**Test Classes**:
- Unit: `{ClassName}Tests.cs` (e.g., `AuthenticationServiceTests.cs`)
- Integration: `{Feature}IntegrationTests.cs` (e.g., `AuthenticationIntegrationTests.cs`)

**Test Methods**:
```csharp
[Fact]
public async Task MethodName_Scenario_ExpectedBehavior()
{
    // Example: Register_WithExistingUsername_ThrowsApiException
}
```

## Best Practices

### 1. Write Tests First (TDD) or Alongside Code
```
❌ Write feature → Deploy → Write tests later (maybe)
✅ Write feature → Write tests → Deploy
✅ Write test → Write feature → Deploy (TDD)
```

### 2. Follow the AAA Pattern
```csharp
[Fact]
public async Task Example()
{
    // Arrange - Set up test data and dependencies
    var service = new MyService(_mockRepository.Object);

    // Act - Execute the method being tested
    var result = await service.DoSomething();

    // Assert - Verify the results
    result.Should().NotBeNull();
}
```

### 3. Test Behavior, Not Implementation
```csharp
// ❌ Bad - Testing implementation details
[Fact]
public async Task SaveUser_CallsRepositoryAddMethod()
{
    await service.SaveUser(user);
    _mockRepository.Verify(x => x.Add(user), Times.Once);
}

// ✅ Good - Testing behavior
[Fact]
public async Task SaveUser_WithValidUser_PersistsToDatabase()
{
    var userId = await service.SaveUser(user);

    var savedUser = await ExecuteDbAsync(db => db.Users.FindAsync(userId));
    savedUser.Should().NotBeNull();
}
```

### 4. Keep Tests Independent
```csharp
// ❌ Bad - Tests depend on each other
[Fact]
public async Task Test1_CreateUser() { /* creates userId = 1 */ }

[Fact]
public async Task Test2_GetUser() { /* assumes userId = 1 exists */ }

// ✅ Good - Each test is independent
[Fact]
public async Task Test1_CreateUser()
{
    var userId = await CreateTestUser();
    // Test with userId
}

[Fact]
public async Task Test2_GetUser()
{
    var userId = await CreateTestUser(); // Create its own test data
    // Test with userId
}
```

### 5. Use Descriptive Test Names
Test names should clearly describe:
- What is being tested
- Under what conditions
- What the expected outcome is

```csharp
✅ Register_WithValidData_ReturnsAuthenticationResult
✅ RefreshToken_WithExpiredToken_ThrowsApiException
✅ CreateTrack_WithInvalidArtist_ReturnsNotFound

❌ TestRegister
❌ Test1
❌ ItWorks
```

## Coverage Goals

### Target Coverage
- **Overall**: 70-80% code coverage
- **Critical Features** (Auth, Payments): 90%+ coverage
- **Business Logic**: 80%+ coverage

### What NOT to Test
Don't waste time testing:
- Auto-generated code
- Simple DTOs/Models without logic
- Framework code (ASP.NET, EF Core)
- Configuration classes
- Trivial getters/setters

### Measuring Coverage
```bash
# Generate coverage report
dotnet test --collect:"XPlat Code Coverage"

# Generate HTML report (requires reportgenerator)
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage-report"
```

## Real-World Examples

### Example 1: Testing Authentication

**Unit Test** (AuthenticationServiceTests.cs):
```csharp
// Tests business logic in isolation
[Fact]
public async Task Register_WithExistingUsername_ThrowsApiException()
{
    _mockUserRepository.Setup(x => x.ExistsAsync(username)).ReturnsAsync(true);
    await act.Should().ThrowAsync<ApiException>();
}
```

**Integration Test** (AuthenticationIntegrationTests.cs):
```csharp
// Tests full workflow including API and database
[Fact]
public async Task Register_WithValidData_CreatesUserAndReturnsTokens()
{
    var response = await Client.PostAsJsonAsync("/api/auth/register", request);
    response.StatusCode.Should().Be(HttpStatusCode.OK);

    var userExists = await ExecuteDbAsync(db =>
        db.Users.AnyAsync(u => u.Username == request.Username));
    userExists.Should().BeTrue();
}
```

### Example 2: Testing Track Creation

**Unit Test** (CreateTrackCommandHandlerTests.cs):
```csharp
// Tests handler logic with mocked dependencies
[Fact]
public async Task Handle_WithInvalidArtist_ThrowsApiException()
{
    _mockMediator.Setup(x => x.Send(...)).ReturnsAsync((ArtistResponse?)null);
    await act.Should().ThrowAsync<ApiException>();
}
```

**Integration Test** (TrackCreationIntegrationTests.cs):
```csharp
// Tests full track creation workflow
[Fact]
public async Task Track_CRUDOperations_WorkEndToEnd()
{
    var trackId = await CreateTestTrack(...);
    var response = await Client.GetAsync($"/api/track/{trackId}");
    response.StatusCode.Should().Be(HttpStatusCode.OK);
}
```

## Common Patterns

### Pattern 1: Testing Exceptions
```csharp
[Fact]
public async Task Method_WithInvalidInput_ThrowsApiException()
{
    Func<Task> act = async () => await _sut.Method(invalidInput);

    await act.Should().ThrowAsync<ApiException>()
        .Where(e => e.StatusCode == HttpStatusCode.BadRequest)
        .Where(e => e.Message.Contains("expected message"));
}
```

### Pattern 2: Verifying Mock Calls
```csharp
[Fact]
public async Task Method_CallsDependencyCorrectly()
{
    await _sut.Method(input);

    _mockDependency.Verify(
        x => x.DoSomething(It.Is<Param>(p => p.Value == expected)),
        Times.Once);
}
```

### Pattern 3: Testing Async Methods
```csharp
[Fact]
public async Task AsyncMethod_ReturnsExpectedValue()
{
    _mockRepository
        .Setup(x => x.GetAsync(id))
        .ReturnsAsync(expectedValue);

    var result = await _sut.AsyncMethod(id);

    result.Should().Be(expectedValue);
}
```

## Troubleshooting

### Tests Fail with "Docker not running"
**Solution**: Start Docker Desktop (for integration tests)

### Tests are Slow
**Solution**:
- Run unit tests first: `dotnet test Melodiy.Features.Tests`
- Integration tests need Docker and are slower by nature
- Consider running integration tests only before commits

### Flaky Tests
**Causes**:
- Tests depending on each other
- Tests using hardcoded data
- Tests with timing issues

**Solutions**:
- Use unique test data: `Guid.NewGuid()`
- Make tests independent
- Avoid Thread.Sleep, use proper async/await

### Coverage is Low
**Solutions**:
1. Focus on critical paths first (authentication, core business logic)
2. Don't aim for 100% - focus on valuable tests
3. Use coverage reports to identify untested code

## CI/CD Integration

### GitHub Actions Example
```yaml
name: Tests

on: [push, pull_request]

jobs:
  unit-tests:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      - name: Run Unit Tests
        run: dotnet test Melodiy.Features.Tests

  integration-tests:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      - name: Run Integration Tests
        run: dotnet test Melodiy.Integration.Tests
```

## Additional Resources

### Testing Frameworks
- [xUnit Documentation](https://xunit.net/)
- [Moq Documentation](https://github.com/moq/moq4)
- [FluentAssertions](https://fluentassertions.com/)
- [TestContainers](https://dotnet.testcontainers.org/)

### Best Practices
- [Unit Testing Best Practices](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)
- [Integration Testing in ASP.NET Core](https://docs.microsoft.com/en-us/aspnet/core/test/integration-tests)
- [Test-Driven Development](https://martinfowler.com/bliki/TestDrivenDevelopment.html)

## Next Steps

1. ✅ Review existing test examples
2. ✅ Run tests locally: `dotnet test`
3. ✅ Write tests for new features
4. ✅ Set up CI/CD to run tests automatically
5. ✅ Monitor and improve code coverage

---

**Questions?** Check the individual README files in each test project for more details.
