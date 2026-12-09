using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using QTKD.Api.Data;

namespace QTKD.Tests.IntegrationTests;

public class QtkdWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public string TestConnectionString { get; }

    public QtkdWebApplicationFactory()
    {
        TestConnectionString = ResolveTestConnectionString();
        EnsureSafeTestDatabaseName(TestConnectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionString
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<QtkdDbContext>>();
            services.RemoveAll<QtkdDbContext>();

            services.AddDbContext<QtkdDbContext>(options =>
                options.UseNpgsql(TestConnectionString));
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();

        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.MigrateAsync();
    }

    public new Task DisposeAsync()
    {
        return base.DisposeAsync().AsTask();
    }

    public async Task<T> ExecuteDbContextAsync<T>(Func<QtkdDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        return await action(dbContext);
    }

    private static string ResolveTestConnectionString()
    {
        var envConnection = Environment.GetEnvironmentVariable("QTKD_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(envConnection))
        {
            return envConnection;
        }

        var testConfig = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Testing.json", optional: true)
            .AddUserSecrets<QtkdWebApplicationFactory>(optional: true)
            .Build();

        var explicitTestConnection = testConfig.GetConnectionString("TestConnection");
        if (!string.IsNullOrWhiteSpace(explicitTestConnection))
        {
            return explicitTestConnection;
        }

        var defaultConnection = testConfig.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(defaultConnection))
        {
            defaultConnection = "Host=localhost;Port=5432;Database=qtkddb;Username=postgres";
        }

        var targetDbName = testConfig["TestDatabase:DatabaseName"];
        if (string.IsNullOrWhiteSpace(targetDbName))
        {
            targetDbName = "qtkddb_test";
        }

        var builder = new NpgsqlConnectionStringBuilder(defaultConnection)
        {
            Database = targetDbName
        };

        return builder.ConnectionString;
    }

    private static void EnsureSafeTestDatabaseName(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var dbName = builder.Database?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(dbName) ||
            string.Equals(dbName, "qtkddb", StringComparison.OrdinalIgnoreCase) ||
            !dbName.Contains("test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Từ chối chạy Integration Test trên database '{dbName}'. " +
                "Database kiểm thử phải là database riêng có chứa 'test' trong tên (ví dụ: qtkddb_test) " +
                "để tránh ảnh hưởng đến dữ liệu phát triển/demo.");
        }
    }
}
