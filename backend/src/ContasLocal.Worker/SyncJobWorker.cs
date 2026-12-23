using ContasLocal.Application.Sync;

namespace ContasLocal.Worker;

public sealed class SyncJobWorker(IServiceScopeFactory scopeFactory, ILogger<SyncJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<ISyncJobRepository>();
                var job = await repository.ClaimNextAsync(stoppingToken);
                if (job is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                try
                {
                    var runner = scope.ServiceProvider.GetRequiredService<IPluggySyncRunner>();
                    await runner.RunAsync(stoppingToken);
                    await repository.MarkSucceededAsync(job.Id, stoppingToken);
                    logger.LogInformation("Completed finance sync job {JobId} after attempt {Attempt}.", job.Id, job.Attempts);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    await repository.RetryOrFailAsync(job.Id, "A sincronização não foi concluída. Tente novamente.", stoppingToken);
                    logger.LogWarning("Finance sync job {JobId} failed with {FailureType}.", job.Id, exception.GetType().Name);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning("Sync worker could not claim a job. Failure type: {FailureType}.", exception.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
