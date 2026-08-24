using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application;

namespace TaskManager.Api.Controllers;

/// <summary>Exposes user registration and login operations.</summary>
/// <param name="authenticationService">The authentication application service.</param>
[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public sealed class AuthController(AuthenticationService authenticationService) : ControllerBase
{
    /// <summary>Registers a user with a securely hashed password.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authenticationService.RegisterAsync(request, cancellationToken);

        if (result.Type == ResultType.Success)
        {
            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        if (result.Type == ResultType.ValidationError)
        {
            return ValidationError(result.Errors!);
        }

        if (result.Type == ResultType.Duplicate)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Email already registered",
                Status = StatusCodes.Status409Conflict
            });
        }

        throw new InvalidOperationException("Unexpected registration result.");
    }

    /// <summary>Authenticates a user and returns a JWT access token.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AccessToken>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(request, cancellationToken);

        if (result.Type == ResultType.Success)
        {
            return Ok(result.Value);
        }

        if (result.Type == ResultType.ValidationError)
        {
            return ValidationError(result.Errors!);
        }

        if (result.Type == ResultType.AuthenticationFailed)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid email or password",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        throw new InvalidOperationException("Unexpected login result.");
    }

    private ActionResult ValidationError(IReadOnlyDictionary<string, string[]> errors)
    {
        var details = new ValidationProblemDetails();
        foreach (var error in errors)
        {
            details.Errors[error.Key] = error.Value;
        }

        return BadRequest(details);
    }
}
