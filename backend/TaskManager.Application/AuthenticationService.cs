using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using TaskManager.Domain;

namespace TaskManager.Application;

/// <summary>Coordinates user registration and authentication use cases.</summary>
public sealed class AuthenticationService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher,
    IAccessTokenService accessTokenService)
{
    /// <summary>Registers a new user with a securely hashed password.</summary>
    public async Task<Result<UserResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var errors = ValidateRegistration(request);
        if (errors.Count > 0)
        {
            return Result<UserResponse>.Invalid(errors);
        }

        var email = User.NormalizeEmail(request.Email!);
        var existingUser = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (existingUser is not null)
        {
            return Result<UserResponse>.Duplicate();
        }

        var user = new User(request.Name!, email);
        var passwordHash = passwordHasher.HashPassword(user, request.Password!);
        user.SetPasswordHash(passwordHash);

        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        var response = new UserResponse(user.Id, user.Name, user.Email);
        return Result<UserResponse>.Success(response);
    }

    /// <summary>Authenticates a user and returns a signed JWT access token.</summary>
    public async Task<Result<AccessToken>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var errors = ValidateLogin(request);
        if (errors.Count > 0)
        {
            return Result<AccessToken>.Invalid(errors);
        }

        var email = User.NormalizeEmail(request.Email!);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            return Result<AccessToken>.AuthenticationFailed();
        }

        var verification = passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password!);

        if (verification == PasswordVerificationResult.Failed)
        {
            return Result<AccessToken>.AuthenticationFailed();
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var updatedHash = passwordHasher.HashPassword(user, request.Password!);
            user.SetPasswordHash(updatedHash);
            await userRepository.SaveChangesAsync(cancellationToken);
        }

        var accessToken = accessTokenService.Create(user);
        return Result<AccessToken>.Success(accessToken);
    }

    private static Dictionary<string, string[]> ValidateRegistration(RegisterRequest request)
    {
        var errors = ValidateCredentials(request.Email, request.Password);

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors[nameof(RegisterRequest.Name)] = ["Name is required."];
        }
        else if (request.Name.Trim().Length > 100)
        {
            errors[nameof(RegisterRequest.Name)] = ["Name must not exceed 100 characters."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateLogin(LoginRequest request)
    {
        return ValidateCredentials(request.Email, request.Password);
    }

    private static Dictionary<string, string[]> ValidateCredentials(string? email, string? password)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(email))
        {
            errors[nameof(RegisterRequest.Email)] = ["Email is required."];
        }
        else if (email.Trim().Length > 320 || !MailAddress.TryCreate(email, out _))
        {
            errors[nameof(RegisterRequest.Email)] = ["Email is invalid."];
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            errors[nameof(RegisterRequest.Password)] = ["Password is required."];
        }
        else if (password.Length < 8)
        {
            errors[nameof(RegisterRequest.Password)] = ["Password must be at least 8 characters."];
        }

        return errors;
    }
}
