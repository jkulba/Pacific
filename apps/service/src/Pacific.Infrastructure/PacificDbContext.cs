using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pacific.Core.Accounts;

namespace Pacific.Infrastructure;

/// <summary>
/// Maps to the tables created by the scripts in databases/identity/. The scripts own the schema
/// (ADR-0002), so don't add EF Core migrations.
/// </summary>
public class PacificDbContext(DbContextOptions<PacificDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<User> Users => Set<User>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().ToTable("Customers").HasKey(customer => customer.CustomerId);
        modelBuilder.Entity<User>().ToTable("Users").HasKey(user => user.UserId);
        // A view of PasswordHash and PepperKeyId, which are the columns.
        modelBuilder.Entity<User>().Ignore(user => user.Password);
    }

    // datetime2 carries no time zone, so convert local times before they are written and mark
    // values as UTC when they are read. A value of unspecified kind is taken to be UTC already.
    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
