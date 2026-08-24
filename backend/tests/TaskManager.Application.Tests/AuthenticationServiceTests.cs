using Microsoft.AspNetCore.Identity;
using TaskManager.Domain;
using Xunit;

namespace TaskManager.Application.Tests;

/// <summary>Tests registration and login application use cases.</summary>
public sealed class AuthenticationServiceTests
{
    /// <summary>Verifies that registration hashes the password and persists the user.</summary>
    [Fact]
    public async Task Register_ValidRequest_PersistsHashedPassword()
    {
        var repository = new FakeUserRepository();
        var service = CreateService(repository);

        var result = await service.RegisterAsync(
            new RegisterRequest("Test User", "USER@example.com", "Password1!"),
            TestContext.Current.CancellationToken);

        var user = Assert.Single(repository.Users);
        Assert.Equal(ResultType.Success, result.Type);
        Assert.Equal("user@example.com", user.Email);
        Assert.NotEqual("Password1!", user.PasswordHash);
        Assert.Equal(1, repository.SaveCount);
    }

    /// <summary>Verifies that duplicate normalized email addresses are rejected.</summary>
    [Fact]
    public async Task Register_DuplicateEmail_ReturnsDuplicate()
    {
        var repository = new FakeUserRepository();
        repository.Users.Add(CreateUser("user@example.com", "Password1!"));
        var service = CreateService(repository);

        var result = await service.RegisterAsync(
            new RegisterRequest("Other", " USER@example.com ", "Password1!"),
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.Duplicate, result.Type);
        Assert.Single(repository.Users);
    }

    /// <summary>Verifies that valid credentials produce an access token.</summary>
    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken()
    {
        var repository = new FakeUserRepository();
        repository.Users.Add(CreateUser("user@example.com", "Password1!"));
        var service = CreateService(repository);

        var result = await service.LoginAsync(
            new LoginRequest("user@example.com", "Password1!"),
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.Success, result.Type);
        Assert.Equal("signed-token", result.Value!.Token);
    }

    /// <summary>Verifies that invalid credentials return one generic authentication failure.</summary>
    [Fact]
    public async Task Login_InvalidPassword_ReturnsAuthenticationFailure()
    {
        var repository = new FakeUserRepository();
        repository.Users.Add(CreateUser("user@example.com", "Password1!"));
        var service = CreateService(repository);

        var result = await service.LoginAsync(
            new LoginRequest("user@example.com", "WrongPassword1!"),
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.AuthenticationFailed, result.Type);
        Assert.Null(result.Value);
    }

    private static AuthenticationService CreateService(FakeUserRepository repository)
    {
        return new AuthenticationService(
            repository,
            new PasswordHasher<User>(),
            new FakeAccessTokenService());
    }

    private static User CreateUser(string email, string password)
    {
        var user = new User("Test User", email);
        var hasher = new PasswordHasher<User>();
        user.SetPasswordHash(hasher.HashPassword(user, password));
        return user;
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];
        public int SaveCount { get; private set; }

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        {
            var user = Users.SingleOrDefault(candidate => candidate.Email == normalizedEmail);
            return Task.FromResult(user);
        }

        public Task AddAsync(User user, CancellationToken cancellationToken)
        {
            Users.Add(user);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAccessTokenService : IAccessTokenService
    {
        public AccessToken Create(User user)
        {
            return new AccessToken("signed-token", DateTimeOffset.UtcNow.AddHours(1));
        }
    }
}
