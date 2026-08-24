using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application;

namespace TaskManager.Api.Controllers;

/// <summary>Exposes authenticated, user-scoped task operations.</summary>
/// <param name="service">The task application service.</param>
/// <param name="currentUser">The authenticated user accessor.</param>
[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(TaskService service, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Gets all tasks owned by the authenticated user.</summary>
    /// <param name="cancellationToken">A token used to cancel the request.</param>
    /// <returns>The user's tasks.</returns>
    /// <response code="200">Returns the user's tasks.</response>
    /// <response code="401">The request is not authenticated.</response>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskResponse>>> List(CancellationToken cancellationToken)
    {
        var tasks = await service.ListAsync(currentUser.UserId, cancellationToken);
        return Ok(tasks);
    }

    /// <summary>Gets one task owned by the authenticated user.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the request.</param>
    /// <returns>The requested task.</returns>
    /// <response code="200">Returns the requested task.</response>
    /// <response code="404">The task does not exist or belongs to another user.</response>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(id, currentUser.UserId, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Creates a task for the authenticated user.</summary>
    /// <param name="request">The new task values.</param>
    /// <param name="cancellationToken">A token used to cancel the request.</param>
    /// <returns>The created task.</returns>
    /// <response code="201">The task was created.</response>
    /// <response code="400">The request failed validation.</response>
    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, currentUser.UserId, cancellationToken);
        if (result.Type == ResultType.Success)
        {
            return CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value);
        }

        if (result.Type == ResultType.ValidationError)
        {
            return Invalid(result.Errors!);
        }

        throw new InvalidOperationException("Unexpected result.");
    }

    /// <summary>Updates a task owned by the authenticated user.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="request">The replacement task values.</param>
    /// <param name="cancellationToken">A token used to cancel the request.</param>
    /// <returns>The updated task.</returns>
    /// <response code="200">The task was updated.</response>
    /// <response code="400">The request failed validation.</response>
    /// <response code="404">The task does not exist or belongs to another user.</response>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Update(
        Guid id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, currentUser.UserId, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Deletes a task owned by the authenticated user.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the request.</param>
    /// <returns>No content when deletion succeeds.</returns>
    /// <response code="204">The task was deleted.</response>
    /// <response code="404">The task does not exist or belongs to another user.</response>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(id, currentUser.UserId, cancellationToken);
        if (result.Type == ResultType.Success)
        {
            return NoContent();
        }

        return NotFound();
    }

    private ActionResult<TaskResponse> ToActionResult(Result<TaskResponse> result)
    {
        if (result.Type == ResultType.Success)
        {
            return Ok(result.Value);
        }

        if (result.Type == ResultType.ValidationError)
        {
            return Invalid(result.Errors!);
        }

        if (result.Type == ResultType.NotFound)
        {
            return NotFound();
        }

        throw new InvalidOperationException("Unexpected result.");
    }

    private ActionResult<TaskResponse> Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        var details = new ValidationProblemDetails();
        foreach (var error in errors)
        {
            details.Errors[error.Key] = error.Value;
        }

        return BadRequest(details);
    }
}
