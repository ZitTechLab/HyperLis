using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using HyperLisUI.Models;

namespace HyperLisUI.Helpers
{
    public static class DownloadHelper
    {
        private static readonly string JsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Download", "applications.json");
        private static readonly string ImagesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "Apps");

        private const int InstallTimeoutMs = 12 * 60 * 1000;
        private const int UninstallTimeoutMs = 10 * 60 * 1000;
        private const int RefreshTimeoutMs = 20 * 1000;
        private const int WingetVerifyTimeoutMs = 15 * 1000;
        private const int ChocoVerifyTimeoutMs = 10 * 1000;
        private static readonly HttpClient PortableHttpClient = CreatePortableHttpClient();

        private static HttpClient CreatePortableHttpClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("HyperLis/1.0");
            return client;
        }

        public static async Task<List<CategoryGroup>> LoadAppsAsync()
        {
            return await Task.Run(() =>
            {
                if (!File.Exists(JsonPath)) return new List<CategoryGroup>();

                try
                {
                    string json = File.ReadAllText(JsonPath);
                    var rawData = JsonSerializer.Deserialize<Dictionary<string, AppJson>>(json);

                    if (rawData == null) return new List<CategoryGroup>();

                    var apps = new List<AppItem>();
                    var iconFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    if (Directory.Exists(ImagesPath))
                    {
                        foreach (var file in Directory.GetFiles(ImagesPath))
                        {
                            iconFiles[Path.GetFileNameWithoutExtension(file)] = file;
                        }
                    }

                    foreach (var kvp in rawData)
                    {
                        string id = kvp.Key;
                        var data = kvp.Value;
                        string? iconPath = null;

                        if (iconFiles.TryGetValue(id, out string? realPath))
                        {
                            iconPath = realPath;
                        }

                        apps.Add(new AppItem
                        {
                            Id = id,
                            Name = data.content,
                            Description = data.description,
                            Category = data.category,
                            Link = data.link,
                            ChocoId = data.choco,
                            WingetId = data.winget,
                            DirectUrl = data.directUrl,
                            DirectUrlX64 = data.directUrlX64,
                            DirectUrlX86 = data.directUrlX86,
                            DirectUrlArm64 = data.directUrlArm64,
                            PortableFolder = data.portableFolder,
                            ExecutablePath = data.executablePath,
                            ExecutableX64 = data.executableX64,
                            ExecutableX86 = data.executableX86,
                            ExecutableArm64 = data.executableArm64,
                            IconPath = iconPath,
                            IsSelected = false,
                            IsInstalled = false
                        });
                    }

                    return apps
                        .GroupBy(a => a.Category)
                        .Select(g => new CategoryGroup
                        {
                            CategoryName = g.Key,
                            Apps = g.ToList()
                        })
                        .OrderBy(g => g.CategoryName)
                        .ToList();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error loading apps: {ex.Message}");
                    Logger.LogCrash(ex, nameof(DownloadHelper) + ".LoadAppsAsync");
                    return new List<CategoryGroup>();
                }
            });
        }

        public static async Task UpdateInstalledStatusAsync(List<CategoryGroup> categories)
        {
            if (categories == null || categories.Count == 0)
            {
                return;
            }

            var chocoTask = GetInstalledChocoPackages(RefreshTimeoutMs, CommandKind.Refresh);
            var wingetTask = GetInstalledWingetPackages(RefreshTimeoutMs, CommandKind.Refresh);

            await Task.WhenAll(chocoTask, wingetTask);

            ApplyInstalledState(
                categories.SelectMany(group => group.Apps ?? Enumerable.Empty<AppItem>()),
                chocoTask.Result,
                wingetTask.Result);
        }

        public static async Task<HashSet<string>> GetInstalledChocoPackages(int timeoutMs = RefreshTimeoutMs, CommandKind commandKind = CommandKind.Refresh)
        {
            var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                string cmd = $"{GetChocoCommand()} list --local-only --limit-output";
                var result = await Utilities.RunCommandMonitoredAsync(cmd, commandKind, timeoutMs, captureOutput: true);
                if (result.TimedOut)
                {
                    Logger.LogInfo("DOWNLOAD", "Chocolatey refresh timed out.");
                    return installed;
                }

                if (string.IsNullOrWhiteSpace(result.StdOut))
                {
                    return installed;
                }

                using var reader = new StringReader(result.StdOut);
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split('|');
                    if (parts.Length > 0)
                    {
                        installed.Add(parts[0].Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting choco packages: {ex.Message}");
                Logger.LogCrash(ex, nameof(DownloadHelper) + ".GetInstalledChocoPackages");
            }
            return installed;
        }

        public static async Task<HashSet<string>> GetInstalledWingetPackages(int timeoutMs = RefreshTimeoutMs, CommandKind commandKind = CommandKind.Refresh)
        {
            var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string psCommand = $"& '{WingetPath}' list | Out-String -Width 512";
                string cmd = $"powershell -NoProfile -Command \"{psCommand}\"";

                var result = await Utilities.RunCommandMonitoredAsync(cmd, commandKind, timeoutMs, captureOutput: true);
                if (result.TimedOut)
                {
                    Logger.LogInfo("DOWNLOAD", "Winget refresh timed out.");
                    return installed;
                }

                if (string.IsNullOrWhiteSpace(result.StdOut)) return installed;

                using var reader = new StringReader(result.StdOut);
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (line.StartsWith("Name") && line.Contains("Id")) continue;
                    if (line.StartsWith("---")) continue;

                    var tokens = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var token in tokens)
                    {
                        if (token.Length > 2)
                        {
                            installed.Add(token.Trim());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting winget packages: {ex.Message}");
                Logger.LogCrash(ex, nameof(DownloadHelper) + ".GetInstalledWingetPackages");
            }
            return installed;
        }

        private static string GetChocoCommand()
        {
            string chocoPath = @"C:\ProgramData\chocolatey\bin\choco.exe";
            if (File.Exists(chocoPath))
            {
                return $"\"{chocoPath}\"";
            }
            return "choco";
        }

        public static async Task<List<PackageOperationResult>> InstallPackages(List<AppItem> apps, Action<double>? progressCallback = null)
        {
            return await RunPackageOperationsAsync(apps, CommandKind.Install, InstallTimeoutMs, progressCallback);
        }

        public static async Task<List<PackageOperationResult>> UninstallPackages(List<AppItem> apps, Action<double>? progressCallback = null)
        {
            return await RunPackageOperationsAsync(apps, CommandKind.Uninstall, UninstallTimeoutMs, progressCallback);
        }

        public static async Task<List<PackageOperationResult>> VerifyInstalledAppsAsync(IEnumerable<AppItem> apps, bool expectedInstalled)
        {
            var results = new List<PackageOperationResult>();
            if (apps == null)
            {
                return results;
            }

            foreach (var app in apps.Where(a => a != null).Distinct())
            {
                var packageManager = GetPackageManager(app);
                if (packageManager == PackageManagerKind.Unknown)
                {
                    results.Add(new PackageOperationResult
                    {
                        App = app,
                        PackageManager = packageManager,
                        Status = PackageOperationStatus.VerificationDeferred,
                        Message = "No supported package manager metadata found."
                    });
                    continue;
                }

                if (packageManager == PackageManagerKind.DirectPortable)
                {
                    bool isPortableInstalled = IsPortableAppInstalled(app);
                    results.Add(new PackageOperationResult
                    {
                        App = app,
                        PackageManager = packageManager,
                        Status = isPortableInstalled == expectedInstalled ? PackageOperationStatus.Succeeded : PackageOperationStatus.Failed,
                        DetectedInstalledState = isPortableInstalled,
                        Message = isPortableInstalled == expectedInstalled ? "Portable verification succeeded." : "Portable state did not match expected state."
                    });
                    continue;
                }

                CommandExecutionResult execution;
                if (packageManager == PackageManagerKind.Winget)
                {
                    string wingetId = app.WingetId ?? string.Empty;
                    string source = IsMsStoreApp(app) ? "msstore" : "winget";
                    string psCommand = $"& '{WingetPath}' list --id '{EscapePowerShellValue(wingetId)}' --exact --source {source} | Out-String -Width 512";
                    execution = await Utilities.RunCommandMonitoredAsync(
                        $"powershell -NoProfile -Command \"{psCommand}\"",
                        CommandKind.Verify,
                        WingetVerifyTimeoutMs,
                        captureOutput: true);
                }
                else
                {
                    string chocoId = SanitizePackageId(app.ChocoId);
                    string cmd = $"{GetChocoCommand()} list --local-only {chocoId} --limit-output";
                    execution = await Utilities.RunCommandMonitoredAsync(
                        cmd,
                        CommandKind.Verify,
                        ChocoVerifyTimeoutMs,
                        captureOutput: true);
                }

                if (execution.TimedOut)
                {
                    results.Add(new PackageOperationResult
                    {
                        App = app,
                        PackageManager = packageManager,
                        Status = PackageOperationStatus.VerificationDeferred,
                        Execution = execution,
                        Message = "Verification timed out."
                    });
                    continue;
                }

                bool isInstalled = packageManager == PackageManagerKind.Winget
                    ? OutputIndicatesWingetPackagePresent(execution.StdOut, app.WingetId)
                    : OutputIndicatesChocolateyPackagePresent(execution.StdOut, app.ChocoId);

                results.Add(new PackageOperationResult
                {
                    App = app,
                    PackageManager = packageManager,
                    Status = isInstalled == expectedInstalled ? PackageOperationStatus.Succeeded : PackageOperationStatus.Failed,
                    Execution = execution,
                    DetectedInstalledState = isInstalled,
                    Message = isInstalled == expectedInstalled ? "Verification succeeded." : "Verification result did not match expected state."
                });
            }

            return results;
        }

        private static async Task<List<PackageOperationResult>> RunPackageOperationsAsync(
            List<AppItem> apps,
            CommandKind commandKind,
            int timeoutMs,
            Action<double>? progressCallback)
        {
            var results = new List<PackageOperationResult>();
            if (apps == null || apps.Count == 0) return results;

            int total = apps.Count;
            int processed = 0;

            foreach (var app in apps)
            {
                var packageManager = GetPackageManager(app);
                PackageOperationResult operationResult;

                if (packageManager == PackageManagerKind.Unknown)
                {
                    operationResult = new PackageOperationResult
                    {
                        App = app,
                        PackageManager = packageManager,
                        Status = PackageOperationStatus.Failed,
                        Message = "No supported package manager metadata found."
                    };
                }
                else if (packageManager == PackageManagerKind.DirectPortable)
                {
                    Logger.LogInfo("DOWNLOAD", $"{commandKind} started for {app.Name} via {packageManager}.");
                    operationResult = commandKind == CommandKind.Install
                        ? await InstallDirectPortableAsync(app)
                        : await UninstallDirectPortableAsync(app);
                }
                else if (commandKind == CommandKind.Uninstall && packageManager == PackageManagerKind.Chocolatey)
                {
                    Logger.LogInfo("DOWNLOAD", $"{commandKind} started for {app.Name} via {packageManager}.");
                    operationResult = await RunChocolateyUninstallAsync(app, timeoutMs);
                }
                else
                {
                    string command = BuildPackageCommand(app, packageManager, commandKind);
                    Logger.LogInfo("DOWNLOAD", $"{commandKind} started for {app.Name} via {packageManager}.");
                    var execution = await Utilities.RunCommandMonitoredAsync(command, commandKind, timeoutMs, captureOutput: false, windowStyle: ProcessWindowStyle.Minimized);

                    operationResult = new PackageOperationResult
                    {
                        App = app,
                        PackageManager = packageManager,
                        Execution = execution,
                        Status = MapCommandResultStatus(execution, commandKind),
                        Message = BuildOperationMessage(execution)
                    };
                }

                results.Add(operationResult);
                processed++;
                progressCallback?.Invoke((double)processed / total * 100);
                Logger.LogInfo("DOWNLOAD", $"{commandKind} finished for {app.Name}. Status={operationResult.Status}.");
            }

            return results;
        }

        private static async Task<PackageOperationResult> RunChocolateyUninstallAsync(AppItem app, int timeoutMs)
        {
            string baseId = SanitizePackageId(app.ChocoId);
            var installedPackages = await GetInstalledChocoPackages(RefreshTimeoutMs, CommandKind.Refresh);
            var uninstallTargets = GetChocolateyPackageAliases(baseId)
                .Where(installedPackages.Contains)
                .OrderBy(target => target.Equals(baseId, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ToList();

            if (uninstallTargets.Count == 0)
            {
                return new PackageOperationResult
                {
                    App = app,
                    PackageManager = PackageManagerKind.Chocolatey,
                    Status = PackageOperationStatus.Succeeded,
                    Message = "Package is already absent."
                };
            }

            CommandExecutionResult? lastExecution = null;
            bool anyTimedOut = false;
            var messageParts = new List<string>();

            foreach (string target in uninstallTargets)
            {
                string uninstallCmd = $"{GetChocoCommand()} uninstall {target} -y";
                lastExecution = await Utilities.RunCommandMonitoredAsync(uninstallCmd, CommandKind.Uninstall, timeoutMs, captureOutput: false, windowStyle: ProcessWindowStyle.Minimized);
                messageParts.Add($"{target}: {BuildOperationMessage(lastExecution)}");

                if (lastExecution.TimedOut)
                {
                    anyTimedOut = true;
                    continue;
                }

                if (!IsSuccessfulUninstallExitCode(lastExecution.ExitCode))
                {
                    string forceCmd = $"{GetChocoCommand()} uninstall {target} -y -n --skip-autouninstaller";
                    Logger.LogInfo("DOWNLOAD", $"Retrying uninstall for {app.Name} target {target} with Chocolatey force options.");
                    lastExecution = await Utilities.RunCommandMonitoredAsync(forceCmd, CommandKind.Uninstall, timeoutMs, captureOutput: false, windowStyle: ProcessWindowStyle.Minimized);
                    messageParts.Add($"{target} force: {BuildOperationMessage(lastExecution)}");
                    if (lastExecution.TimedOut)
                    {
                        anyTimedOut = true;
                    }
                }
            }

            var remainingPackages = await GetInstalledChocoPackages(RefreshTimeoutMs, CommandKind.Refresh);
            bool stillInstalled = GetChocolateyPackageAliases(baseId).Any(remainingPackages.Contains);

            return new PackageOperationResult
            {
                App = app,
                PackageManager = PackageManagerKind.Chocolatey,
                Execution = lastExecution,
                Status = stillInstalled
                    ? (anyTimedOut ? PackageOperationStatus.TimedOut : PackageOperationStatus.Failed)
                    : PackageOperationStatus.Succeeded,
                Message = stillInstalled
                    ? $"Remaining Chocolatey packages detected for {baseId}. {string.Join(" | ", messageParts)}"
                    : string.Join(" | ", messageParts)
            };
        }

        private static string BuildPackageCommand(AppItem app, PackageManagerKind packageManager, CommandKind commandKind)
        {
            if (packageManager == PackageManagerKind.Winget)
            {
                string wingetId = SanitizePackageId(app.WingetId);
                string source = IsMsStoreApp(app) ? "msstore" : "winget";
                string exePath = WingetPath == "winget" ? "winget" : $"\"{WingetPath}\"";
                string cmd;
                if (commandKind == CommandKind.Install)
                {
                    cmd = $"{exePath} install --id {wingetId} --exact --source {source} --accept-source-agreements --accept-package-agreements";
                }
                else
                {
                    cmd = $"{exePath} uninstall --id {wingetId} --exact --source {source} --accept-source-agreements";
                }
                return WingetPath == "winget" ? cmd : $"\"{cmd}\"";
            }

            string chocoId = SanitizePackageId(app.ChocoId);
            if (commandKind == CommandKind.Install)
            {
                return $"{GetChocoCommand()} install {chocoId} -y";
            }

            return $"{GetChocoCommand()} uninstall {chocoId} -y";
        }

        private static PackageOperationStatus MapCommandResultStatus(CommandExecutionResult execution, CommandKind commandKind)
        {
            if (execution.TimedOut)
            {
                return PackageOperationStatus.TimedOut;
            }

            bool success = commandKind == CommandKind.Uninstall
                ? IsSuccessfulUninstallExitCode(execution.ExitCode)
                : IsSuccessfulInstallExitCode(execution.ExitCode);

            return success ? PackageOperationStatus.Succeeded : PackageOperationStatus.Failed;
        }

        private static bool IsSuccessfulInstallExitCode(int exitCode)
        {
            return exitCode == 0 || exitCode == 1641 || exitCode == 3010;
        }

        private static bool IsSuccessfulUninstallExitCode(int exitCode)
        {
            return exitCode == 0 || exitCode == 1605 || exitCode == 1614 || exitCode == 1641 || exitCode == 3010;
        }

        private static string BuildOperationMessage(CommandExecutionResult execution)
        {
            if (execution.TimedOut)
            {
                return "Command timed out.";
            }

            if (!string.IsNullOrWhiteSpace(execution.StdErr))
            {
                return execution.StdErr.Trim();
            }

            if (!string.IsNullOrWhiteSpace(execution.StdOut))
            {
                return execution.StdOut.Trim();
            }

            return execution.ExitCode == 0 ? "Command completed." : $"Command failed with exit code {execution.ExitCode}.";
        }

        private static PackageManagerKind GetPackageManager(AppItem app)
        {
            if (IsDirectPortableApp(app))
            {
                return PackageManagerKind.DirectPortable;
            }

            if (IsWingetApp(app))
            {
                return PackageManagerKind.Winget;
            }

            if (!string.IsNullOrWhiteSpace(app.ChocoId) &&
                !app.ChocoId.Equals("na", StringComparison.OrdinalIgnoreCase))
            {
                return PackageManagerKind.Chocolatey;
            }

            return PackageManagerKind.Unknown;
        }

        private static void ApplyInstalledState(IEnumerable<AppItem> apps, HashSet<string> installedChoco, HashSet<string> installedWinget)
        {
            foreach (var app in apps)
            {
                bool installed = IsPortableAppInstalled(app)
                    || IsChocolateyAppInstalled(app, installedChoco)
                    || (!string.IsNullOrEmpty(app.WingetId) && installedWinget.Contains(app.WingetId));

                app.IsInstalled = installed;
            }
        }

        #region Direct Portable Archive Support

        private static bool IsDirectPortableApp(AppItem app) =>
            !string.IsNullOrWhiteSpace(ResolveDirectUrl(app));

        private static string? ResolveDirectUrl(AppItem app) =>
            RuntimeInformation.OSArchitecture switch
            {
                Architecture.Arm64 => FirstNonEmpty(app.DirectUrlArm64, app.DirectUrlX64, app.DirectUrl),
                Architecture.X86 => FirstNonEmpty(app.DirectUrlX86, app.DirectUrl),
                _ => FirstNonEmpty(app.DirectUrlX64, app.DirectUrl)
            };

        private static string ResolveExecutableRelativePath(AppItem app) =>
            FirstNonEmpty(
                RuntimeInformation.OSArchitecture switch
                {
                    Architecture.Arm64 => app.ExecutableArm64,
                    Architecture.X86 => app.ExecutableX86,
                    _ => app.ExecutableX64
                },
                app.ExecutablePath) ?? string.Empty;

        private static string? FirstNonEmpty(params string?[] candidates) =>
            candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))?.Trim();

        private static string GetPortableFolderName(AppItem app)
        {
            string raw = FirstNonEmpty(app.PortableFolder, app.Name, app.Id) ?? "PortableApp";
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                raw = raw.Replace(invalid, '_');
            }
            return raw.Trim();
        }

        private static IEnumerable<string> GetPortableInstallCandidates(AppItem app)
        {
            string folder = GetPortableFolderName(app);
            var dirs = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
            };

            return dirs
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(d => Path.Combine(d, folder));
        }

        private static string GetWritablePortableInstallDir(AppItem app)
        {
            foreach (string candidate in GetPortableInstallCandidates(app))
            {
                string? parent = Path.GetDirectoryName(candidate);
                if (!string.IsNullOrEmpty(parent) && CanWriteToDirectory(parent))
                {
                    return candidate;
                }
            }

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                GetPortableFolderName(app));
        }

        private static bool CanWriteToDirectory(string directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
                string probe = Path.Combine(directory, $".hyperlis_probe_{Guid.NewGuid():N}");
                using (File.Create(probe)) { }
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string? FindInstalledPortableExecutable(AppItem app)
        {
            if (!IsDirectPortableApp(app))
            {
                return null;
            }

            string relExe = ResolveExecutableRelativePath(app);
            string exeFileName = Path.GetFileName(relExe);

            foreach (string dir in GetPortableInstallCandidates(app))
            {
                if (!Directory.Exists(dir)) continue;

                if (!string.IsNullOrEmpty(relExe))
                {
                    string expected = Path.Combine(dir, relExe);
                    if (File.Exists(expected)) return expected;
                }

                if (!string.IsNullOrEmpty(exeFileName))
                {
                    string? found = Directory.GetFiles(dir, exeFileName, SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(found)) return found;
                }
            }

            return null;
        }

        private static bool IsPortableAppInstalled(AppItem app) =>
            FindInstalledPortableExecutable(app) != null;

        private static async Task<PackageOperationResult> InstallDirectPortableAsync(AppItem app)
        {
            string? url = ResolveDirectUrl(app);
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                return new PackageOperationResult
                {
                    App = app,
                    PackageManager = PackageManagerKind.DirectPortable,
                    Status = PackageOperationStatus.Failed,
                    Message = "Invalid direct download URL."
                };
            }

            string installDir = GetWritablePortableInstallDir(app);
            string tempZipPath = Path.Combine(Path.GetTempPath(), $"HyperLis_{GetPortableFolderName(app)}_{Guid.NewGuid():N}.zip");

            try
            {
                using (var response = await PortableHttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();
                    await using var fs = new FileStream(tempZipPath, FileMode.Create, FileAccess.Write, FileShare.None);
                    await response.Content.CopyToAsync(fs);
                }

                StopProcessesInDirectory(installDir);
                Directory.CreateDirectory(installDir);

                ExtractZipSafely(tempZipPath, installDir);

                string? exePath = FindInstalledPortableExecutable(app);
                if (string.IsNullOrEmpty(exePath))
                {
                    string? anyExe = Directory.GetFiles(installDir, "*.exe", SearchOption.AllDirectories).FirstOrDefault();
                    if (string.IsNullOrEmpty(anyExe))
                    {
                        return new PackageOperationResult
                        {
                            App = app,
                            PackageManager = PackageManagerKind.DirectPortable,
                            Status = PackageOperationStatus.Failed,
                            Message = "Extracted archive does not contain an executable file."
                        };
                    }
                    exePath = anyExe;
                }

                string shortcutName = GetPortableFolderName(app);
                CreatePortableShortcuts(shortcutName, exePath, app.Description ?? shortcutName);

                return new PackageOperationResult
                {
                    App = app,
                    PackageManager = PackageManagerKind.DirectPortable,
                    Status = PackageOperationStatus.Succeeded,
                    DetectedInstalledState = true,
                    Message = $"Installed portable app to {installDir}"
                };
            }
            catch (Exception ex)
            {
                Logger.LogCrash(ex, nameof(DownloadHelper) + ".InstallDirectPortableAsync");
                return new PackageOperationResult
                {
                    App = app,
                    PackageManager = PackageManagerKind.DirectPortable,
                    Status = PackageOperationStatus.Failed,
                    Message = ex.Message
                };
            }
            finally
            {
                try { if (File.Exists(tempZipPath)) File.Delete(tempZipPath); } catch { }
            }
        }

        private static async Task<PackageOperationResult> UninstallDirectPortableAsync(AppItem app)
        {
            try
            {
                bool removedAny = false;
                string shortcutName = GetPortableFolderName(app);

                foreach (string dir in GetPortableInstallCandidates(app))
                {
                    if (!Directory.Exists(dir)) continue;

                    StopProcessesInDirectory(dir);
                    Directory.Delete(dir, recursive: true);
                    removedAny = true;
                }

                RemovePortableShortcuts(shortcutName);

                if (!removedAny && !string.IsNullOrWhiteSpace(app.WingetId))
                {
                    string cmd = BuildPackageCommand(app, PackageManagerKind.Winget, CommandKind.Uninstall);
                    var execution = await Utilities.RunCommandMonitoredAsync(cmd, CommandKind.Uninstall, UninstallTimeoutMs, captureOutput: false, windowStyle: ProcessWindowStyle.Minimized);
                    return new PackageOperationResult
                    {
                        App = app,
                        PackageManager = PackageManagerKind.Winget,
                        Execution = execution,
                        Status = MapCommandResultStatus(execution, CommandKind.Uninstall),
                        Message = BuildOperationMessage(execution)
                    };
                }

                return new PackageOperationResult
                {
                    App = app,
                    PackageManager = PackageManagerKind.DirectPortable,
                    Status = PackageOperationStatus.Succeeded,
                    DetectedInstalledState = false,
                    Message = removedAny ? "Uninstalled portable app cleanly." : "Portable app was not present."
                };
            }
            catch (Exception ex)
            {
                Logger.LogCrash(ex, nameof(DownloadHelper) + ".UninstallDirectPortableAsync");
                return new PackageOperationResult
                {
                    App = app,
                    PackageManager = PackageManagerKind.DirectPortable,
                    Status = PackageOperationStatus.Failed,
                    Message = ex.Message
                };
            }
        }

        private static void ExtractZipSafely(string zipPath, string destinationDir)
        {
            string fullDestRoot = Path.GetFullPath(destinationDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using var archive = ZipFile.OpenRead(zipPath);

            foreach (var entry in archive.Entries)
            {
                string destPath = Path.GetFullPath(Path.Combine(destinationDir, entry.FullName));
                if (!destPath.StartsWith(fullDestRoot, StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException($"Blocked unsafe archive entry path: {entry.FullName}");
                }

                if (string.IsNullOrEmpty(entry.Name))
                {
                    Directory.CreateDirectory(destPath);
                    continue;
                }

                string? parent = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                entry.ExtractToFile(destPath, overwrite: true);
            }
        }

        private static void StopProcessesInDirectory(string directory)
        {
            if (!Directory.Exists(directory)) return;

            var exeNames = Directory.GetFiles(directory, "*.exe", SearchOption.AllDirectories)
                .Select(Path.GetFileNameWithoutExtension)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string fullDirPrefix = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            foreach (string procName in exeNames)
            {
                foreach (var proc in Process.GetProcessesByName(procName!))
                {
                    try
                    {
                        string? procPath = proc.MainModule?.FileName;
                        if (!string.IsNullOrEmpty(procPath) &&
                            !Path.GetFullPath(procPath).StartsWith(fullDirPrefix, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (proc.CloseMainWindow()) proc.WaitForExit(1500);
                        if (!proc.HasExited) proc.Kill(entireProcessTree: true);
                        proc.WaitForExit(2000);
                    }
                    catch { }
                    finally
                    {
                        proc.Dispose();
                    }
                }
            }
        }

        private static void CreatePortableShortcuts(string shortcutName, string targetExePath, string description)
        {
            foreach (string folder in GetShortcutTargetDirectories(forRemoval: false))
            {
                string lnkPath = Path.Combine(folder, $"{shortcutName}.lnk");
                CreateWindowsShortcut(lnkPath, targetExePath, Path.GetDirectoryName(targetExePath) ?? "", description);
            }
        }

        private static void RemovePortableShortcuts(string shortcutName)
        {
            foreach (string folder in GetShortcutTargetDirectories(forRemoval: true))
            {
                string lnkPath = Path.Combine(folder, $"{shortcutName}.lnk");
                try { if (File.Exists(lnkPath)) File.Delete(lnkPath); } catch { }
            }
        }

        private static IEnumerable<string> GetShortcutTargetDirectories(bool forRemoval)
        {
            var pairs = new[]
            {
                (Preferred: Environment.SpecialFolder.CommonDesktopDirectory, Fallback: Environment.SpecialFolder.DesktopDirectory),
                (Preferred: Environment.SpecialFolder.CommonPrograms, Fallback: Environment.SpecialFolder.Programs)
            };

            foreach (var pair in pairs)
            {
                string prefPath = Environment.GetFolderPath(pair.Preferred);
                string fbPath = Environment.GetFolderPath(pair.Fallback);

                if (forRemoval)
                {
                    if (!string.IsNullOrWhiteSpace(prefPath)) yield return prefPath;
                    if (!string.IsNullOrWhiteSpace(fbPath) && !string.Equals(fbPath, prefPath, StringComparison.OrdinalIgnoreCase))
                        yield return fbPath;
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(prefPath) && CanWriteToDirectory(prefPath))
                        yield return prefPath;
                    else if (!string.IsNullOrWhiteSpace(fbPath))
                        yield return fbPath;
                }
            }
        }

        private static void CreateWindowsShortcut(string lnkPath, string targetPath, string workingDirectory, string description)
        {
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            object? shell = null;
            object? shortcut = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                if (shell == null) return;
                dynamic dynShell = shell;
                shortcut = dynShell.CreateShortcut(lnkPath);
                dynamic dynShortcut = shortcut;
                dynShortcut.TargetPath = targetPath;
                dynShortcut.WorkingDirectory = workingDirectory;
                dynShortcut.Description = description;
                dynShortcut.IconLocation = targetPath + ",0";
                dynShortcut.Save();
            }
            catch (Exception ex)
            {
                Logger.LogCrash(ex, nameof(DownloadHelper) + ".CreateWindowsShortcut");
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
                if (shell != null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
            }
        }

        #endregion

        private static bool IsChocolateyAppInstalled(AppItem app, HashSet<string> installedChoco)
        {
            if (string.IsNullOrWhiteSpace(app.ChocoId) || app.ChocoId.Equals("na", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return GetChocolateyPackageAliases(app.ChocoId).Any(installedChoco.Contains);
        }

        private static IEnumerable<string> GetChocolateyPackageAliases(string? chocoId)
        {
            string baseId = SanitizePackageId(chocoId);
            if (string.IsNullOrWhiteSpace(baseId))
            {
                return Enumerable.Empty<string>();
            }

            if (baseId.EndsWith(".install", StringComparison.OrdinalIgnoreCase) ||
                baseId.EndsWith(".portable", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { baseId };
            }

            return new[]
            {
                baseId,
                baseId + ".install",
                baseId + ".portable"
            };
        }

        private static bool OutputIndicatesWingetPackagePresent(string output, string? wingetId)
        {
            if (string.IsNullOrWhiteSpace(output) || string.IsNullOrWhiteSpace(wingetId))
            {
                return false;
            }

            if (output.IndexOf("No installed package found", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            using var reader = new StringReader(output);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.IndexOf(wingetId, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool OutputIndicatesChocolateyPackagePresent(string output, string? chocoId)
        {
            if (string.IsNullOrWhiteSpace(output) || string.IsNullOrWhiteSpace(chocoId))
            {
                return false;
            }

            var aliases = GetChocolateyPackageAliases(chocoId);
            using var reader = new StringReader(output);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                foreach (string alias in aliases)
                {
                    if (line.StartsWith(alias + "|", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsWingetApp(AppItem app)
        {
            return (string.IsNullOrEmpty(app.ChocoId) || app.ChocoId.Equals("na", StringComparison.OrdinalIgnoreCase))
                   && !string.IsNullOrEmpty(app.WingetId);
        }

        private static bool IsMsStoreApp(AppItem app)
        {
            return !string.IsNullOrEmpty(app.WingetId) && !app.WingetId.Contains('.');
        }

        private static string SanitizePackageId(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace("\"", string.Empty).Trim();
        }

        private static string EscapePowerShellValue(string value)
        {
            return value.Replace("'", "''");
        }

        public static async Task UpdateAll()
        {
            string cmdChoco = $"{GetChocoCommand()} upgrade all -y";
            string exePath = WingetPath == "winget" ? "winget" : $"\"{WingetPath}\"";
            string cmdWinget = $"{exePath} upgrade --all --silent --accept-source-agreements --accept-package-agreements";
            if (WingetPath != "winget") cmdWinget = $"\"{cmdWinget}\"";

            var chocoResult = await Utilities.RunCommandMonitoredAsync(cmdChoco, CommandKind.Install, InstallTimeoutMs, captureOutput: false, windowStyle: ProcessWindowStyle.Minimized);
            Logger.LogInfo("DOWNLOAD", $"UpdateAll Chocolatey completed with exit code {chocoResult.ExitCode}.");

            var wingetResult = await Utilities.RunCommandMonitoredAsync(cmdWinget, CommandKind.Install, InstallTimeoutMs, captureOutput: false, windowStyle: ProcessWindowStyle.Minimized);
            Logger.LogInfo("DOWNLOAD", $"UpdateAll Winget completed with exit code {wingetResult.ExitCode}.");
        }

        public static async Task<bool> IsChocoInstalled()
        {
            if (File.Exists(@"C:\ProgramData\chocolatey\bin\choco.exe")) return true;

            var result = await Utilities.RunCommandAsync("choco -v", true);
            string version = result.Output;
            return !string.IsNullOrWhiteSpace(version) && !version.ToLower().Contains("not recognized");
        }

        public static async Task InstallChoco()
        {
             string installCmd = @"powershell -NoProfile -ExecutionPolicy Bypass -Command ""Set-ExecutionPolicy Bypass -Scope Process -Force; [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor 3072; iex ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))""";
             await Utilities.RunCommandAsync(installCmd);
        }

        public static string WingetPath { get; private set; } = "winget";

        public static async Task<bool> DetermineWingetPathAsync()
        {
            try
            {
                var result = await Utilities.RunCommandAsync("winget -v", true);
                string output = result.Output?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(output) && !output.ToLower().Contains("not recognized") && !output.ToLower().Contains("is not recognized"))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(output, @"(\d+)\.(\d+)");
                    if (match.Success)
                    {
                        int major = int.Parse(match.Groups[1].Value);
                        int minor = int.Parse(match.Groups[2].Value);
                        if (major > 1 || (major == 1 && minor >= 6))
                        {
                            WingetPath = "winget";
                            return true;
                        }
                    }
                }
            }
            catch { }

            string portablePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "winget-cli", "winget.exe");
            if (File.Exists(portablePath))
            {
                WingetPath = portablePath;
                return false;
            }

            WingetPath = "winget";
            return true;
        }

        public static async Task InstallWinget()
        {
            string scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "winget-install.ps1");
            if (!File.Exists(scriptPath))
            {
                Logger.LogInfo("DOWNLOAD", $"Winget install script not found at: {scriptPath}");
                return;
            }

            string installCmd = $"powershell -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"";
            await Utilities.RunCommandAsync(installCmd);
        }
    }
}

