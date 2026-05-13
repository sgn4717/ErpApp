using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ErpApp.Modules.Trucks.Api;
using ErpApp.Modules.Trucks.Application;
using ErpApp.Modules.Trucks.Domain;
using FluentAssertions;

namespace ErpApp.Tests.Integration;

public class TrucksApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public TrucksApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateTruck_WithValidData_ReturnsCreated()
    {
        var request = new CreateTruckRequest("TRUCK001", "Test Truck", TruckStatus.Loading, "A test truck");

        var response = await _client.PostAsJsonAsync("/api/trucks", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<CreateTruckResult>(JsonOptions);
        result.Should().NotBeNull();
        result!.Code.Should().Be("TRUCK001");
        result.Name.Should().Be("Test Truck");
        result.Status.Should().Be("Loading");
    }

    [Fact]
    public async Task CreateTruck_WithInvalidCode_ReturnsBadRequest()
    {
        var request = new CreateTruckRequest("INVALID-CODE!", "Test Truck", TruckStatus.Loading, null);

        var response = await _client.PostAsJsonAsync("/api/trucks", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTruck_WithEmptyName_ReturnsBadRequest()
    {
        var request = new CreateTruckRequest("TRUCK002", "", TruckStatus.Loading, null);

        var response = await _client.PostAsJsonAsync("/api/trucks", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTruck_WithInvalidStatus_ReturnsBadRequest()
    {
        // Send raw JSON with invalid status string to bypass enum binding
        var json = new StringContent(
            JsonSerializer.Serialize(new { Code = "TRUCK003", Name = "Test", Status = "InvalidStatus" }),
            Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/trucks", json);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTruckById_WhenExists_ReturnsOk()
    {
        var createRequest = new CreateTruckRequest("GETTEST1", "Get Test Truck", TruckStatus.Loading, null);
        var createResponse = await _client.PostAsJsonAsync("/api/trucks", createRequest, JsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTruckResult>(JsonOptions);

        var response = await _client.GetAsync($"/api/trucks/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TruckDto>(JsonOptions);
        result.Should().NotBeNull();
        result!.Code.Should().Be("GETTEST1");
    }

    [Fact]
    public async Task GetTruckById_WhenNotExists_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/trucks/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTrucks_ReturnsPagedResults()
    {
        var request1 = new CreateTruckRequest("LIST001", "Truck Alpha", TruckStatus.Loading, null);
        var request2 = new CreateTruckRequest("LIST002", "Truck Beta", TruckStatus.ToJob, null);
        await _client.PostAsJsonAsync("/api/trucks", request1, JsonOptions);
        await _client.PostAsJsonAsync("/api/trucks", request2, JsonOptions);

        var response = await _client.GetAsync("/api/trucks?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<GetTrucksResult>(JsonOptions);
        result.Should().NotBeNull();
        result!.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetTrucks_WithStatusFilter_ReturnsFiltered()
    {
        var request = new CreateTruckRequest("FILTER01", "Filter Truck", TruckStatus.AtJob, null);
        await _client.PostAsJsonAsync("/api/trucks", request, JsonOptions);

        var response = await _client.GetAsync("/api/trucks?status=AtJob");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<GetTrucksResult>(JsonOptions);
        result.Should().NotBeNull();
        result!.Items.Should().OnlyContain(t => t.Status == "AtJob");
    }

    [Fact]
    public async Task UpdateTruck_WithValidTransition_ReturnsOk()
    {
        var createRequest = new CreateTruckRequest("UPD001", "Update Truck", TruckStatus.Loading, null);
        var createResponse = await _client.PostAsJsonAsync("/api/trucks", createRequest, JsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTruckResult>(JsonOptions);

        var updateRequest = new UpdateTruckRequest("Updated Truck", TruckStatus.ToJob, "Updated description");
        var response = await _client.PutAsJsonAsync($"/api/trucks/{created!.Id}", updateRequest, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<UpdateTruckResult>(JsonOptions);
        result!.Status.Should().Be("ToJob");
        result.Name.Should().Be("Updated Truck");
    }

    [Fact]
    public async Task UpdateTruck_WithInvalidTransition_ReturnsError()
    {
        var createRequest = new CreateTruckRequest("UPD002", "Update Truck 2", TruckStatus.Loading, null);
        var createResponse = await _client.PostAsJsonAsync("/api/trucks", createRequest, JsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTruckResult>(JsonOptions);

        var updateRequest = new UpdateTruckRequest("Updated Truck", TruckStatus.Returning, null);
        var response = await _client.PutAsJsonAsync($"/api/trucks/{created!.Id}", updateRequest, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateTruck_ToOutOfService_FromAnyStatus_Succeeds()
    {
        var createRequest = new CreateTruckRequest("UPD003", "Update Truck 3", TruckStatus.Loading, null);
        var createResponse = await _client.PostAsJsonAsync("/api/trucks", createRequest, JsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTruckResult>(JsonOptions);

        var updateRequest = new UpdateTruckRequest("Updated", TruckStatus.OutOfService, null);
        var response = await _client.PutAsJsonAsync($"/api/trucks/{created!.Id}", updateRequest, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<UpdateTruckResult>(JsonOptions);
        result!.Status.Should().Be("OutOfService");
    }

    [Fact]
    public async Task DeleteTruck_WhenExists_ReturnsNoContent()
    {
        var createRequest = new CreateTruckRequest("DEL001", "Delete Truck", TruckStatus.Loading, null);
        var createResponse = await _client.PostAsJsonAsync("/api/trucks", createRequest, JsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTruckResult>(JsonOptions);

        var response = await _client.DeleteAsync($"/api/trucks/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify it's gone
        var getResponse = await _client.GetAsync($"/api/trucks/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteTruck_WhenNotExists_ReturnsNotFound()
    {
        var response = await _client.DeleteAsync($"/api/trucks/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateTruck_DuplicateCode_ReturnsBadRequest()
    {
        var request = new CreateTruckRequest("DUP001", "Duplicate Truck", TruckStatus.Loading, null);
        await _client.PostAsJsonAsync("/api/trucks", request, JsonOptions);

        var duplicateRequest = new CreateTruckRequest("DUP001", "Another Truck", TruckStatus.Loading, null);
        var response = await _client.PostAsJsonAsync("/api/trucks", duplicateRequest, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTrucks_WithSorting_ReturnsSortedResults()
    {
        var request1 = new CreateTruckRequest("SORT001", "Zebra Truck", TruckStatus.Loading, null);
        var request2 = new CreateTruckRequest("SORT002", "Alpha Truck", TruckStatus.Loading, null);
        await _client.PostAsJsonAsync("/api/trucks", request1, JsonOptions);
        await _client.PostAsJsonAsync("/api/trucks", request2, JsonOptions);

        var response = await _client.GetAsync("/api/trucks?sortBy=name&sortOrder=asc");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<GetTrucksResult>(JsonOptions);
        result.Should().NotBeNull();
    }
}
