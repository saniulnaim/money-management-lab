using Microsoft.EntityFrameworkCore;
using StripeLab.Domain.Issuing;

namespace StripeLab.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<IssuingTopUp> IssuingTopUps => Set<IssuingTopUp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
