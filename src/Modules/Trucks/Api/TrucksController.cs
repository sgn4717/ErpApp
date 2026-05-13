using ErpApp.Modules.Trucks.Application;
using ErpApp.Modules.Trucks.Domain;
using ErpApp.Shared.Kernel;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ErpApp.Modules.Trucks.Api;

[ApiController]
[Route("api/trucks")]
public class TrucksController : ControllerBase
{
    private readonly IMediator _mediator;

    public TrucksController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateTruckResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTruckRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateTruckCommand(request.Code, request.Name, request.Status.ToString(), request.Description);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return BadRequest(new ProblemDetails { Title = "Validation Failed", Detail = result.Error, Status = 400 });

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TruckDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetTruckByIdQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(GetTrucksResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] TruckStatus? status,
        [FromQuery] string? name,
        [FromQuery] string? code,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortOrder,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        var query = new GetTrucksQuery(status?.ToString(), name, code, sortBy, sortOrder, page, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UpdateTruckResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTruckRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateTruckCommand(id, request.Name, request.Status.ToString(), request.Description);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Contains("not found"))
                return NotFound(new ProblemDetails { Title = "Not Found", Detail = result.Error, Status = 404 });

            return BadRequest(new ProblemDetails { Title = "Validation Failed", Detail = result.Error, Status = 400 });
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new DeleteTruckCommand(id), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Contains("not found"))
                return NotFound(new ProblemDetails { Title = "Not Found", Detail = result.Error, Status = 404 });

            return BadRequest(new ProblemDetails { Title = "Validation Failed", Detail = result.Error, Status = 400 });
        }

        return NoContent();
    }
}

public record CreateTruckRequest(string Code, string Name, TruckStatus Status, string? Description);
public record UpdateTruckRequest(string Name, TruckStatus Status, string? Description);
