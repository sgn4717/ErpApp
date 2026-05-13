using ErpApp.Modules.Trucks.Application;

namespace ErpApp.Shared.Contracts.Trucks;

public interface ITruckReadService
{
    Task<TruckDto?> GetByIdAsync(Guid truckId, CancellationToken cancellationToken = default);
}
