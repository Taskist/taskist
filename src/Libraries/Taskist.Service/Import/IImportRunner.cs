using Hangfire;

namespace Taskist.Service.Import;

public interface IImportRunner
{
    [AutomaticRetry(Attempts = 0)]
    Task RunAsync(int batchId);
}
