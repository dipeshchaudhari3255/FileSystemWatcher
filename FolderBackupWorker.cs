using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

public class FolderBackupWorker : ServiceBase
{
    private readonly ILogger<FolderBackupWorker> _logger;
    private readonly IConfiguration _configuration;
    private FileSystemWatcher _watcher;
    private CancellationTokenSource _cts;
    private Task _schedulerTask;
    private ConcurrentDictionary<string, DateTime> _changeQueue;
    private string _sourcePath;
    private string _backupPath;
    private int _pollIntervalSeconds;
    private string[] _excludedFolders;
    private string[] _excludedExtensions;

    public FolderBackupWorker()
    {
        ServiceName = "FolderBackupService";

        // Setup logging
        var loggerFactory = new LoggerFactory().AddConsole();
        _logger = loggerFactory.CreateLogger<FolderBackupWorker>();

        // Load configuration
        var configBuilder = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
        _configuration = configBuilder.Build();

        LoadConfiguration();
    }

    private void LoadConfiguration()
    {
        _sourcePath = _configuration["FileSystemWatcher:SourcePath"] ?? @"D:\DC\Project";
        _backupPath = _configuration["FileSystemWatcher:BackupPath"] ?? @"D:\DC\Backup\DailyBackup";
        _pollIntervalSeconds = int.Parse(
            _configuration["FileSystemWatcher:PollIntervalSeconds"] ?? "1"
        );
        _excludedFolders =
            _configuration.GetSection("FileSystemWatcher:ExcludedFolders").Get<string[]>()
            ?? new[] { "bin", "obj", ".vs" };
        _excludedExtensions =
            _configuration.GetSection("FileSystemWatcher:ExcludedExtensions").Get<string[]>()
            ?? new[] { ".user" };
    }

    protected override void OnStart(string[] args)
    {
        _logger.LogInformation("Folder Backup Service starting...");
        StartWorker();
    }

    protected override void OnStop()
    {
        _logger.LogInformation("Folder Backup Service stopping...");
        StopWorker();
    }

    public void StartConsole()
    {
        _logger.LogInformation("Starting Folder Backup Service in console mode...");
        StartWorker();
    }

    public new void Stop()
    {
        _logger.LogInformation("Stopping Folder Backup Service...");
        StopWorker();
    }

    private void StartWorker()
    {
        _cts = new CancellationTokenSource();
        _changeQueue = new ConcurrentDictionary<string, DateTime>();

        _watcher = new FileSystemWatcher(_sourcePath)
        {
            IncludeSubdirectories = true,
            NotifyFilter =
                NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
        };

        _watcher.Created += OnChange;
        _watcher.Changed += OnChange;
        _watcher.Renamed += OnRename;
        _watcher.Deleted += OnChange;

        _watcher.EnableRaisingEvents = true;

        _schedulerTask = Task.Run(() => SchedulerLoop(_cts.Token), _cts.Token);

        _logger.LogInformation(
            "Folder Backup Service started. Source: {Source}, Backup: {Backup}",
            _sourcePath,
            _backupPath
        );
    }

    private void StopWorker()
    {
        _cts?.Cancel();
        _watcher?.Dispose();
        _logger.LogInformation("Folder Backup Service stopped.");
    }

    private async Task SchedulerLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(_pollIntervalSeconds), token);
            ProcessBackup();
        }
    }

    private void OnChange(object sender, FileSystemEventArgs e)
    {
        if (IsExcluded(e.FullPath))
            return;
        _changeQueue[e.FullPath] = DateTime.UtcNow;
    }

    private void OnRename(object sender, RenamedEventArgs e)
    {
        if (IsExcluded(e.FullPath))
            return;
        _changeQueue[e.OldFullPath] = DateTime.UtcNow;
        _changeQueue[e.FullPath] = DateTime.UtcNow;
    }

    private bool IsExcluded(string fullPath)
    {
        fullPath = fullPath.Replace('/', '\\');
        foreach (var folder in _excludedFolders)
        {
            if (fullPath.IndexOf("\\" + folder + "\\", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        if (
            _excludedExtensions.Any(ext =>
                fullPath.EndsWith(ext, StringComparison.OrdinalIgnoreCase)
            )
        )
            return true;
        return false;
    }

    private void ProcessBackup()
    {
        foreach (var item in _changeQueue.ToArray())
        {
            try
            {
                bool sourceExists = File.Exists(item.Key) || Directory.Exists(item.Key);
                if (!sourceExists)
                {
                    string targetPath = item.Key.Replace(_sourcePath, _backupPath);
                    if (File.Exists(targetPath))
                    {
                        File.Delete(targetPath);
                        _logger.LogInformation("Deleted file from backup: {Path}", targetPath);
                    }
                    else if (Directory.Exists(targetPath))
                    {
                        Directory.Delete(targetPath, true);
                        _logger.LogInformation("Deleted folder from backup: {Path}", targetPath);
                    }
                    _changeQueue.TryRemove(item.Key, out _);
                    continue;
                }

                string targetPath2 = item.Key.Replace(_sourcePath, _backupPath);
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath2));

                if (File.Exists(item.Key))
                {
                    File.Copy(item.Key, targetPath2, true);
                    _logger.LogInformation("Backed up file: {Path}", item.Key);
                }
                else
                {
                    CopyDirectory(item.Key, targetPath2);
                    _logger.LogInformation("Backed up folder: {Path}", item.Key);
                }

                _changeQueue.TryRemove(item.Key, out _);
            }
            catch (Exception ex)
            {
                _logger.LogError("Backup failed: {0}", ex.Message);
            }
        }
    }

    private void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (var dir in Directory.GetDirectories(source))
            CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
    }
}
