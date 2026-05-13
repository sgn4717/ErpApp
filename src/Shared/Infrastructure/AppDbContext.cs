using ErpApp.Modules.Trucks.Domain;
using ErpApp.Modules.Trucks.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ErpApp.Shared.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Truck> Trucks => Set<Truck>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new TrucksConfiguration());
    }
}
