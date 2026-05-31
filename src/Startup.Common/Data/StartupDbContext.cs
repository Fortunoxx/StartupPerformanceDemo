using Microsoft.EntityFrameworkCore;

namespace Startup.Common.Data;

public sealed class StartupDbContext(DbContextOptions<StartupDbContext> options) : DbContext(options)
{
    public DbSet<UsersJsonEnvelope> UsersJson => Set<UsersJsonEnvelope>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UsersJsonEnvelope>(entity =>
        {
            entity.HasNoKey();
            entity.ToView((string?)null);
            entity.Property(x => x.PayloadJson).HasColumnName("PayloadJson");
        });
    }
}
