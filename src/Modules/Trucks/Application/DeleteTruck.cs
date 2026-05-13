using ErpApp.Shared.Infrastructure;
using ErpApp.Shared.Kernel;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ErpApp.Modules.Trucks.Application;

public record DeleteTruckCommand(Guid Id) : IRequest<Result>;

public class DeleteTruckHandler : IRequestHandler<DeleteTruckCommand, Result>
{
    private readonly AppDbContext _db;

    public DeleteTruckHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result> Handle(DeleteTruckCommand request, CancellationToken cancellationToken)
    {
        if (request.Id == Guid.Empty)
            return Result.Failure("Truck ID is required.");

        var truck = await _db.Trucks
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (truck is null)
            return Result.Failure($"Truck with ID '{request.Id}' not found.");

        _db.Trucks.Remove(truck);
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
