using ErpApp.Modules.Trucks.Domain;
using ErpApp.Shared.Infrastructure;
using ErpApp.Shared.Kernel;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ErpApp.Modules.Trucks.Application;

public record CreateTruckCommand(string Code, string Name, string Status, string? Description) : IRequest<Result<CreateTruckResult>>;

public record CreateTruckResult(Guid Id, string Code, string Name, string Status, string? Description);

public class CreateTruckHandler : IRequestHandler<CreateTruckCommand, Result<CreateTruckResult>>
{
    private readonly AppDbContext _db;

    public CreateTruckHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<CreateTruckResult>> Handle(CreateTruckCommand request, CancellationToken cancellationToken)
    {
        var existingTruck = await _db.Trucks
            .AnyAsync(t => t.Code == request.Code, cancellationToken);

        if (existingTruck)
            return Result.Failure<CreateTruckResult>($"A truck with code '{request.Code}' already exists.");

        var createResult = Truck.Create(request.Code, request.Name, request.Status, request.Description);
        if (createResult.IsFailure)
            return Result.Failure<CreateTruckResult>(createResult.Error!);

        var truck = createResult.Value!;
        _db.Trucks.Add(truck);
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(new CreateTruckResult(truck.Id, truck.Code, truck.Name, truck.Status.ToString(), truck.Description));
    }
}
