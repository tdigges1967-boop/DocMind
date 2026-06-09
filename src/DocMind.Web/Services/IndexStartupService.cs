namespace DocMind.Web.Services;

public sealed class IndexStartupService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IndexStartupService> _logger;

    public IndexStartupService(IServiceProvider serviceProvider, ILogger<IndexStartupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var documentIndexService = scope.ServiceProvider.GetRequiredService<DocumentIndexService>();
            await documentIndexService.EnsureIndexedAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to index sample documents on startup.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
