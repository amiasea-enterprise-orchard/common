// BaseTestFixture.cs
using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Amiasea.Tannin.Common.Test;

public abstract class BaseTestFixture<TAppHost> : IAsyncLifetime
    where TAppHost : class
{
    private readonly CancellationTokenSource _cts = new();

    private bool _started;

    public DistributedApplication App { get; private set; } = null!;

    public IConfiguration Configuration { get; private set; } = null!;

    protected CancellationToken CancellationToken => _cts.Token;

    protected virtual string[] GetAppHostArgs(IConfiguration configuration) => [];

    protected virtual void ConfigureAppHostBuilder(
        IDistributedApplicationTestingBuilder builder,
        IConfiguration configuration)
    {
          var bundleRoot = Path.Combine(
          Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
          ".aspire",
          "bundle");

        var dcpPath = Path.Combine(
            bundleRoot,
            "dcp",
            OperatingSystem.IsWindows() ? "dcp.exe" : "dcp");

        if (File.Exists(dcpPath))
        {
            builder.Configuration["DcpPublisher:CliPath"] = dcpPath;
            builder.Configuration["DcpPublisher:DashboardPath"] =
                Path.Combine(bundleRoot, "dashboard");
        }
    }

    protected abstract Task StartAsync(
        DistributedApplication app,
        CancellationToken cancellationToken);

    protected virtual Task StopAsync(
        DistributedApplication app,
        CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task InitializeAsync()
    {
        _started = true;

        try
        {
            Configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var builder = await DistributedApplicationTestingBuilder
                .CreateAsync<TAppHost>(GetAppHostArgs(Configuration), _cts.Token);

            ConfigureAppHostBuilder(builder, Configuration);

            App = await builder.BuildAsync(_cts.Token);
            await App.StartAsync(_cts.Token);

            await StartAsync(App, _cts.Token);
        }
        catch
        {
            try
            {
              await DisposeAsync();
            }

            catch { }

            throw;
        }
    }

    public async Task DisposeAsync()
    {
        await _cts.CancelAsync();

        try
        {
            if (App is not null)
            {
                try
                {
                    if (_started)
                    {
                        _started = false;
                        await StopAsync(App, CancellationToken.None);
                    }
                }
                finally
                {
                    await App.DisposeAsync();
                }
            }
        }
        finally
        {
            _cts.Dispose();
        }
    }
}

public abstract class BaseTestFixture<TAppHost, TOutput> : BaseTestFixture<TAppHost>
    where TAppHost : class
{
    public TOutput Output { get; private set; } = default!;

    protected abstract Task<TOutput> StartWithOutputAsync(
        DistributedApplication app,
        CancellationToken cancellationToken);

    protected sealed override async Task StartAsync(
        DistributedApplication app,
        CancellationToken cancellationToken)
    {
        Output = await StartWithOutputAsync(app, cancellationToken);
    }
}

public abstract class BaseTestFixture<TAppHost, TOutput, TDbContext> : BaseTestFixture<TAppHost, TOutput>
    where TAppHost : class
    where TDbContext : DbContext
{
    protected abstract string GetConnectionString(TOutput output);

    public TDbContext CreateDbContext()
    {
        if (Output is null)
        {
            throw new InvalidOperationException(
                $"Fixture '{GetType().Name}' has not produced an Output yet.");
        }

        var connectionString = GetConnectionString(Output);

        var options = new DbContextOptionsBuilder<TDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return (TDbContext)Activator.CreateInstance(typeof(TDbContext), options)!;
    }
}
