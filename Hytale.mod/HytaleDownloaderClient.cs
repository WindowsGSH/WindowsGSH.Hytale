using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Runtime.InteropServices;
using WindowsGSH.Core.Modules;
using WindowsGSH.Core.Servers;

namespace WindowsGSH.Modules.Hytale;

internal sealed class HytaleDownloaderClient
{
    private const string Url = "https://downloader.hytale.com/hytale-downloader.zip";
    private const string ExeName = "hytale-downloader-windows-amd64.exe";
    private const long ToolArchiveLimit = 100L * 1024 * 1024;
    private const long GameArchiveLimit = 50L * 1024 * 1024 * 1024;
    private static readonly HttpClient Http = CreateHttpClient();

    public async Task<ModuleUpdateResult> UpdateAsync(ServerInstance instance, IProgress<string>? progress, CancellationToken token)
    {
        Directory.CreateDirectory(instance.InstallPath);
        var toolDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WindowsGSH", "HytaleDownloader");
        Directory.CreateDirectory(toolDir);
        var downloader = Path.Combine(toolDir, ExeName);
        await EnsureDownloaderAsync(downloader, toolDir, instance.Id, progress, token);
        var versionFile = Path.Combine(instance.ServerFolder, "hytale-version.txt");
        // -print-version requires authentication too. On first use it enters the device-login
        // flow, so suppressing its output here would hide the OAuth URL and appear to hang.
        // Let the logged download invocation below own first-time authentication instead.
        var credentialsFile = Path.Combine(toolDir, ".hytale-downloader-credentials.json");
        var availableVersion = File.Exists(credentialsFile)
            ? await ReadVersionAsync(downloader, toolDir, instance.Id, progress, token)
            : null;
        var installedVersion = File.Exists(versionFile) ? File.ReadAllText(versionFile).Trim() : null;
        if (!string.IsNullOrWhiteSpace(availableVersion) &&
            string.Equals(availableVersion, installedVersion, StringComparison.Ordinal) &&
            File.Exists(Path.Combine(instance.InstallPath, "Server", "HytaleServer.jar")) &&
            File.Exists(Path.Combine(instance.InstallPath, "Assets.zip")))
        {
            Report($"Hytale server is already current ({availableVersion}).", instance.Id, progress);
            return new ModuleUpdateResult(false, $"Hytale server is already current ({availableVersion}).", availableVersion);
        }

        var archive = Path.Combine(instance.ServerFolder, $"hytale-{Guid.NewGuid():N}.zip");
        var staging = Path.Combine(instance.ServerFolder, $"hytale-{Guid.NewGuid():N}");
        try
        {
            Report("Starting the official Hytale Downloader. Complete the device login shown below if requested.", instance.Id, progress);
            var exitCode = await RunAsync(downloader, toolDir, ["-skip-update-check", "-download-path", archive], instance.Id, progress, token);
            if (exitCode != 0) throw new InvalidOperationException($"The official Hytale Downloader exited with code {exitCode}.");
            ValidateGameArchive(archive);
            Directory.CreateDirectory(staging);
            ExtractSafely(archive, staging, 250_000, GameArchiveLimit);
            if (!File.Exists(Path.Combine(staging, "Server", "HytaleServer.jar")) || !File.Exists(Path.Combine(staging, "Assets.zip")))
                throw new InvalidDataException("The extracted download did not contain the required Hytale server files.");
            CopyFiles(staging, instance.InstallPath, token);
            var version = availableVersion ?? await ReadVersionAsync(downloader, toolDir, instance.Id, progress, token);
            if (!string.IsNullOrWhiteSpace(version)) File.WriteAllText(versionFile, version);
            Report("", instance.Id, progress);
            Report("============================================================", instance.Id, progress);
            Report("IMPORTANT: FIRST-START HYTALE AUTHENTICATION IS STILL REQUIRED", instance.Id, progress);
            Report("1. Start this server and open its WindowsGSH console.", instance.Id, progress);
            Report("2. Run: /auth login device", instance.Id, progress);
            Report("3. Complete the URL and device-code authorization shown there.", instance.Id, progress);
            Report("4. After authentication succeeds, run: /auth persistence Encrypted", instance.Id, progress);
            Report("The downloader login does not authenticate the running server.", instance.Id, progress);
            Report("============================================================", instance.Id, progress);
            return new ModuleUpdateResult(true, version == null ? "Hytale server files were installed through the official downloader." : $"Hytale server {version} was installed through the official downloader.", version, "game.zip");
        }
        finally { TryDeleteFile(archive); TryDeleteDirectory(staging); }
    }

    private static async Task EnsureDownloaderAsync(string downloader, string toolDir, string serverId, IProgress<string>? progress, CancellationToken token)
    {
        if (File.Exists(downloader) && IsTrusted(downloader)) return;
        var zip = Path.Combine(toolDir, $"tool-{Guid.NewGuid():N}.zip");
        var staging = Path.Combine(toolDir, $"tool-{Guid.NewGuid():N}");
        try
        {
            Report("Downloading the official Hytale Downloader from downloader.hytale.com...", serverId, progress);
            using var response = await Http.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is > ToolArchiveLimit) throw new InvalidDataException("The downloader archive exceeded the allowed size.");
            await using (var input = await response.Content.ReadAsStreamAsync(token))
            await using (var output = new FileStream(zip, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await CopyLimitedAsync(input, output, ToolArchiveLimit, token);
            Directory.CreateDirectory(staging);
            ExtractSafely(zip, staging, 20, ToolArchiveLimit);
            var candidate = Path.Combine(staging, ExeName);
            if (!File.Exists(candidate) || !IsTrusted(candidate)) throw new InvalidDataException("The downloader did not have a valid Hypixel Studios Authenticode certificate.");
            File.Move(candidate, downloader, true);
            Report("Verified the official Hytale Downloader publisher certificate.", serverId, progress);
        }
        finally { TryDeleteFile(zip); TryDeleteDirectory(staging); }
    }

    private static async Task<string?> ReadVersionAsync(string downloader, string toolDir, string serverId, IProgress<string>? progress, CancellationToken token)
    {
        var lines = new List<string>();
        var code = await RunAsync(downloader, toolDir, ["-skip-update-check", "-print-version"], serverId, progress, token, lines.Add, false);
        return code == 0 ? lines.Select(x => x.Trim()).LastOrDefault(x => x.Length > 0) : null;
    }

    private static async Task<int> RunAsync(string downloader, string workingDir, IReadOnlyList<string> arguments, string serverId, IProgress<string>? progress, CancellationToken token, Action<string>? capture = null, bool log = true)
    {
        var info = new ProcessStartInfo { FileName = downloader, WorkingDirectory = workingDir, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = info, EnableRaisingEvents = true };
        if (!process.Start()) throw new InvalidOperationException("The official Hytale Downloader could not be started.");
        var standardOutput = PumpOutputAsync(process.StandardOutput, serverId, progress, capture, log, token);
        var standardError = PumpOutputAsync(process.StandardError, serverId, progress, capture, log, token);
        try { await process.WaitForExitAsync(token); await Task.WhenAll(standardOutput, standardError); return process.ExitCode; }
        catch (OperationCanceledException) { try { if (!process.HasExited) process.Kill(true); } catch { } throw; }
    }

    private static async Task PumpOutputAsync(StreamReader reader, string serverId, IProgress<string>? progress, Action<string>? capture, bool log, CancellationToken token)
    {
        var buffer = new char[256];
        while (true)
        {
            var read = await reader.ReadAsync(buffer, token);
            if (read == 0) return;
            var chunk = new string(buffer, 0, read).TrimEnd('\r', '\n');
            if (string.IsNullOrWhiteSpace(chunk)) continue;
            capture?.Invoke(chunk);
            if (log) Report($"Hytale Downloader: {chunk}", serverId, progress);
        }
    }

    private static void Report(string message, string serverId, IProgress<string>? progress)
    {
        ModuleLog.Add(message, serverId);
        progress?.Report(message);
    }

    private static bool IsTrusted(string path)
    {
        try
        {
            if (!VerifyAuthenticode(path)) return false;
#pragma warning disable SYSLIB0057 // No X509CertificateLoader API reads an Authenticode signer from a PE file.
            using var signed = X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
            return signed.Subject.Contains("O=Hypixel Studios Canada Inc", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static void ValidateGameArchive(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("The downloader did not create the requested game archive.", path);
        using var zip = ZipFile.OpenRead(path);
        bool Has(string name) => zip.Entries.Any(e => string.Equals(Normalize(e.FullName), name, StringComparison.OrdinalIgnoreCase));
        if (!Has("Server/HytaleServer.jar") || !Has("Assets.zip")) throw new InvalidDataException("The downloaded archive did not contain Server/HytaleServer.jar and Assets.zip.");
    }

    private static void ExtractSafely(string archivePath, string destination, int maxEntries, long maxBytes)
    {
        using var zip = ZipFile.OpenRead(archivePath); if (zip.Entries.Count > maxEntries) throw new InvalidDataException("The archive contained too many files.");
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination)); long total = 0;
        foreach (var entry in zip.Entries)
        {
            total = checked(total + entry.Length); if (total > maxBytes) throw new InvalidDataException("The archive exceeded the allowed expanded size.");
            var target = Path.GetFullPath(Path.Combine(root, Normalize(entry.FullName)));
            if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"Archive entry '{entry.FullName}' escaped the destination.");
            if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(target); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!); entry.ExtractToFile(target, false);
        }
    }

    private static void CopyFiles(string source, string destination, CancellationToken token)
    {
        var sourceRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source)); var destinationRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        foreach (var file in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            token.ThrowIfCancellationRequested(); var target = Path.GetFullPath(Path.Combine(destinationRoot, Path.GetRelativePath(sourceRoot, file)));
            if (!target.StartsWith(destinationRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("A downloaded file escaped the installation folder.");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(file, target, true);
        }
    }

    private static async Task CopyLimitedAsync(Stream input, Stream output, long limit, CancellationToken token)
    {
        var buffer = new byte[81920]; long total = 0; int read;
        while ((read = await input.ReadAsync(buffer, token)) != 0) { total = checked(total + read); if (total > limit) throw new InvalidDataException("The download exceeded the allowed size."); await output.WriteAsync(buffer.AsMemory(0, read), token); }
    }

    private static string Normalize(string value) => value.Replace('\\', '/');
    private static HttpClient CreateHttpClient() { var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) }; client.DefaultRequestHeaders.UserAgent.ParseAdd("WindowsGSH-Hytale-Module/1.1"); return client; }
    private static void TryDeleteFile(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }
    private static void TryDeleteDirectory(string path) { try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { } }

    private static readonly Guid WinTrustAction = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    private static bool VerifyAuthenticode(string path)
    {
        var pathPointer = IntPtr.Zero;
        var fileInfoPointer = IntPtr.Zero;
        var trustDataPointer = IntPtr.Zero;
        try
        {
            pathPointer = Marshal.StringToCoTaskMemUni(path);
            var fileInfo = new WinTrustFileInfo
            {
                StructureSize = (uint)Marshal.SizeOf<WinTrustFileInfo>(),
                FilePath = pathPointer
            };
            fileInfoPointer = Marshal.AllocCoTaskMem(Marshal.SizeOf<WinTrustFileInfo>());
            Marshal.StructureToPtr(fileInfo, fileInfoPointer, false);
            var trustData = new WinTrustData
            {
                StructureSize = (uint)Marshal.SizeOf<WinTrustData>(),
                UiChoice = 2,
                UnionChoice = 1,
                FileInfo = fileInfoPointer,
                ProviderFlags = 0x00000080
            };
            trustDataPointer = Marshal.AllocCoTaskMem(Marshal.SizeOf<WinTrustData>());
            Marshal.StructureToPtr(trustData, trustDataPointer, false);
            return WinVerifyTrust(IntPtr.Zero, WinTrustAction, trustDataPointer) == 0;
        }
        finally
        {
            if (trustDataPointer != IntPtr.Zero) Marshal.FreeCoTaskMem(trustDataPointer);
            if (fileInfoPointer != IntPtr.Zero) Marshal.FreeCoTaskMem(fileInfoPointer);
            if (pathPointer != IntPtr.Zero) Marshal.FreeCoTaskMem(pathPointer);
        }
    }

    [DllImport("wintrust.dll", ExactSpelling = true, PreserveSig = true)]
    private static extern int WinVerifyTrust(IntPtr windowHandle, [MarshalAs(UnmanagedType.LPStruct)] Guid action, IntPtr trustData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustFileInfo
    {
        public uint StructureSize;
        public IntPtr FilePath;
        public IntPtr FileHandle;
        public IntPtr KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustData
    {
        public uint StructureSize;
        public IntPtr PolicyCallbackData;
        public IntPtr SipClientData;
        public uint UiChoice;
        public uint RevocationChecks;
        public uint UnionChoice;
        public IntPtr FileInfo;
        public uint StateAction;
        public IntPtr StateData;
        public IntPtr UrlReference;
        public uint ProviderFlags;
        public uint UiContext;
    }
}
