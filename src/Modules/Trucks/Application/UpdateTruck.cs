using ErpApp.Modules.Trucks.Domain;
using ErpApp.Shared.Infrastructure;
using ErpApp.Shared.Kernel;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ErpApp.Modules.Trucks.Application;

public record UpdateTruckCommand(Guid Id, string Name, string Status, string? Description) : IRequest<Result<UpdateTruckResult>>;

public record UpdateTruckResult(Guid Id, string Code, string Name, string Status, string? Description);

public class UpdateTruckHandler : IRequestHandler<UpdateTruckCommand, Result<UpdateTruckResult>>
{
    private readonly AppDbContext _db;

    public UpdateTruckHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<UpdateTruckResult>> Handle(UpdateTruckCommand request, CancellationToken cancellationToken)
    {
        if (request.Id == Guid.Empty)
            return Result.Failure<UpdateTruckResult>("Truck ID is required.");

        var truck = await _db.Trucks
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (truck is null)
            return Result.Failure<UpdateTruckResult>($"Truck with ID '{request.Id}' not found.");

        if (!Enum.TryParse<TruckStatus>(request.Status, ignoreCase: true, out var newStatus))
            return Result.Failure<UpdateTruckResult>("Status must be one of: OutOfService, Loading, ToJob, AtJob, Returning.");

        var statusResult = truck.ChangeStatus(newStatus);
        if (statusResult.IsFailure)
            return Result.Failure<UpdateTruckResult>(statusResult.Error!);

        var updateResult = truck.UpdateDetails(request.Name, request.Description);
        if (updateResult.IsFailure)
            return Result.Failure<UpdateTruckResult>(updateResult.Error!);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(new UpdateTruckResult(truck.Id, truck.Code, truck.Name, truck.Status.ToString(), truck.Description));
    }
}
