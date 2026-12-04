using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using Schneegans.Unattend;

namespace HyperLisUI.Services
{
    public class UnattendOptions
    {
        // 1. Ngôn ngữ & khu vực (Dynamic Data)
        public string DisplayLanguage { get; set; } = "en-US";
        public string RegionLocale { get; set; } = "vi-VN";
        public string KeyboardId { get; set; } = "00000409";
        public string TimeZoneId { get; set; } = "SE Asia Standard Time";
        public string GeoLocationId { get; set; } = "251"; // Vietnam
        public bool ChooseLanguageAtSetup { get; set; } = false;

        // Cấu hình ngôn ngữ thứ 2 & 3
        public bool EnableSecondLanguage { get; set; } = false;
        public string? SecondRegionLocale { get; set; }
        public string? SecondKeyboardId { get; set; }

        public bool EnableThirdLanguage { get; set; } = false;
        public string? ThirdRegionLocale { get; set; }
        public string? ThirdKeyboardId { get; set; }

        // 2. Thiết lập cài đặt OOBE & Bypass
        public bool SkipPrivacy { get; set; } = true;
        public bool SkipEula { get; set; } = false;
        public bool SkipOnline { get; set; } = true;
        public bool DisableReservedStorage { get; set; } = false;
        public bool BypassRequirementsCheck { get; set; } = true;
        public bool PreventDeviceEncryption { get; set; } = true;
        public bool DisableWindowsUpdate { get; set; } = false;

        // 3. Tinh chỉnh Windows 11 (Tweaks)
        public bool ClassicContextMenu { get; set; } = false;
        public bool LeftTaskbar { get; set; } = false;
        public TaskbarSearchMode TaskbarSearch { get; set; } = TaskbarSearchMode.Box;
        public bool ShowFileExtensions { get; set; } = true;
        public bool ShowHiddenFiles { get; set; } = false;
        public bool DisableBingResults { get; set; } = false;
        public bool ShowEndTask { get; set; } = false;
        public bool EnableLongPaths { get; set; } = false;
        public bool EnableRemoteDesktop { get; set; } = false;
        public bool DisableUac { get; set; } = false;
        public bool DisableSmartScreen { get; set; } = false;
        public bool DisableWidgets { get; set; } = false;
        public bool DisableFastStartup { get; set; } = false;
        public bool TurnOffSystemSounds { get; set; } = false;

        // 4. Tên máy & tài khoản
        public string ComputerNameMode { get; set; } = "Random"; // "Random", "Custom", "Setup"
        public string CustomComputerName { get; set; } = "HYPERLIS-PC";
        public List<UnattendAccountModel> LocalAccounts { get; set; } = new();
        public bool AutoLogon { get; set; } = true;
        public bool ObscurePasswords { get; set; } = false;

        // 5. Giao diện & biểu tượng Desktop
        public string VisualMode { get; set; } = "Default"; // "Default", "Appearance", "Performance", "Custom"
        public Dictionary<string, bool> CustomVisualEffects { get; set; } = new();
        public bool ShowThisPC { get; set; } = true;
        public bool ShowRecycleBin { get; set; } = true;
        public bool ShowNetwork { get; set; } = false;
        public bool ShowControlPanel { get; set; } = false;
        public bool ShowUserFiles { get; set; } = false;
        public bool DeleteEdgeShortcut { get; set; } = false;

        // 6. Wi-Fi & mạng
        public string WifiMode { get; set; } = "Interactive"; // "Interactive", "Skip", "Preset"
        public string WifiSsid { get; set; } = string.Empty;
        public string WifiPassword { get; set; } = string.Empty;
        public string WifiAuth { get; set; } = "WPA2-Personal"; // "WPA2-Personal", "WPA3-Personal", "Open"
        public bool WifiHidden { get; set; } = false;

        // 7. Bloatware (59 app)
        public List<string> SelectedBloatwareAppNames { get; set; } = new();
    }

    public class UnattendAccountModel
    {
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Group { get; set; } = "Administrators"; // "Administrators", "Users"
    }

    public class UnattendBuilderService
    {
        private readonly UnattendGenerator _generator;

        public UnattendGenerator Generator => _generator;

        public UnattendBuilderService()
        {
            _generator = new UnattendGenerator();
        }

        public Configuration BuildConfig(UnattendOptions options)
        {
            // 1. Language Settings
            ILanguageSettings langSettings;
            if (options.ChooseLanguageAtSetup)
            {
                langSettings = new InteractiveLanguageSettings();
            }
            else
            {
                ImageLanguage imageLang;
                try
                {
                    imageLang = _generator.Lookup<ImageLanguage>(options.DisplayLanguage);
                }
                catch
                {
                    imageLang = _generator.Lookup<ImageLanguage>("en-US");
                }

                UserLocale userLocale;
                try
                {
                    userLocale = _generator.Lookup<UserLocale>(options.RegionLocale);
                }
                catch
                {
                    userLocale = _generator.Lookup<UserLocale>("vi-VN");
                }

                KeyboardIdentifier keyboard;
                try
                {
                    keyboard = _generator.Lookup<KeyboardIdentifier>(options.KeyboardId);
                }
                catch
                {
                    keyboard = _generator.Lookup<KeyboardIdentifier>("00000409");
                }

                GeoLocation geoLocation;
                try
                {
                    geoLocation = !string.IsNullOrEmpty(options.GeoLocationId)
                        ? _generator.Lookup<GeoLocation>(options.GeoLocationId)
                        : (userLocale.GeoLocation ?? _generator.Lookup<GeoLocation>("251"));
                }
                catch
                {
                    geoLocation = userLocale.GeoLocation ?? _generator.Lookup<GeoLocation>("251");
                }

                LocaleAndKeyboard? localeAndKeyboard2 = null;
                if (options.EnableSecondLanguage && !string.IsNullOrEmpty(options.SecondRegionLocale) && !string.IsNullOrEmpty(options.SecondKeyboardId))
                {
                    try
                    {
                        var loc2 = _generator.Lookup<UserLocale>(options.SecondRegionLocale);
                        var kbd2 = _generator.Lookup<KeyboardIdentifier>(options.SecondKeyboardId);
                        localeAndKeyboard2 = new LocaleAndKeyboard(loc2, kbd2);
                    }
                    catch { }
                }

                LocaleAndKeyboard? localeAndKeyboard3 = null;
                if (options.EnableThirdLanguage && !string.IsNullOrEmpty(options.ThirdRegionLocale) && !string.IsNullOrEmpty(options.ThirdKeyboardId))
                {
                    try
                    {
                        var loc3 = _generator.Lookup<UserLocale>(options.ThirdRegionLocale);
                        var kbd3 = _generator.Lookup<KeyboardIdentifier>(options.ThirdKeyboardId);
                        localeAndKeyboard3 = new LocaleAndKeyboard(loc3, kbd3);
                    }
                    catch { }
                }

                langSettings = new UnattendedLanguageSettings(
                    ImageLanguage: imageLang,
                    LocaleAndKeyboard: new LocaleAndKeyboard(userLocale, keyboard),
                    LocaleAndKeyboard2: localeAndKeyboard2,
                    LocaleAndKeyboard3: localeAndKeyboard3,
                    GeoLocation: geoLocation
                );
            }

            // 2. Account Settings
            IAccountSettings accountSettings;
            var validAccounts = options.LocalAccounts
                .Where(a => !string.IsNullOrWhiteSpace(a.Username))
                .ToList();

            if (validAccounts.Count > 0)
            {
                // Ensure at least one administrator exists
                bool hasAdmin = validAccounts.Any(a => a.Group.Equals("Administrators", StringComparison.OrdinalIgnoreCase));
                if (!hasAdmin)
                {
                    validAccounts[0].Group = "Administrators";
                }

                var accountsList = new List<Account>();
                foreach (var a in validAccounts)
                {
                    string safeUsername = SanitizeUsername(a.Username);
                    string group = a.Group.Equals("Users", StringComparison.OrdinalIgnoreCase)
                        ? Constants.UsersGroup
                        : Constants.AdministratorsGroup;

                    accountsList.Add(new Account(
                        name: safeUsername,
                        displayName: a.DisplayName ?? safeUsername,
                        password: a.Password ?? string.Empty,
                        group: group
                    ));
                }

                IAutoLogonSettings autoLogon = options.AutoLogon
                    ? new OwnAutoLogonSettings()
                    : new NoneAutoLogonSettings();

                accountSettings = new UnattendedAccountSettings(
                    accounts: accountsList.ToImmutableList(),
                    autoLogonSettings: autoLogon,
                    obscurePasswords: options.ObscurePasswords
                );
            }
            else
            {
                accountSettings = new InteractiveLocalAccountSettings();
            }

            // 3. Computer Name
            IComputerNameSettings compSettings;
            if (options.ComputerNameMode == "Custom" && !string.IsNullOrWhiteSpace(options.CustomComputerName))
            {
                string safeName = SanitizeComputerName(options.CustomComputerName);
                compSettings = new CustomComputerNameSettings(safeName);
            }
            else if (options.ComputerNameMode == "Setup")
            {
                compSettings = new PromptComputerNameSettings();
            }
            else
            {
                compSettings = new RandomComputerNameSettings();
            }

            // 4. TimeZone Settings
            ITimeZoneSettings timeZoneSettings;
            try
            {
                var tz = _generator.Lookup<TimeOffset>(options.TimeZoneId);
                timeZoneSettings = new ExplicitTimeZoneSettings(tz);
            }
            catch
            {
                try
                {
                    var tzFallback = _generator.Lookup<TimeOffset>("SE Asia Standard Time");
                    timeZoneSettings = new ExplicitTimeZoneSettings(tzFallback);
                }
                catch
                {
                    timeZoneSettings = new ImplicitTimeZoneSettings();
                }
            }

            // 5. Wi-Fi Settings
            IWifiSettings wifiSettings;
            if (options.WifiMode == "Preset" && !string.IsNullOrWhiteSpace(options.WifiSsid))
            {
                WifiAuthentications auth = options.WifiAuth switch
                {
                    "WPA3-Personal" => WifiAuthentications.WPA3SAE,
                    "Open" => WifiAuthentications.Open,
                    _ => WifiAuthentications.WPA2PSK
                };

                wifiSettings = new ParameterizedWifiSettings(
                    Name: options.WifiSsid.Trim(),
                    Password: options.WifiPassword ?? string.Empty,
                    ConnectAutomatically: true,
                    Authentication: auth,
                    NonBroadcast: options.WifiHidden
                );
            }
            else if (options.WifiMode == "Skip")
            {
                wifiSettings = new SkipWifiSettings();
            }
            else
            {
                wifiSettings = new InteractiveWifiSettings();
            }

            // 6. Effects
            IEffects effects;
            if (options.VisualMode == "Appearance")
            {
                effects = new BestAppearanceEffects();
            }
            else if (options.VisualMode == "Performance")
            {
                effects = new BestPerformanceEffects();
            }
            else if (options.VisualMode == "Custom")
            {
                var customMap = ImmutableDictionary.CreateBuilder<Effect, bool>();
                foreach (Effect fx in Enum.GetValues<Effect>())
                {
                    bool enabled = options.CustomVisualEffects.TryGetValue(fx.ToString(), out bool val) ? val : true;
                    customMap.Add(fx, enabled);
                }
                effects = new CustomEffects(customMap.ToImmutable());
            }
            else
            {
                effects = new DefaultEffects();
            }

            // 7. Desktop Icons
            IDesktopIconSettings desktopIcons;
            try
            {
                var iconMap = new Dictionary<DesktopIcon, bool>();
                if (_generator.DesktopIcons.TryGetValue("ThisPC", out var thisPc))
                    iconMap[thisPc] = options.ShowThisPC;
                if (_generator.DesktopIcons.TryGetValue("RecycleBin", out var recycleBin))
                    iconMap[recycleBin] = options.ShowRecycleBin;
                if (_generator.DesktopIcons.TryGetValue("Network", out var network))
                    iconMap[network] = options.ShowNetwork;
                if (_generator.DesktopIcons.TryGetValue("ControlPanel", out var controlPanel))
                    iconMap[controlPanel] = options.ShowControlPanel;
                if (_generator.DesktopIcons.TryGetValue("UserFiles", out var userFiles))
                    iconMap[userFiles] = options.ShowUserFiles;

                desktopIcons = new CustomDesktopIconSettings(iconMap);
            }
            catch
            {
                desktopIcons = new DefaultDesktopIconSettings();
            }

            // 8. Bloatware
            var bloatwareList = new List<Bloatware>();
            if (options.SelectedBloatwareAppNames != null && options.SelectedBloatwareAppNames.Count > 0)
            {
                foreach (var appName in options.SelectedBloatwareAppNames)
                {
                    var match = _generator.Bloatwares.Values.FirstOrDefault(b =>
                        b.DisplayName.Equals(appName, StringComparison.OrdinalIgnoreCase) ||
                        b.Id.Equals($"Remove{appName.Replace(" ", "")}", StringComparison.OrdinalIgnoreCase) ||
                        b.Id.Equals(appName, StringComparison.OrdinalIgnoreCase));
                    if (match != null)
                    {
                        bloatwareList.Add(match);
                    }
                }
            }

            // 9. Scripts (e.g. Disable Reserved Storage)
            var scripts = new List<Script>();
            if (options.DisableReservedStorage)
            {
                scripts.Add(new Script("DISM.exe /Online /Set-ReservedStorageState /State:Disabled", ScriptPhase.System, ScriptType.Cmd));
            }
            var scriptSettings = new ScriptSettings(Scripts: scripts, RestartExplorer: false);

            // Hide files mode
            HideModes hideFilesMode = options.ShowHiddenFiles ? HideModes.HiddenSystem : HideModes.Hidden;

            // Assemble complete Configuration
            var config = Configuration.Default with
            {
                LanguageSettings = langSettings,
                AccountSettings = accountSettings,
                ComputerNameSettings = compSettings,
                TimeZoneSettings = timeZoneSettings,
                WifiSettings = wifiSettings,
                Effects = effects,
                DesktopIcons = desktopIcons,
                Bloatwares = bloatwareList.ToImmutableList(),
                ExpressSettings = options.SkipPrivacy ? ExpressSettingsMode.DisableAll : ExpressSettingsMode.Interactive,
                BypassNetworkCheck = options.SkipOnline,
                PreventDeviceEncryption = options.PreventDeviceEncryption,
                DeleteEdgeDesktopIcon = options.DeleteEdgeShortcut,

                // Windows 11 Tweaks
                ClassicContextMenu = options.ClassicContextMenu,
                LeftTaskbar = options.LeftTaskbar,
                TaskbarSearch = options.TaskbarSearch,
                ShowFileExtensions = options.ShowFileExtensions,
                HideFiles = hideFilesMode,
                DisableBingResults = options.DisableBingResults,
                ShowEndTask = options.ShowEndTask,
                EnableLongPaths = options.EnableLongPaths,
                EnableRemoteDesktop = options.EnableRemoteDesktop,
                DisableUac = options.DisableUac,
                DisableSmartScreen = options.DisableSmartScreen,
                DisableWidgets = options.DisableWidgets,
                DisableFastStartup = options.DisableFastStartup,
                TurnOffSystemSounds = options.TurnOffSystemSounds,
                DisableWindowsUpdate = options.DisableWindowsUpdate,

                PESettings = new DefaultPESettings(
                    EditionSettings: new InteractiveEditionSettings(),
                    BypassRequirementsCheck: options.BypassRequirementsCheck,
                    UseConfigurationSet: false
                ),
                ScriptSettings = scriptSettings
            };

            return config;
        }

        public async Task<string> GenerateXmlFileAsync(UnattendOptions options, string? targetPath = null)
        {
            return await Task.Run(() =>
            {
                var config = BuildConfig(options);
                XmlDocument xml = _generator.GenerateXml(config);
                byte[] bytes = UnattendGenerator.Serialize(xml);

                string filePath = targetPath ?? Path.Combine(Path.GetTempPath(), "autounattend.xml");
                string? dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllBytes(filePath, bytes);
                return filePath;
            });
        }

        private static string SanitizeComputerName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "HYPERLIS-PC";
            string clean = Regex.Replace(name.Trim(), @"[^\w\-]", "");
            if (clean.Length > 15) clean = clean.Substring(0, 15);
            if (clean.All(char.IsDigit) || string.IsNullOrWhiteSpace(clean))
            {
                clean = "PC-" + clean;
                if (clean.Length > 15) clean = clean.Substring(0, 15);
            }
            return clean;
        }

        private static string SanitizeUsername(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "User";
            string clean = Regex.Replace(name.Trim(), @"[/\\\[\]:;|=,+*?<>""]", "");
            clean = clean.TrimEnd('.');
            if (clean.Length > 20) clean = clean.Substring(0, 20);
            return string.IsNullOrWhiteSpace(clean) ? "User" : clean;
        }
    }
}
