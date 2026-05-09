namespace AuthTemplate.Api.Data;

public sealed class DatabaseInitializer(UserRepository users) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
        => users.EnsureCreatedAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;
}
