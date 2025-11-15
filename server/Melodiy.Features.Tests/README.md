# Melodiy.Features.Tests

This project contains **unit tests** for the Melodiy application features.

## Overview

Unit tests focus on testing individual components in isolation by mocking their dependencies. This allows for fast, reliable tests that verify business logic without needing a database or external services.

## Technologies Used

- **xUnit 2.9.2** - Testing framework
- **Moq 4.20.72** - Mocking framework for creating test doubles
- **FluentAssertions 7.0.0** - Readable assertion library
- **Microsoft.NET.Test.Sdk 17.11.1** - Test SDK

## Running Tests

### Command Line
```bash
# Run all unit tests
dotnet test Melodiy.Features.Tests

# Run with detailed output
dotnet test Melodiy.Features.Tests --logger "console;verbosity=detailed"

# Run specific test class
dotnet test --filter "FullyQualifiedName~AuthenticationServiceTests"

# Run with code coverage
dotnet test Melodiy.Features.Tests --collect:"XPlat Code Coverage"
```

### Visual Studio / Rider
- Open Test Explorer
- Click "Run All" to execute all tests
- Right-click individual tests to run or debug specific tests

## Test Structure

```
Melodiy.Features.Tests/
├── Authentication/
│   └── AuthenticationServiceTests.cs      # Tests for AuthenticationService
├── Track/
│   └── CreateTrackCommandHandlerTests.cs  # Tests for CreateTrackCommandHandler
├── Helpers/
│   └── TestDataBuilder.cs                 # Helper class for building test data
└── README.md
```

## Writing Unit Tests

### Example: Testing a Service

```csharp
public class MyServiceTests
{
    private readonly Mock<IDependency> _mockDependency;
    private readonly MyService _sut; // System Under Test

    public MyServiceTests()
    {
        // Arrange: Set up mocks
        _mockDependency = new Mock<IDependency>();
        _sut = new MyService(_mockDependency.Object);
    }

    [Fact]
    public async Task Method_WithValidInput_ReturnsExpectedResult()
    {
        // Arrange
        var input = "test";
        var expected = "result";

        _mockDependency
            .Setup(x => x.DoSomething(input))
            .ReturnsAsync(expected);

        // Act
        var result = await _sut.Method(input);

        // Assert
        result.Should().Be(expected);
        _mockDependency.Verify(x => x.DoSomething(input), Times.Once);
    }
}
```

### Example: Testing a MediatR Handler

```csharp
public class MyCommandHandlerTests
{
    private readonly Mock<IRepository> _mockRepository;
    private readonly Mock<IMediator> _mockMediator;
    private readonly MyCommandHandler _sut;

    public MyCommandHandlerTests()
    {
        _mockRepository = new Mock<IRepository>();
        _mockMediator = new Mock<IMediator>();
        _sut = new MyCommandHandler(_mockRepository.Object, _mockMediator.Object);
    }

    [Fact]
    public async Task Handle_WithValidCommand_SavesEntity()
    {
        // Arrange
        var command = new MyCommand { Name = "Test" };

        _mockRepository
            .Setup(x => x.SaveAsync(It.IsAny<Entity>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        _mockRepository.Verify(x => x.SaveAsync(
            It.Is<Entity>(e => e.Name == "Test")), Times.Once);
    }
}
```

## Best Practices

### 1. Follow AAA Pattern
- **Arrange**: Set up test data and mocks
- **Act**: Execute the method being tested
- **Assert**: Verify the results

### 2. Use Descriptive Test Names
```csharp
// Good
[Fact]
public async Task Register_WithExistingUsername_ThrowsApiException()

// Bad
[Fact]
public async Task Test1()
```

### 3. Test One Thing Per Test
Each test should verify a single behavior or scenario.

### 4. Use FluentAssertions
```csharp
// Good - Readable and provides clear error messages
result.Should().NotBeNull();
result.User.Id.Should().Be(expectedId);

// Less ideal
Assert.NotNull(result);
Assert.Equal(expectedId, result.User.Id);
```

### 5. Verify Mock Interactions
```csharp
// Verify method was called exactly once
_mockRepository.Verify(x => x.SaveAsync(It.IsAny<Entity>()), Times.Once);

// Verify method was never called
_mockRepository.Verify(x => x.Delete(It.IsAny<int>()), Times.Never);
```

### 6. Test Both Success and Failure Scenarios
```csharp
[Fact]
public async Task Method_WithValidInput_Succeeds() { }

[Fact]
public async Task Method_WithInvalidInput_ThrowsException() { }

[Fact]
public async Task Method_WithNullInput_ThrowsArgumentNullException() { }
```

## What to Test

### ✅ DO Test:
- Business logic in services
- MediatR command and query handlers
- Validation logic
- Error handling
- Edge cases and boundary conditions

### ❌ DON'T Test:
- Framework code (ASP.NET Core, Entity Framework)
- Simple property getters/setters
- Configuration classes
- DTOs/Models without logic

## Code Coverage Goals

- **Minimum**: 70% code coverage
- **Target**: 80%+ code coverage
- Focus on critical business logic rather than 100% coverage

## Existing Test Examples

### Authentication Tests
See `Authentication/AuthenticationServiceTests.cs` for examples of:
- Testing user registration
- Testing token refresh logic
- Testing error scenarios
- Mocking multiple dependencies

### Track Tests
See `Track/CreateTrackCommandHandlerTests.cs` for examples of:
- Testing MediatR handlers
- Mocking IMediator for nested queries
- Testing file upload scenarios
- Verifying complex entity creation

## Common Patterns

### Mocking Repository Methods
```csharp
_mockRepository
    .Setup(x => x.GetByIdAsync(id))
    .ReturnsAsync(expectedEntity);
```

### Mocking Async Methods
```csharp
_mockService
    .Setup(x => x.DoSomethingAsync())
    .ReturnsAsync(result);
```

### Testing Exceptions
```csharp
Func<Task> act = async () => await _sut.Method(invalidInput);

await act.Should().ThrowAsync<ApiException>()
    .Where(e => e.StatusCode == HttpStatusCode.BadRequest);
```

## Next Steps

After writing unit tests:
1. Run tests to ensure they pass
2. Check code coverage
3. Consider writing integration tests for end-to-end workflows
4. Set up CI/CD to run tests automatically

## Additional Resources

- [xUnit Documentation](https://xunit.net/)
- [Moq Quickstart](https://github.com/moq/moq4/wiki/Quickstart)
- [FluentAssertions Documentation](https://fluentassertions.com/introduction)
- [Unit Testing Best Practices](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)
