using System.Linq.Expressions;
using ErpApp.Modules.Trucks.Domain;
using ErpApp.Shared.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ErpApp.Modules.Trucks.Application;

// Query
public record GetTrucksQuery(
    string? Status,
    string? Name,
    string? Code,
    string? SortBy,
    string? SortOrder,
    int? Page,
    int? PageSize) : IRequest<GetTrucksResult>;

public record GetTrucksResult(IReadOnlyList<TruckDto> Items, int TotalCount, int Page, int PageSize);

// Handler
public class GetTrucksHandler : IRequestHandler<GetTrucksQuery, GetTrucksResult>
{
    private readonly AppDbContext _db;

    public GetTrucksHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<GetTrucksResult> Handle(GetTrucksQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Trucks.AsNoTracking().AsQueryable();

        // Filtering
        if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<TruckStatus>(request.Status, ignoreCase: true, out var statusFilter))
        {
            query = query.Where(t => t.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            query = query.Where(t => t.Name.Contains(request.Name));
        }

        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            query = query.Where(t => t.Code.Contains(request.Code));
        }

        // Total count before pagination
        var totalCount = await query.CountAsync(cancellationToken);

        // Sorting
        var sortBy = request.SortBy?.ToLowerInvariant() ?? "name";
        var isDescending = request.SortOrder?.ToLowerInvariant() == "desc";

        Expression<Func<Truck, object>> sortExpression = sortBy switch
        {
            "code" => t => t.Code,
            "status" => t => t.Status,
            _ => t => t.Name
        };

        query = isDescending
            ? query.OrderByDescending(sortExpression)
            : query.OrderBy(sortExpression);

        // Pagination
        var page = Math.Max(request.Page ?? 1, 1);
        var pageSize = Math.Clamp(request.PageSize ?? 20, 1, 100);

        var trucks = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TruckDto(t.Id, t.Code, t.Name, t.Status.ToString(), t.Description))
            .ToListAsync(cancellationToken);

        return new GetTrucksResult(trucks, totalCount, page, pageSize);
    }
}
