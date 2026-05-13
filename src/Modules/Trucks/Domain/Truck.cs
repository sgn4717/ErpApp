using ErpApp.Shared.Kernel;

namespace ErpApp.Modules.Trucks.Domain;

public class Truck : Entity
{
    private Truck() { } // EF Core

    private Truck(string code, string name, TruckStatus status, string? description)
    {
        Code = code;
        Name = name;
        Status = status;
        Description = description;
    }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public TruckStatus Status { get; private set; }
    public string? Description { get; private set; }

    public static Result<Truck> Create(string code, string name, string status, string? description)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<Truck>("Code is required.");

        if (code.Length > 50)
            return Result.Failure<Truck>("Code must not exceed 50 characters.");

        if (!code.All(char.IsLetterOrDigit))
            return Result.Failure<Truck>("Code must be alphanumeric.");

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Truck>("Name is required.");

        if (name.Length > 200)
            return Result.Failure<Truck>("Name must not exceed 200 characters.");

        if (!Enum.TryParse<TruckStatus>(status, ignoreCase: true, out var parsedStatus))
            return Result.Failure<Truck>("Status must be one of: OutOfService, Loading, ToJob, AtJob, Returning.");

        if (description is { Length: > 1000 })
            return Result.Failure<Truck>("Description must not exceed 1000 characters.");

        return Result.Success(new Truck(code, name, parsedStatus, description));
    }

    public Result ChangeStatus(TruckStatus newStatus)
    {
        if (!CanTransition(Status, newStatus))
            return Result.Failure($"Cannot transition from '{Status}' to '{newStatus}'.");

        Status = newStatus;
        return Result.Success();
    }

    private static bool CanTransition(TruckStatus current, TruckStatus target) => (current, target) switch
    {
        _ when current == target => true,
        (_, TruckStatus.OutOfService) => true,
        (TruckStatus.OutOfService, _) => true,
        (TruckStatus.Loading, TruckStatus.ToJob) => true,
        (TruckStatus.ToJob, TruckStatus.AtJob) => true,
        (TruckStatus.AtJob, TruckStatus.Returning) => true,
        (TruckStatus.Returning, TruckStatus.Loading) => true,
        _ => false
    };

    public Result UpdateDetails(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure("Name is required.");

        if (name.Length > 200)
            return Result.Failure("Name must not exceed 200 characters.");

        if (description is { Length: > 1000 })
            return Result.Failure("Description must not exceed 1000 characters.");

        Name = name;
        Description = description;
        return Result.Success();
    }
}
