using ErpApp.Shared.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ErpApp.Modules.Trucks.Application;

public record GetTruckByIdQuery(Guid Id) : IRequest<TruckDto?>;

public record TruckDto(Guid Id, string Code, string Name, string Status, string? Description);

public class GetTruckByIdHandler : IRequestHandler<GetTruckByIdQuery, TruckDto?>
{
    private readonly AppDbContext _db;

    public GetTruckByIdHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<TruckDto?> Handle(GetTruckByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.Id == Guid.Empty)
            return null;

        var truck = await _db.Trucks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (truck is null)
            return null;

        return new TruckDto(truck.Id, truck.Code, truck.Name, truck.Status.ToString(), truck.Description);
    }
}
