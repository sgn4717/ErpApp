using ErpApp.Modules.Trucks.Domain;
using FluentAssertions;

namespace ErpApp.Tests.Unit;

public class TruckStatusTransitionTests
{
    [Theory]
    [InlineData(TruckStatus.Loading, TruckStatus.OutOfService)]
    [InlineData(TruckStatus.ToJob, TruckStatus.OutOfService)]
    [InlineData(TruckStatus.AtJob, TruckStatus.OutOfService)]
    [InlineData(TruckStatus.Returning, TruckStatus.OutOfService)]
    public void OutOfService_CanBeSetFromAnyStatus(TruckStatus currentStatus, TruckStatus targetStatus)
    {
        var truck = CreateTruck(currentStatus);

        var result = truck.ChangeStatus(targetStatus);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(TruckStatus.OutOfService, TruckStatus.Loading)]
    [InlineData(TruckStatus.OutOfService, TruckStatus.ToJob)]
    [InlineData(TruckStatus.OutOfService, TruckStatus.AtJob)]
    [InlineData(TruckStatus.OutOfService, TruckStatus.Returning)]
    public void AnyStatus_CanBeSetFromOutOfService(TruckStatus currentStatus, TruckStatus targetStatus)
    {
        var truck = CreateTruck(currentStatus);

        var result = truck.ChangeStatus(targetStatus);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(TruckStatus.Loading, TruckStatus.ToJob)]
    [InlineData(TruckStatus.ToJob, TruckStatus.AtJob)]
    [InlineData(TruckStatus.AtJob, TruckStatus.Returning)]
    [InlineData(TruckStatus.Returning, TruckStatus.Loading)]
    public void ValidSequentialTransitions_ShouldSucceed(TruckStatus currentStatus, TruckStatus targetStatus)
    {
        var truck = CreateTruck(currentStatus);

        var result = truck.ChangeStatus(targetStatus);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(TruckStatus.Loading, TruckStatus.AtJob)]
    [InlineData(TruckStatus.Loading, TruckStatus.Returning)]
    [InlineData(TruckStatus.ToJob, TruckStatus.Loading)]
    [InlineData(TruckStatus.ToJob, TruckStatus.Returning)]
    [InlineData(TruckStatus.AtJob, TruckStatus.Loading)]
    [InlineData(TruckStatus.AtJob, TruckStatus.ToJob)]
    [InlineData(TruckStatus.Returning, TruckStatus.ToJob)]
    [InlineData(TruckStatus.Returning, TruckStatus.AtJob)]
    public void InvalidTransitions_ShouldFail(TruckStatus currentStatus, TruckStatus targetStatus)
    {
        var truck = CreateTruck(currentStatus);

        var result = truck.ChangeStatus(targetStatus);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Cannot transition");
    }

    [Fact]
    public void SameStatus_ShouldSucceed()
    {
        var truck = CreateTruck(TruckStatus.Loading);

        var result = truck.ChangeStatus(TruckStatus.Loading);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void FullCycle_ShouldSucceed()
    {
        var truck = CreateTruck(TruckStatus.Loading);

        truck.ChangeStatus(TruckStatus.ToJob).IsSuccess.Should().BeTrue();
        truck.ChangeStatus(TruckStatus.AtJob).IsSuccess.Should().BeTrue();
        truck.ChangeStatus(TruckStatus.Returning).IsSuccess.Should().BeTrue();
        truck.ChangeStatus(TruckStatus.Loading).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateNameAndDescription()
    {
        var truck = CreateTruck(TruckStatus.Loading);

        var result = truck.UpdateDetails("New Name", "New Description");

        result.IsSuccess.Should().BeTrue();
        truck.Name.Should().Be("New Name");
        truck.Description.Should().Be("New Description");
    }

    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        var result = Truck.Create("ABC123", "My Truck", "Loading", "A description");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Code.Should().Be("ABC123");
        result.Value.Name.Should().Be("My Truck");
        result.Value.Status.Should().Be(TruckStatus.Loading);
    }

    [Fact]
    public void Create_WithEmptyCode_ShouldFail()
    {
        var result = Truck.Create("", "My Truck", "Loading", null);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Code is required");
    }

    [Fact]
    public void Create_WithNonAlphanumericCode_ShouldFail()
    {
        var result = Truck.Create("INVALID-CODE!", "My Truck", "Loading", null);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("alphanumeric");
    }

    [Fact]
    public void Create_WithInvalidStatus_ShouldFail()
    {
        var result = Truck.Create("ABC123", "My Truck", "InvalidStatus", null);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Status must be one of");
    }

    [Fact]
    public void Create_WithEmptyName_ShouldFail()
    {
        var result = Truck.Create("ABC123", "", "Loading", null);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Name is required");
    }

    [Fact]
    public void UpdateDetails_WithEmptyName_ShouldFail()
    {
        var truck = CreateTruck(TruckStatus.Loading);

        var result = truck.UpdateDetails("", null);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Name is required");
    }

    private static Truck CreateTruck(TruckStatus status)
        => Truck.Create("TEST01", "Test Truck", status.ToString(), "Test description").Value!;
}
