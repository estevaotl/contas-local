using ContasLocal.Application.Invoices;
using ContasLocal.Application.Reports;

namespace ContasLocal.Worker;

public sealed class ReportJobWorker(IServiceScopeFactory scopeFactory, ILogger<ReportJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<IReportJobRepository>();
                var job = await repository.ClaimNextAsync(stoppingToken);
                if (job is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                try
                {
                    var invoices = scope.ServiceProvider.GetRequiredService<IInvoiceQuery>();
                    var exporter = scope.ServiceProvider.GetRequiredService<IReportExporter>();
                    var data = await invoices.GetMonthAsync(job.Month, null, stoppingToken, job.InstitutionBank);
                    var file = exporter.Export(data, job.Format);
                    await repository.MarkSucceededAsync(job.Id, file, stoppingToken);
                    logger.LogInformation("Completed report job {JobId} in {Format} format for {Month}.", job.Id, job.Format, job.Month);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    await repository.RetryOrFailAsync(job.Id, "Não foi possível gerar o relatório. Tente novamente.", stoppingToken);
                    logger.LogWarning("Report job {JobId} failed with {FailureType}.", job.Id, exception.GetType().Name);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning("Report worker could not claim a job. Failure type: {FailureType}.", exception.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
