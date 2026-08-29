using Microsoft.Data.Sqlite;

namespace LinkPulse.Server.Services;

public sealed class SqliteBackupService(
    IConfiguration configuration,
    IWebHostEnvironment environment,
    ILogger<SqliteBackupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalHours = Math.Clamp(configuration.GetValue("Backup:IntervalHours", 24), 1, 168);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(intervalHours));

        do
        {
            try
            {
                await CreateBackupAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Não foi possível criar o backup automático do SQLite.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CreateBackupAsync(CancellationToken cancellationToken)
    {
        string sourceConnectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=linkpulse.db";
        string configuredDirectory = configuration["Backup:Directory"] ?? ".linkpulse/backups";
        string backupDirectory = Path.GetFullPath(configuredDirectory, environment.ContentRootPath);
        Directory.CreateDirectory(backupDirectory);

        string backupPath = Path.Combine(
            backupDirectory,
            $"linkpulse-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmssfff}.db");
        var targetBuilder = new SqliteConnectionStringBuilder { DataSource = backupPath };

        await using var source = new SqliteConnection(sourceConnectionString);
        await using var target = new SqliteConnection(targetBuilder.ConnectionString);
        await source.OpenAsync(cancellationToken);
        await target.OpenAsync(cancellationToken);
        source.BackupDatabase(target);

        int retentionCount = Math.Clamp(configuration.GetValue("Backup:RetentionCount", 7), 1, 100);
        foreach (string oldBackup in Directory
            .EnumerateFiles(backupDirectory, "linkpulse-*.db")
            .OrderByDescending(File.GetCreationTimeUtc)
            .Skip(retentionCount))
        {
            File.Delete(oldBackup);
        }

        logger.LogInformation("Backup SQLite criado em {BackupPath}.", backupPath);
    }
}
