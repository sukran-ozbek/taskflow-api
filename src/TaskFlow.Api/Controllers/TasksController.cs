using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Common;
using TaskFlow.Application.Tasks;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/projects/{projectId:guid}/tasks")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public sealed class TasksController(ITaskService taskService) : ControllerBase
{
    /// <summary>Lists tasks in a project, newest first. Filter with ?status=Todo|InProgress|Done.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<TaskResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TaskResponse>>> List(Guid projectId, [FromQuery] TaskListQuery query, CancellationToken ct) =>
        Ok(await taskService.ListAsync(projectId, query, ct));

    [HttpGet("{taskId:guid}")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskResponse>> Get(Guid projectId, Guid taskId, CancellationToken ct) =>
        Ok(await taskService.GetAsync(projectId, taskId, ct));

    [HttpPost]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponse>> Create(Guid projectId, CreateTaskRequest request, CancellationToken ct)
    {
        var task = await taskService.CreateAsync(projectId, request, ct);
        return CreatedAtAction(nameof(Get), new { projectId, taskId = task.Id }, task);
    }

    [HttpPut("{taskId:guid}")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponse>> Update(Guid projectId, Guid taskId, UpdateTaskRequest request, CancellationToken ct) =>
        Ok(await taskService.UpdateAsync(projectId, taskId, request, ct));

    [HttpDelete("{taskId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid projectId, Guid taskId, CancellationToken ct)
    {
        await taskService.DeleteAsync(projectId, taskId, ct);
        return NoContent();
    }
}
