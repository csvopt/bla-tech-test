using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskManager.Api.Controllers;

/// <summary>Demonstrates anonymous and authenticated endpoint access.</summary>
[ApiController]
[Route("api/access")]
public sealed class AccessController : ControllerBase
{
    /// <summary>Returns a response without requiring authentication.</summary>
    [AllowAnonymous]
    [HttpGet("public")]
    public ActionResult<object> Public()
    {
        return Ok(new { message = "This endpoint is public." });
    }

    /// <summary>Returns a response only for an authenticated user.</summary>
    [Authorize]
    [HttpGet("private")]
    public ActionResult<object> Private()
    {
        return Ok(new { message = "This endpoint is private." });
    }
}
