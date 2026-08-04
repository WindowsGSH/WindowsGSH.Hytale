using System.Diagnostics;
using System.Globalization;
using WindowsGSH.Core.Java;
using WindowsGSH.Core.Modules;
using WindowsGSH.Core.Query;
using WindowsGSH.Core.Servers;

namespace WindowsGSH.Modules.Hytale;

public sealed class HytaleModule : IGameServerModule, IManifestBackedModule,
    IModuleExistingServerImportCapability, IModulePortCapability, IModuleUpdateCapability,
    IModuleConsoleCommandCapability
{
    private readonly JavaRuntimeLocator _javaRuntimeLocator;
    private ModuleManifest? _manifest;
    private string _moduleDirectory = AppContext.BaseDirectory;
    private ModuleManifest Manifest => _manifest ??= ModuleManifest.Load(Path.Combine(_moduleDirectory, "module.json"));
    public HytaleModule() : this(new JavaRuntimeLocator()) { }
    internal HytaleModule(JavaRuntimeLocator javaRuntimeLocator) => _javaRuntimeLocator = javaRuntimeLocator;
    public string Id => Manifest.Id;
    public string Name => Manifest.Name;
    public string Version => Manifest.Version;
    public ModuleCapabilities Capabilities => Manifest.ToCapabilities(false, false);
    public SteamInstallDefinition? SteamInstall => null;
    public ModuleRuntimeDefinition Runtime => Manifest.ToRuntime();
    public void Configure(ModuleManifest manifest, string moduleDirectory) { _manifest = manifest; _moduleDirectory = moduleDirectory; }
    public IReadOnlyList<ConfigFieldDefinition> GetConfigFields() => Manifest.ToConfigFields();
    public IReadOnlyList<ServerPortDefinition> GetPorts() => Manifest.ToPorts();
    public IReadOnlyList<ServerAddonDefinition> GetAddonDefinitions() => Manifest.ToAddons();
    public IReadOnlyList<ServerBackupTargetDefinition> GetBackupTargets() => Manifest.ToBackupTargets();
    public string GetServerName(IReadOnlyDictionary<string, object?> settings) => settings.TryGetValue("server.name", out var name) && name is not null ? name.ToString()! : "Hytale Dedicated Server";
    public ServerDisplayInfo GetDisplayInfo(ServerInstance instance) => new("0.0.0.0", Get(instance, "network.port", "5520"), "");
    public Task<IReadOnlyDictionary<string, object?>> ReadConfigFileSettingsAsync(ServerInstance instance, CancellationToken token) => HytaleSettings.ReadAsync(instance.InstallPath, token);
    public Task WriteConfigFileSettingsAsync(ServerInstance instance, CancellationToken token) => HytaleSettings.WriteAsync(instance, token);
    public Task<InstallPlan> CreateInstallPlanAsync(ServerInstance instance, CancellationToken token) => Task.FromResult(new InstallPlan(
        "hytale-downloader", "Official OAuth2 Hytale Downloader", instance.InstallPath,
        [
            "The downloader device login only authorizes downloading server files.",
            "After the first server start, run /auth login device in the server console and complete the displayed authorization.",
            "After authentication succeeds, run /auth persistence Encrypted."
        ]));
    public Task<ModuleUpdateResult> UpdateAsync(ServerInstance instance, CancellationToken token) =>
        UpdateAsync(instance, progress: null, token);
    public Task<ModuleUpdateResult> UpdateAsync(ServerInstance instance, IProgress<string>? progress, CancellationToken token) =>
        new HytaleDownloaderClient().UpdateAsync(instance, progress, token);

    public Task<ProcessStartInfo> CreateStartInfoAsync(ServerInstance instance, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var jar = FindJar(instance.InstallPath) ?? throw new FileNotFoundException("HytaleServer.jar was not found.");
        var aot = Path.Combine(Path.GetDirectoryName(jar)!, "HytaleServer.aot");
        var java = _javaRuntimeLocator.Locate(instance.AppSettings.Java.RuntimePath);
        if (!java.Found) throw new InvalidOperationException($"Java 25+ is required. {java.ErrorMessage}");
        if (!java.MajorVersion.HasValue || java.MajorVersion.Value < 25) throw new InvalidOperationException($"Hytale requires Java 25+, but Java {java.MajorVersion?.ToString() ?? "of unknown version"} was found.");
        var arguments = new List<string> { JavaRuntimeManager.BuildJvmCommandLine(instance.AppSettings.Java) };
        if (File.Exists(aot)) arguments.Add($"-XX:AOTCache={WindowsCommandLineEscaper.Quote(aot)}");
        arguments.Add("-jar"); arguments.Add(WindowsCommandLineEscaper.Quote(jar));
        arguments.Add("--assets"); arguments.Add(WindowsCommandLineEscaper.Quote(Path.Combine(instance.InstallPath, "Assets.zip")));
        arguments.Add("--bind"); arguments.Add($"0.0.0.0:{Number(instance, "network.port", 5520)}");
        if (Boolean(instance, "backup.enabled", true))
        {
            arguments.Add("--backup");
            arguments.Add("--backup-dir"); arguments.Add(WindowsCommandLineEscaper.Quote(Path.Combine(instance.InstallPath, "backups")));
            arguments.Add("--backup-frequency"); arguments.Add(Integer(instance, "backup.frequencyMinutes", 30, 1, 10080).ToString(CultureInfo.InvariantCulture));
        }
        var process = new ProcessStartInfo { FileName = java.ExecutablePath, WorkingDirectory = instance.InstallPath, Arguments = string.Join(" ", arguments), UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        return Task.FromResult(process);
    }

    public async Task<Process?> StartAsync(ServerInstance instance, CancellationToken token)
    {
        if (!IsInstallValid(instance)) throw new FileNotFoundException("HytaleServer.jar or Assets.zip was not found.");
        var process = new Process { StartInfo = await CreateStartInfoAsync(instance, token), EnableRaisingEvents = true };
        process.Start();
        return process;
    }

    public async Task StopAsync(ServerInstance instance, CancellationToken token)
    {
        foreach (var process in ServerProcessLocator.FindProcesses(this, instance.InstallPath)) using (process)
        {
            if (process.HasExited) continue;
            process.CloseMainWindow();
            await Task.Delay(TimeSpan.FromSeconds(5), token);
            if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(token); }
        }
    }

    public bool IsInstallValid(ServerInstance instance) => FindJar(instance.InstallPath) != null && File.Exists(Path.Combine(instance.InstallPath, "Assets.zip"));
    public string? GetConsoleLogPath(ServerInstance instance) => Path.Combine(instance.InstallPath, "logs");
    public Task<QueryResult> QueryAsync(ServerInstance instance, CancellationToken token) => Task.FromResult(new QueryResult(ModuleServerStatus.Unknown, Message: "WindowsGSH uses process status for Hytale."));
    public Task<string> ExecuteConsoleCommandAsync(ServerInstance instance, string command, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        ServerConsoleService.SendCommand(instance.Id, command);
        return Task.FromResult("Console command sent.");
    }
    public Task<string> ExecuteRconCommandAsync(ServerInstance instance, string command, CancellationToken token) => throw new NotSupportedException();
    public Task<IReadOnlyList<Process>> StartAddonProcessesAsync(ServerInstance instance, CancellationToken token) => Task.FromResult<IReadOnlyList<Process>>([]);
    public ServerAddonStatus GetAddonStatus(ServerInstance instance, string addonId) => new(addonId, false, false, "Unknown addon");
    public Task InstallAddonAsync(ServerInstance instance, string addonId, CancellationToken token) => throw new NotSupportedException();
    public Task RemoveAddonAsync(ServerInstance instance, string addonId, CancellationToken token) => throw new NotSupportedException();
    public bool CanImport(string path) { try { return FindJar(Resolve(path)) != null; } catch { return false; } }
    public async Task<ModuleExistingServerImportProbe> PreviewImportAsync(string path, CancellationToken token)
    {
        var source = Path.GetFullPath(path); var install = Resolve(source);
        if (FindJar(install) == null) throw new InvalidDataException("HytaleServer.jar was not found.");
        var values = await HytaleSettings.ReadAsync(install, token);
        var name = values.TryGetValue("server.name", out var configured) && configured is not null ? configured.ToString()! : Path.GetFileName(source);
        return new ModuleExistingServerImportProbe(name, install, values, ["Installation is managed through the official Hytale Downloader."]);
    }

    private static string Resolve(string path) { var source = Path.GetFullPath(path); if (FindJar(source) != null) return source; var files = Path.Combine(source, "serverfiles"); return FindJar(files) != null ? files : source; }
    private static string? FindJar(string path) { var official = Path.Combine(path, "Server", "HytaleServer.jar"); if (File.Exists(official)) return official; var legacy = Path.Combine(path, "HytaleServer.jar"); return File.Exists(legacy) ? legacy : null; }
    private static int Number(ServerInstance instance, string key, int fallback) => int.TryParse(Get(instance, key, fallback.ToString(CultureInfo.InvariantCulture)), out var value) && value is >= 1 and <= 65535 ? value : fallback;
    private static int Integer(ServerInstance instance, string key, int fallback, int minimum, int maximum) => int.TryParse(Get(instance, key, fallback.ToString(CultureInfo.InvariantCulture)), out var value) && value >= minimum && value <= maximum ? value : fallback;
    private static bool Boolean(ServerInstance instance, string key, bool fallback) => bool.TryParse(Get(instance, key, fallback.ToString(CultureInfo.InvariantCulture)), out var value) ? value : fallback;
    private static string Get(ServerInstance instance, string key, string fallback) => instance.Settings.TryGetValue(key, out var value) && value is not null ? value.ToString()!.Trim() : fallback;
}
