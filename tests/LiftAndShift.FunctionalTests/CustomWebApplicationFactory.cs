using LiftAndShift.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace LiftAndShift.FunctionalTests;

public class CustomWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram> where TProgram : class
{
  // One throwaway Postgres container per test run. An environment variable reliably overrides
  // appsettings.*.json regardless of configuration source ordering, so it points every connection
  // (seeding in CreateHost and the app's own request-time ones) at that container. Set
  // FUNCTIONALTESTS_POSTGRES to a connection string to use an existing server instead.
  static readonly PostgreSqlContainer? _container;

  static CustomWebApplicationFactory()
  {
    string? connectionString = Environment.GetEnvironmentVariable("FUNCTIONALTESTS_POSTGRES");
    if (string.IsNullOrEmpty(connectionString))
    {
      _container = new PostgreSqlBuilder("postgres:17").Build();
      _container.StartAsync().GetAwaiter().GetResult();
      connectionString = _container.GetConnectionString();
    }
    Environment.SetEnvironmentVariable("ConnectionStrings__liftandshift", connectionString);
  }

  /// <summary>
  /// Overriding CreateHost to avoid creating a separate ServiceProvider per this thread:
  /// https://github.com/dotnet-architecture/eShopOnWeb/issues/465
  /// </summary>
  /// <param name="builder"></param>
  /// <returns></returns>
  protected override IHost CreateHost(IHostBuilder builder)
  {
    builder.UseEnvironment("Testing"); // will not send real emails
    var host = builder.Build();
    host.Start();

    // Get service provider.
    var serviceProvider = host.Services;

    // Create a scope to obtain a reference to the database
    // context (AppDbContext).
    using (var scope = serviceProvider.CreateScope())
    {
      var scopedServices = scope.ServiceProvider;
      var db = scopedServices.GetRequiredService<AppDbContext>();

      var logger = scopedServices
          .GetRequiredService<ILogger<CustomWebApplicationFactory<TProgram>>>();

      try
      {
        db.Database.EnsureCreated();

        // Seed the database with test data only if it has not been seeded yet.
        SeedData.InitializeAsync(db).Wait();
      }
      catch (Exception ex)
      {
        logger.LogError(ex, "An error occurred seeding the " +
                            "database with test messages. Error: {exceptionMessage}", ex.Message);
      }
    }

    return host;
  }
}
