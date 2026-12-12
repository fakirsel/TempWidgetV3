using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.KernelDriver;
using Microsoft.Win32;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace TempWidgetV3
{
    public partial class MainWindow : Window
    {
        private const int GwlExStyle = -20;
        private const int WsExTransparent = 0x00000020;
        private const int WsExToolWindow = 0x00000080;
        private const double ContentOpacityBoost = 0.30;
        private const double TwoDigitFontSize = 20.0;
        private const double ThreeDigitFontSize = 16.5;
        private const string StartupTaskName = "TempWidgetV3";

        private sealed record ColorThemeDefinition(string Key, string CpuHex, string GpuHex);

        private static readonly ColorThemeDefinition[] ColorThemes =
        [
            new("OrangeGreen", "#FF9F43", "#3DDC97"),
            new("BlueOrange", "#38BDF8", "#FB923C"),
            new("GreenCoral", "#4ADE80", "#FB7185"),
            new("GoldBlue", "#FACC15", "#38BDF8"),
            new("BluePurple", "#42B8FF", "#B18AFF")
        ];

        private readonly object hardwareLock = new();
        private readonly CancellationTokenSource pollCts = new();
        private readonly WidgetSettings settings;
        private readonly Task pollTask;

        private Computer computer;
        private Forms.NotifyIcon? trayIcon;
        private Action? refreshTrayTexts;
        private AppStrings strings = AppStrings.FromSetting("Auto");
        private string currentLanguageSetting = "Auto";
        private double normalOpacity = 0.45;
        private bool hoverEnabled = true;
        private bool clickThrough;
        private string currentThemeKey = "OrangeGreen";
        private bool isContextMenuOpen;
        private volatile bool isClosing;

        public MainWindow()
        {
            InitializeComponent();

            settings = WidgetSettings.Load();
            ApplyLoadedSettings();
            InitializeTrayIcon();
            ApplyLanguage(settings.Language, save: false);

            computer = CreateAndOpenComputer();

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
            Loaded += MainWindow_Loaded;
            pollTask = Task.Run(() => PollTemperaturesLoopAsync(pollCts.Token));
        }

        private static Computer CreateAndOpenComputer()
        {
            HardwareDriver.Kind = HardwareDriverKind.PawnIo;

            var comp = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true
            };

            try
            {
                comp.Open();
            }
            catch
            {
                // Sürücü açılamazsa widget çökmeden "--" gösterir.
            }

            return comp;
        }

        private void ReopenHardware()
        {
            lock (hardwareLock)
            {
                if (isClosing)
                    return;

                try
                {
                    computer.Close();
                }
                catch
                {
                    // Kapatma hatasını yoksay.
                }

                computer = CreateAndOpenComputer();
            }
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await CheckAndPromptPawnIoAsync();
            }
            catch
            {
                // Kontrol sırasında beklenmedik hata olursa widget çalışmaya devam etsin.
            }
        }

        private async Task CheckAndPromptPawnIoAsync()
        {
            if (settings.SuppressPawnIoPrompt)
                return;

            if (await IsPawnIoInstalledAsync())
                return;

            if (isClosing)
                return;

            var answer = MessageBox.Show(
                this,
                strings.PawnIoPromptMessage,
                strings.PawnIoPromptTitle,
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Information);

            if (answer == MessageBoxResult.Cancel)
            {
                settings.SuppressPawnIoPrompt = true;
                SaveSettings();
                return;
            }

            if (answer != MessageBoxResult.Yes)
                return;

            bool installed = await TryInstallPawnIoViaWingetAsync();

            if (isClosing)
                return;

            if (installed)
            {
                await Task.Run(() =>
                {
                    ReopenHardware();
                    ReadAndDispatchTemperatures(pollCts.Token);
                });

                MessageBox.Show(
                    this,
                    strings.PawnIoInstalledMessage,
                    strings.PawnIoInstalledTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                var openSite = MessageBox.Show(
                    this,
                    strings.PawnIoManualMessage,
                    strings.PawnIoManualTitle,
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (openSite == MessageBoxResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("https://pawnio.eu")
                        {
                            UseShellExecute = true
                        });
                    }
                    catch
                    {
                        // Tarayıcı açılamazsa sessizce geç.
                    }
                }
            }
        }

        private static async Task<bool> IsPawnIoInstalledAsync()
        {
            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "sc.exe",
                        Arguments = "query PawnIO",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };

                process.Start();
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                await Task.WhenAll(outputTask, errorTask);

                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private static async Task<bool> TryInstallPawnIoViaWingetAsync()
        {
            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "winget",
                        Arguments = "install --id namazso.PawnIO --accept-package-agreements --accept-source-agreements",
                        UseShellExecute = false,
                        CreateNoWindow = false
                    }
                };

                process.Start();
                await process.WaitForExitAsync();

                return await IsPawnIoInstalledAsync();
            }
            catch
            {
                return false;
            }
        }

        private static string GetCurrentWindowsUser()
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                if (!string.IsNullOrWhiteSpace(identity.Name))
                    return identity.Name;
            }
            catch
            {
                // WindowsIdentity okunamazsa ortam değişkenlerine dön.
            }

            return string.IsNullOrWhiteSpace(Environment.UserDomainName)
                ? Environment.UserName
                : $"{Environment.UserDomainName}\\{Environment.UserName}";
        }

        private static void SafeReleaseComObject(object? comObject)
        {
            if (comObject is not null && Marshal.IsComObject(comObject))
            {
                try
                {
                    Marshal.FinalReleaseComObject(comObject);
                }
                catch
                {
                    // COM serbest bırakma hatasını yoksay.
                }
            }
        }

        private static bool IsStartWithWindowsEnabled()
        {
            object? serviceObj = null;
            object? rootFolderObj = null;
            object? taskObj = null;

            try
            {
                var taskServiceType = Type.GetTypeFromProgID("Schedule.Service");
                if (taskServiceType is null)
                    return false;

                serviceObj = Activator.CreateInstance(taskServiceType);
                if (serviceObj is null)
                    return false;

                dynamic service = serviceObj;
                service.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                rootFolderObj = service.GetFolder("\\");
                dynamic rootFolder = rootFolderObj;
                taskObj = rootFolder.GetTask(StartupTaskName);
                return taskObj is not null;
            }
            catch
            {
                return false;
            }
            finally
            {
                SafeReleaseComObject(taskObj);
                SafeReleaseComObject(rootFolderObj);
                SafeReleaseComObject(serviceObj);
            }
        }

        private async Task<bool> SetStartWithWindowsAsync(bool enabled)
        {
            string taskDescription = strings.StartupTaskDescription;

            try
            {
                // COM çağrısını arka planda çalıştırarak arayüzün donmasını önler.
                bool success = await Task.Run(() => enabled
                    ? EnableStartWithWindows(taskDescription)
                    : DisableStartWithWindows());

                if (!success && !isClosing)
                {
                    MessageBox.Show(
                        this,
                        enabled ? strings.StartupEnableFailed : strings.StartupDisableFailed,
                        strings.StartupDialogTitle,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                return success;
            }
            catch
            {
                return false;
            }
        }

        private static bool EnableStartWithWindows(string taskDescription)
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                return false;

            object? serviceObj = null;
            object? rootFolderObj = null;
            object? taskDefObj = null;
            object? triggerObj = null;
            object? actionObj = null;

            try
            {
                var taskServiceType = Type.GetTypeFromProgID("Schedule.Service");
                if (taskServiceType is null)
                    return false;

                serviceObj = Activator.CreateInstance(taskServiceType);
                if (serviceObj is null)
                    return false;

                dynamic service = serviceObj;
                service.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                rootFolderObj = service.GetFolder("\\");
                dynamic rootFolder = rootFolderObj;

                taskDefObj = service.NewTask(0);
                dynamic taskDef = taskDefObj;

                string currentUser = GetCurrentWindowsUser();

                taskDef.RegistrationInfo.Description = taskDescription;
                taskDef.Principal.UserId = currentUser;
                taskDef.Principal.LogonType = 3; // TASK_LOGON_INTERACTIVE_TOKEN
                taskDef.Principal.RunLevel = 1;  // TASK_RUNLEVEL_HIGHEST

                taskDef.Settings.Enabled = true;
                taskDef.Settings.DisallowStartIfOnBatteries = false;
                taskDef.Settings.StopIfGoingOnBatteries = false;
                taskDef.Settings.ExecutionTimeLimit = "PT0S";
                taskDef.Settings.MultipleInstances = 2; // TASK_INSTANCES_IGNORE_NEW

                triggerObj = taskDef.Triggers.Create(9); // TASK_TRIGGER_LOGON
                dynamic trigger = triggerObj;
                trigger.UserId = currentUser;
                trigger.Delay = "PT5S";

                actionObj = taskDef.Actions.Create(0); // TASK_ACTION_EXEC
                dynamic action = actionObj;
                action.Path = exePath;
                action.WorkingDirectory = System.IO.Path.GetDirectoryName(exePath) ?? string.Empty;

                rootFolder.RegisterTaskDefinition(
                    StartupTaskName,
                    taskDef,
                    6, // TASK_CREATE_OR_UPDATE
                    currentUser,
                    null,
                    3, // TASK_LOGON_INTERACTIVE_TOKEN
                    null);

                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                SafeReleaseComObject(actionObj);
                SafeReleaseComObject(triggerObj);
                SafeReleaseComObject(taskDefObj);
                SafeReleaseComObject(rootFolderObj);
                SafeReleaseComObject(serviceObj);
            }
        }

        private static bool DisableStartWithWindows()
        {
            object? serviceObj = null;
            object? rootFolderObj = null;

            try
            {
                var taskServiceType = Type.GetTypeFromProgID("Schedule.Service");
                if (taskServiceType is null)
                    return false;

                serviceObj = Activator.CreateInstance(taskServiceType);
                if (serviceObj is null)
                    return false;

                dynamic service = serviceObj;
                service.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                rootFolderObj = service.GetFolder("\\");
                dynamic rootFolder = rootFolderObj;
                rootFolder.DeleteTask(StartupTaskName, 0);
                return true;
            }
            catch
            {
                return !IsStartWithWindowsEnabled();
            }
            finally
            {
                SafeReleaseComObject(rootFolderObj);
                SafeReleaseComObject(serviceObj);
            }
        }

        private void ApplyLoadedSettings()
        {
            currentLanguageSetting = AppStrings.NormalizeLanguageSetting(settings.Language);
            strings = AppStrings.FromSetting(currentLanguageSetting);

            Topmost = settings.Topmost;
            hoverEnabled = settings.HoverEnabled;
            normalOpacity = Math.Clamp(settings.NormalOpacity, 0.20, 1.0);
            clickThrough = settings.ClickThrough;

            if (settings.Left.HasValue && settings.Top.HasValue &&
                IsPositionOnScreen(settings.Left.Value, settings.Top.Value))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = settings.Left.Value;
                Top = settings.Top.Value;
            }
            else
            {
                ResetPosition(save: false);
            }

            ApplyColorTheme(settings.ColorTheme, save: false);
            AnimateLayersOpacity(fullBright: false, durationMs: 0);
        }

        private void ApplyLanguage(string? languageSetting, bool save = true)
        {
            currentLanguageSetting = AppStrings.NormalizeLanguageSetting(languageSetting);
            strings = AppStrings.FromSetting(currentLanguageSetting);

            ApplyWpfMenuLocalization();
            refreshTrayTexts?.Invoke();
            UpdateTrayTooltip();

            if (save)
                SaveSettings();
        }

        private void ApplyWpfMenuLocalization()
        {
            TopmostMenuItem.Header = strings.MenuTopmost;
            ClickThroughMenuItem.Header = strings.MenuClickThrough;
            StartWithWindowsMenuItem.Header = strings.MenuStartWithWindows;
            HoverMenuItem.Header = strings.MenuHover;
            OpacityMenuItem.Header = strings.MenuOpacity;
            ColorThemeMenuItem.Header = strings.MenuColorTheme;
            LanguageMenuItem.Header = strings.MenuLanguage;
            ResetPositionMenuItem.Header = strings.MenuResetPosition;
            DiagnosticsMenuItem.Header = strings.MenuDiagnostics;
            ExitMenuItem.Header = strings.MenuExit;

            foreach (var option in OpacityMenuItem.Items.OfType<MenuItem>())
            {
                if (double.TryParse(option.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                {
                    int bgPct = (int)Math.Round(val * 100);
                    int textPct = (int)Math.Round(Math.Min(1.0, val + ContentOpacityBoost) * 100);
                    option.Header = strings.FormatOpacityOption(bgPct, textPct);
                }
            }

            foreach (var option in ColorThemeMenuItem.Items.OfType<MenuItem>())
            {
                if (option.Tag is string key)
                    option.Header = strings.GetThemeLabel(key);
            }

            foreach (var option in LanguageMenuItem.Items.OfType<MenuItem>())
            {
                if (option.Tag is string langTag)
                {
                    option.Header = langTag switch
                    {
                        "Auto" => strings.MenuLanguageAuto,
                        "en" => strings.MenuLanguageEnglish,
                        "tr" => strings.MenuLanguageTurkish,
                        _ => option.Header
                    };
                }
            }
        }

        private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
        {
            if (isClosing)
                return;

            // Ekran çözünürlüğü veya monitör düzeni değiştiğinde widget dışarıda kalırsa görünür alana çek.
            Dispatcher.BeginInvoke(() =>
            {
                if (!isClosing && !IsPositionOnScreen(Left, Top))
                    ResetPosition(save: true);
            });
        }

        private static ColorThemeDefinition ResolveTheme(string? key)
        {
            return ColorThemes.FirstOrDefault(t =>
                t.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
                ?? ColorThemes[0];
        }

        private void ApplyColorTheme(string? themeKey, bool save = true)
        {
            var theme = ResolveTheme(themeKey);
            currentThemeKey = theme.Key;

            var cpuColor = (Color)ColorConverter.ConvertFromString(theme.CpuHex);
            var gpuColor = (Color)ColorConverter.ConvertFromString(theme.GpuHex);

            CpuTempText.Foreground = new SolidColorBrush(cpuColor);
            GpuTempText.Foreground = new SolidColorBrush(gpuColor);

            if (trayIcon is not null)
            {
                var oldIcon = trayIcon.Icon;
                trayIcon.Icon = CreateTrayIcon(theme.CpuHex, theme.GpuHex);
                oldIcon?.Dispose();
            }

            if (save)
                SaveSettings();
        }

        private bool IsPositionOnScreen(double left, double top)
        {
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            return left >= vLeft - 20 &&
                   top >= vTop - 20 &&
                   left + Width <= vRight + 20 &&
                   top + Height <= vBottom + 20;
        }

        private void ResetPosition(bool save = true)
        {
            var workArea = SystemParameters.WorkArea;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = workArea.Right - Width - 20;
            Top = workArea.Top + 20;

            if (save)
                SaveSettings();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ApplyWindowExtendedStyles();
        }

        private void ApplyWindowExtendedStyles()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
                return;

            int style = GetWindowLong(hwnd, GwlExStyle);
            style |= WsExToolWindow;

            if (clickThrough)
                style |= WsExTransparent;
            else
                style &= ~WsExTransparent;

            SetWindowLong(hwnd, GwlExStyle, style);
            UpdateTrayTooltip();
        }

        private async Task PollTemperaturesLoopAsync(CancellationToken token)
        {
            ReadAndDispatchTemperatures(token);

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            try
            {
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                {
                    ReadAndDispatchTemperatures(token);
                }
            }
            catch (OperationCanceledException)
            {
                // Kapanışta normal iptal.
            }
        }

        private void ReadAndDispatchTemperatures(CancellationToken token)
        {
            if (token.IsCancellationRequested || isClosing)
                return;

            float? cpuTemp = null;
            float? gpuTemp = null;

            lock (hardwareLock)
            {
                if (isClosing || token.IsCancellationRequested)
                    return;

                try
                {
                    foreach (var hardware in computer.Hardware)
                        UpdateHardware(hardware);

                    cpuTemp = SelectCpuSensor(computer.Hardware)?.Value;
                    gpuTemp = SelectGpuSensor(computer.Hardware)?.Value;
                }
                catch
                {
                    return;
                }
            }

            if (token.IsCancellationRequested || isClosing)
                return;

            Dispatcher.BeginInvoke(() =>
            {
                if (isClosing)
                    return;

                UpdateTempText(CpuTempText, cpuTemp);
                UpdateTempText(GpuTempText, gpuTemp);
            });
        }

        private static void UpdateTempText(TextBlock target, float? temp)
        {
            if (!temp.HasValue)
            {
                target.FontSize = TwoDigitFontSize;
                target.Text = "--";
                return;
            }

            int rounded = (int)Math.Round(temp.Value);
            // 100°C ve üzerindeki 3 haneli değerlerin çizgiyle çakışmaması için puntoyu küçült.
            target.FontSize = rounded >= 100 ? ThreeDigitFontSize : TwoDigitFontSize;
            target.Text = rounded.ToString(CultureInfo.InvariantCulture);
        }

        private static IEnumerable<ISensor> GetSensors(IHardware hardware)
        {
            foreach (var sensor in hardware.Sensors)
                yield return sensor;

            foreach (var sub in hardware.SubHardware)
            {
                foreach (var sensor in GetSensors(sub))
                    yield return sensor;
            }
        }

        private static void UpdateHardware(IHardware hardware)
        {
            hardware.Update();

            foreach (var sub in hardware.SubHardware)
                UpdateHardware(sub);
        }

        private static ISensor? SelectCpuSensor(IEnumerable<IHardware> hardwareList)
        {
            var sensors = hardwareList
                .Where(h => h.HardwareType == HardwareType.Cpu)
                .SelectMany(GetSensors)
                .Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue && s.Value.Value > 0f && s.Value.Value < 150f)
                .ToList();

            return sensors
                .OrderByDescending(s =>
                    s.Name.Contains("Tctl/Tdie", StringComparison.OrdinalIgnoreCase) ? 4 :
                    s.Name.Contains("Package", StringComparison.OrdinalIgnoreCase) ? 3 :
                    s.Name.Contains("Core Average", StringComparison.OrdinalIgnoreCase) ? 2 :
                    s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .FirstOrDefault();
        }

        private static ISensor? SelectGpuSensor(IEnumerable<IHardware> hardwareList)
        {
            // GPU önceliğini koruyarak her kartın kendi en iyi sensörünü sırayla ara (harici GPU dahili GPU'ya ezilmesin).
            var orderedGpus = hardwareList
                .Where(h =>
                    h.HardwareType == HardwareType.GpuNvidia ||
                    h.HardwareType == HardwareType.GpuAmd ||
                    h.HardwareType == HardwareType.GpuIntel)
                .OrderByDescending(h =>
                    h.HardwareType == HardwareType.GpuNvidia ? 3 :
                    h.HardwareType == HardwareType.GpuAmd ? 2 : 1);

            foreach (var gpu in orderedGpus)
            {
                var bestSensor = GetSensors(gpu)
                    .Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue && s.Value.Value > 0f && s.Value.Value < 150f)
                    .OrderByDescending(s =>
                        s.Name.Equals("GPU Core", StringComparison.OrdinalIgnoreCase) ? 4 :
                        s.Name.Contains("GPU Core", StringComparison.OrdinalIgnoreCase) ? 3 :
                        (s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase) &&
                         !s.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase)) ? 2 :
                        (!s.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase) &&
                         !s.Name.Contains("Memory", StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                    .FirstOrDefault();

                if (bestSensor is not null)
                    return bestSensor;
            }

            return null;
        }

        private void AnimateLayersOpacity(bool fullBright, int durationMs = 140)
        {
            double bgTarget = fullBright ? 1.0 : normalOpacity;
            double contentTarget = fullBright ? 1.0 : Math.Min(1.0, normalOpacity + ContentOpacityBoost);

            if (durationMs <= 0)
            {
                BackgroundLayer.BeginAnimation(OpacityProperty, null);
                ContentLayer.BeginAnimation(OpacityProperty, null);
                BackgroundLayer.Opacity = bgTarget;
                ContentLayer.Opacity = contentTarget;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(durationMs);
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            BackgroundLayer.BeginAnimation(OpacityProperty, new DoubleAnimation(bgTarget, duration) { EasingFunction = ease });
            ContentLayer.BeginAnimation(OpacityProperty, new DoubleAnimation(contentTarget, duration) { EasingFunction = ease });
        }

        private void SetTopmost(bool enabled)
        {
            Topmost = enabled;
            SaveSettings();
        }

        private void SetClickThrough(bool enabled)
        {
            clickThrough = enabled;
            ApplyWindowExtendedStyles();

            if (clickThrough)
                AnimateLayersOpacity(fullBright: false);

            SaveSettings();
        }

        private void SetHoverEnabled(bool enabled)
        {
            hoverEnabled = enabled;

            if (hoverEnabled && IsMouseOver && !clickThrough)
                AnimateLayersOpacity(fullBright: true);
            else if (!isContextMenuOpen)
                AnimateLayersOpacity(fullBright: false);

            SaveSettings();
        }

        private void SetNormalOpacity(double value)
        {
            normalOpacity = Math.Clamp(value, 0.20, 1.0);

            if (!hoverEnabled || !IsMouseOver || clickThrough)
                AnimateLayersOpacity(fullBright: false);

            SaveSettings();
        }

        private void SaveSettings()
        {
            settings.Left = Left;
            settings.Top = Top;
            settings.NormalOpacity = normalOpacity;
            settings.Topmost = Topmost;
            settings.HoverEnabled = hoverEnabled;
            settings.ClickThrough = clickThrough;
            settings.ColorTheme = currentThemeKey;
            settings.Language = currentLanguageSetting;
            settings.Save();
        }

        // WPF Sağ Tık Menüsü
        private void ContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            isContextMenuOpen = true;
            TopmostMenuItem.IsChecked = Topmost;
            ClickThroughMenuItem.IsChecked = clickThrough;
            StartWithWindowsMenuItem.IsChecked = IsStartWithWindowsEnabled();
            HoverMenuItem.IsChecked = hoverEnabled;

            foreach (var option in OpacityMenuItem.Items.OfType<MenuItem>())
            {
                if (double.TryParse(option.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                    option.IsChecked = Math.Abs(val - normalOpacity) < 0.01;
            }

            foreach (var option in ColorThemeMenuItem.Items.OfType<MenuItem>())
            {
                option.IsChecked = string.Equals(option.Tag?.ToString(), currentThemeKey, StringComparison.OrdinalIgnoreCase);
            }

            foreach (var option in LanguageMenuItem.Items.OfType<MenuItem>())
            {
                option.IsChecked = string.Equals(option.Tag?.ToString(), currentLanguageSetting, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void ContextMenu_Closed(object sender, RoutedEventArgs e)
        {
            isContextMenuOpen = false;

            if (!IsMouseOver || !hoverEnabled || clickThrough)
                AnimateLayersOpacity(fullBright: false);
        }

        private void TopmostMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
                SetTopmost(item.IsChecked);
        }

        private void ClickThroughMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
                SetClickThrough(item.IsChecked);
        }

        private async void StartWithWindowsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
            {
                bool targetState = item.IsChecked;
                bool success = await SetStartWithWindowsAsync(targetState);
                if (!success)
                    item.IsChecked = !targetState;
            }
        }

        private void HoverMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
                SetHoverEnabled(item.IsChecked);
        }

        private void OpacityMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item &&
                double.TryParse(item.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                SetNormalOpacity(value);
            }
        }

        private void ColorThemeMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is string themeKey)
                ApplyColorTheme(themeKey);
        }

        private void LanguageMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is string languageTag)
                ApplyLanguage(languageTag);
        }

        private void ResetPositionMenuItem_Click(object sender, RoutedEventArgs e) => ResetPosition();
        private void DiagnosticsMenuItem_Click(object sender, RoutedEventArgs e) => ShowSensorDiagnostics();
        private void ExitMenuItem_Click(object sender, RoutedEventArgs e) => Close();

        // Fare Etkileşimleri
        private void Window_MouseEnter(object sender, MouseEventArgs e)
        {
            if (hoverEnabled && !clickThrough)
                AnimateLayersOpacity(fullBright: true);
        }

        private void Window_MouseLeave(object sender, MouseEventArgs e)
        {
            if (!isContextMenuOpen)
                AnimateLayersOpacity(fullBright: false);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            if (!clickThrough && e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                    SaveSettings();
                }
                catch (InvalidOperationException)
                {
                    // Hızlı tıklamada sürükleme iptal olursa yoksay.
                }
            }
        }

        // Sistem Tepsisi (Tray Icon)
        private void InitializeTrayIcon()
        {
            var darkBg = Drawing.Color.FromArgb(30, 34, 44);
            var lightText = Drawing.Color.FromArgb(240, 242, 248);

            var menu = new Forms.ContextMenuStrip
            {
                Renderer = new DarkMenuRenderer(),
                BackColor = darkBg,
                ForeColor = lightText,
                Font = new Drawing.Font("Segoe UI", 9.5f)
            };

            var topmostItem = new Forms.ToolStripMenuItem(strings.MenuTopmost) { CheckOnClick = true };
            topmostItem.Click += (_, _) => Dispatcher.Invoke(() => SetTopmost(topmostItem.Checked));

            var lockItem = new Forms.ToolStripMenuItem(strings.MenuClickThrough) { CheckOnClick = true };
            lockItem.Click += (_, _) => Dispatcher.Invoke(() => SetClickThrough(lockItem.Checked));

            var startupItem = new Forms.ToolStripMenuItem(strings.MenuStartWithWindows) { CheckOnClick = true };
            startupItem.Click += (_, _) => _ = Dispatcher.InvokeAsync(async () =>
            {
                bool targetState = startupItem.Checked;
                bool success = await SetStartWithWindowsAsync(targetState);
                if (!success)
                    startupItem.Checked = !targetState;
            });

            var hoverItem = new Forms.ToolStripMenuItem(strings.MenuHover) { CheckOnClick = true };
            hoverItem.Click += (_, _) => Dispatcher.Invoke(() => SetHoverEnabled(hoverItem.Checked));

            var opacityRoot = new Forms.ToolStripMenuItem(strings.MenuOpacity);
            opacityRoot.DropDown.BackColor = darkBg;
            opacityRoot.DropDown.ForeColor = lightText;
            opacityRoot.DropDown.Opened += (_, _) => ApplyRoundedCorners(opacityRoot.DropDown.Handle);

            double[] opacityLevels = [0.20, 0.30, 0.45, 0.60, 0.80, 1.00];
            var opacityItems = new List<(Forms.ToolStripMenuItem Item, double Value)>();

            foreach (double level in opacityLevels)
            {
                int bgPct = (int)Math.Round(level * 100);
                int textPct = (int)Math.Round(Math.Min(1.0, level + ContentOpacityBoost) * 100);
                var opt = new Forms.ToolStripMenuItem(strings.FormatOpacityOption(bgPct, textPct));
                double captured = level;
                opt.Click += (_, _) => Dispatcher.Invoke(() => SetNormalOpacity(captured));
                opacityRoot.DropDownItems.Add(opt);
                opacityItems.Add((opt, captured));
            }

            var themeRoot = new Forms.ToolStripMenuItem(strings.MenuColorTheme);
            themeRoot.DropDown.BackColor = darkBg;
            themeRoot.DropDown.ForeColor = lightText;
            themeRoot.DropDown.Opened += (_, _) => ApplyRoundedCorners(themeRoot.DropDown.Handle);

            var themeItems = new List<(Forms.ToolStripMenuItem Item, string Key)>();

            foreach (var theme in ColorThemes)
            {
                var opt = new Forms.ToolStripMenuItem(strings.GetThemeLabel(theme.Key));
                string capturedKey = theme.Key;
                opt.Click += (_, _) => Dispatcher.Invoke(() => ApplyColorTheme(capturedKey));
                themeRoot.DropDownItems.Add(opt);
                themeItems.Add((opt, capturedKey));
            }

            var languageRoot = new Forms.ToolStripMenuItem(strings.MenuLanguage);
            languageRoot.DropDown.BackColor = darkBg;
            languageRoot.DropDown.ForeColor = lightText;
            languageRoot.DropDown.Opened += (_, _) => ApplyRoundedCorners(languageRoot.DropDown.Handle);

            var languageItems = new List<(Forms.ToolStripMenuItem Item, string Tag)>();
            foreach (string langTag in new[] { "Auto", "en", "tr" })
            {
                string initialText = langTag switch
                {
                    "Auto" => strings.MenuLanguageAuto,
                    "en" => strings.MenuLanguageEnglish,
                    _ => strings.MenuLanguageTurkish
                };

                var opt = new Forms.ToolStripMenuItem(initialText);
                string capturedLang = langTag;
                opt.Click += (_, _) => Dispatcher.Invoke(() => ApplyLanguage(capturedLang));
                languageRoot.DropDownItems.Add(opt);
                languageItems.Add((opt, capturedLang));
            }

            var resetItem = new Forms.ToolStripMenuItem(strings.MenuResetPosition);
            resetItem.Click += (_, _) => Dispatcher.Invoke(() => ResetPosition());

            var diagItem = new Forms.ToolStripMenuItem(strings.MenuDiagnostics);
            diagItem.Click += (_, _) => Dispatcher.Invoke(ShowSensorDiagnostics);

            var exitItem = new Forms.ToolStripMenuItem(strings.MenuExit);
            exitItem.Click += (_, _) => Dispatcher.Invoke(Close);

            menu.Items.AddRange(new Forms.ToolStripItem[]
            {
                topmostItem,
                lockItem,
                startupItem,
                new Forms.ToolStripSeparator(),
                hoverItem,
                opacityRoot,
                themeRoot,
                languageRoot,
                new Forms.ToolStripSeparator(),
                resetItem,
                diagItem,
                new Forms.ToolStripSeparator(),
                exitItem
            });

            refreshTrayTexts = () =>
            {
                topmostItem.Text = strings.MenuTopmost;
                lockItem.Text = strings.MenuClickThrough;
                startupItem.Text = strings.MenuStartWithWindows;
                hoverItem.Text = strings.MenuHover;
                opacityRoot.Text = strings.MenuOpacity;
                themeRoot.Text = strings.MenuColorTheme;
                languageRoot.Text = strings.MenuLanguage;
                resetItem.Text = strings.MenuResetPosition;
                diagItem.Text = strings.MenuDiagnostics;
                exitItem.Text = strings.MenuExit;

                foreach (var (item, value) in opacityItems)
                {
                    int bgPct = (int)Math.Round(value * 100);
                    int textPct = (int)Math.Round(Math.Min(1.0, value + ContentOpacityBoost) * 100);
                    item.Text = strings.FormatOpacityOption(bgPct, textPct);
                }

                foreach (var (item, key) in themeItems)
                    item.Text = strings.GetThemeLabel(key);

                foreach (var (item, tag) in languageItems)
                {
                    item.Text = tag switch
                    {
                        "Auto" => strings.MenuLanguageAuto,
                        "en" => strings.MenuLanguageEnglish,
                        _ => strings.MenuLanguageTurkish
                    };
                }
            };

            menu.Opening += (_, _) =>
            {
                topmostItem.Checked = Topmost;
                lockItem.Checked = clickThrough;
                startupItem.Checked = IsStartWithWindowsEnabled();
                hoverItem.Checked = hoverEnabled;

                foreach (var (item, value) in opacityItems)
                    item.Checked = Math.Abs(value - normalOpacity) < 0.01;

                foreach (var (item, key) in themeItems)
                    item.Checked = key.Equals(currentThemeKey, StringComparison.OrdinalIgnoreCase);

                foreach (var (item, tag) in languageItems)
                    item.Checked = tag.Equals(currentLanguageSetting, StringComparison.OrdinalIgnoreCase);
            };

            menu.Opened += (_, _) => ApplyRoundedCorners(menu.Handle);

            var activeTheme = ResolveTheme(currentThemeKey);
            trayIcon = new Forms.NotifyIcon
            {
                Icon = CreateTrayIcon(activeTheme.CpuHex, activeTheme.GpuHex),
                Visible = true,
                ContextMenuStrip = menu
            };

            trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(() => SetClickThrough(!clickThrough));
            UpdateTrayTooltip();
        }

        private static void ApplyRoundedCorners(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
                return;

            try
            {
                int preference = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref preference, sizeof(int));
            }
            catch
            {
                // Desteklemeyen eski Windows sürümlerinde sessizce geç.
            }
        }

        private void UpdateTrayTooltip()
        {
            if (trayIcon is null)
                return;

            trayIcon.Text = clickThrough
                ? strings.TrayTooltipLocked
                : strings.TrayTooltipUnlocked;
        }

        private static Drawing.Icon CreateTrayIcon(string cpuHex, string gpuHex)
        {
            const float size = 32f;
            const float pad = 2f;
            const float width = size - 2f * pad;
            const float cornerDiameter = 12f;

            using var bmp = new Drawing.Bitmap(32, 32);
            using var g = Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            // Uygulama simgesi (app.ico) ile tutarlı yuvarlatılmış kare çerçeve oluştur.
            using var path = new Drawing.Drawing2D.GraphicsPath();
            path.AddArc(pad, pad, cornerDiameter, cornerDiameter, 180f, 90f);
            path.AddArc(pad + width - cornerDiameter, pad, cornerDiameter, cornerDiameter, 270f, 90f);
            path.AddArc(pad + width - cornerDiameter, pad + width - cornerDiameter, cornerDiameter, cornerDiameter, 0f, 90f);
            path.AddArc(pad, pad + width - cornerDiameter, cornerDiameter, cornerDiameter, 90f, 90f);
            path.CloseFigure();

            using var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(18, 21, 28));
            using var borderPen = new Drawing.Pen(Drawing.Color.FromArgb(74, 85, 104), 1.6f);
            using var diagPen = new Drawing.Pen(Drawing.Color.FromArgb(160, 98, 112, 139), 1.3f);
            using var cpuBrush = new Drawing.SolidBrush(Drawing.ColorTranslator.FromHtml(cpuHex));
            using var gpuBrush = new Drawing.SolidBrush(Drawing.ColorTranslator.FromHtml(gpuHex));

            g.FillPath(bgBrush, path);
            g.DrawPath(borderPen, path);
            g.DrawLine(diagPen, 7f, 25f, 25f, 7f);
            g.FillEllipse(cpuBrush, 6.5f, 6.5f, 8.5f, 8.5f);
            g.FillEllipse(gpuBrush, 17f, 17f, 8.5f, 8.5f);

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var temp = Drawing.Icon.FromHandle(hIcon);
                return (Drawing.Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        private void ShowSensorDiagnostics()
        {
            var result = new StringBuilder();

            lock (hardwareLock)
            {
                var activeCpu = SelectCpuSensor(computer.Hardware);
                var activeGpu = SelectGpuSensor(computer.Hardware);

                result.AppendLine($"{strings.DiagnosticsSelectedCpu}: {(activeCpu is not null ? $"{activeCpu.Name} ({activeCpu.Value:0.#} °C)" : strings.DiagnosticsNotFound)}");
                result.AppendLine($"{strings.DiagnosticsSelectedGpu}: {(activeGpu is not null ? $"{activeGpu.Name} ({activeGpu.Value:0.#} °C)" : strings.DiagnosticsNotFound)}");
                result.AppendLine("========================================");
                result.AppendLine();

                foreach (var hardware in computer.Hardware)
                {
                    UpdateHardware(hardware);

                    result.AppendLine($"{strings.DiagnosticsHardwareLabel}: {hardware.Name}");
                    result.AppendLine($"{strings.DiagnosticsTypeLabel}: {hardware.HardwareType}");

                    bool anyTemp = false;
                    foreach (var sensor in GetSensors(hardware))
                    {
                        if (sensor.SensorType == SensorType.Temperature)
                        {
                            anyTemp = true;
                            string val = sensor.Value.HasValue ? $"{sensor.Value:0.#} °C" : "--";
                            result.AppendLine($"  • {sensor.Name}: {val}");
                        }
                    }

                    if (!anyTemp)
                        result.AppendLine(strings.DiagnosticsNoTempForHardware);

                    result.AppendLine("----------------------------------------");
                }
            }

            string report = result.Length > 0 ? result.ToString() : strings.DiagnosticsNoSensorsOverall;

            // Çok çekirdekli sistemlerde ekran taşmasını önlemek için kaydırılabilir ve kopyalanabilir pencere.
            var dialog = new Window
            {
                Title = strings.DiagnosticsWindowTitle,
                Width = 480,
                Height = 460,
                MinWidth = 360,
                MinHeight = 300,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(22, 26, 35)),
                Foreground = new SolidColorBrush(Color.FromRgb(240, 242, 248)),
                Topmost = true
            };

            var layout = new Grid { Margin = new Thickness(12) };
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var textBox = new TextBox
            {
                Text = report,
                IsReadOnly = true,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                Background = new SolidColorBrush(Color.FromRgb(15, 18, 25)),
                Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 65, 82)),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.NoWrap,
                Padding = new Thickness(8)
            };
            Grid.SetRow(textBox, 0);

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };

            var copyButton = new Button
            {
                Content = strings.ButtonCopy,
                Padding = new Thickness(14, 6, 14, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            copyButton.Click += (_, _) =>
            {
                try
                {
                    Clipboard.SetText(report);
                    copyButton.Content = strings.ButtonCopied;
                }
                catch
                {
                    // Pano erişim hatasını yoksay.
                }
            };

            var closeButton = new Button
            {
                Content = strings.ButtonClose,
                Padding = new Thickness(18, 6, 18, 6),
                IsDefault = true,
                IsCancel = true
            };
            closeButton.Click += (_, _) => dialog.Close();

            buttonPanel.Children.Add(copyButton);
            buttonPanel.Children.Add(closeButton);
            Grid.SetRow(buttonPanel, 1);

            layout.Children.Add(textBox);
            layout.Children.Add(buttonPanel);
            dialog.Content = layout;

            dialog.ShowDialog();
        }

        protected override void OnClosed(EventArgs e)
        {
            isClosing = true;
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            pollCts.Cancel();
            SaveSettings();

            lock (hardwareLock)
            {
                try
                {
                    computer.Close();
                }
                catch
                {
                    // Kapanışta sürücü hatasını yoksay.
                }
            }

            try
            {
                // Arka plan okuma döngüsünün temizce sonlanmasını kısa süre bekle.
                pollTask.Wait(TimeSpan.FromMilliseconds(500));
            }
            catch
            {
                // İptal veya zaman aşımını yoksay.
            }

            if (trayIcon is not null)
            {
                trayIcon.Visible = false;
                trayIcon.ContextMenuStrip?.Dispose();
                trayIcon.Icon?.Dispose();
                trayIcon.Dispose();
                trayIcon = null;
            }

            pollCts.Dispose();
            base.OnClosed(e);
        }

        private sealed class DarkMenuRenderer : Forms.ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkMenuColorTable())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Drawing.Color.FromArgb(240, 242, 248);
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Drawing.Color.FromArgb(180, 188, 204);
                base.OnRenderArrow(e);
            }

            protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using var pen = new Drawing.Pen(Drawing.Color.FromArgb(52, 59, 74));
                e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
            }

            protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var r = e.ImageRectangle;
                using var pen = new Drawing.Pen(Drawing.Color.FromArgb(240, 242, 248), 1.8f);
                e.Graphics.DrawLines(pen, new Drawing.Point[]
                {
                    new(r.Left + 3, r.Top + r.Height / 2),
                    new(r.Left + r.Width / 2 - 1, r.Bottom - 4),
                    new(r.Right - 3, r.Top + 4)
                });
            }
        }

        private sealed class DarkMenuColorTable : Forms.ProfessionalColorTable
        {
            private static readonly Drawing.Color Bg = Drawing.Color.FromArgb(30, 34, 44);
            private static readonly Drawing.Color Hover = Drawing.Color.FromArgb(46, 53, 68);
            private static readonly Drawing.Color Border = Drawing.Color.FromArgb(58, 65, 82);

            public override Drawing.Color ToolStripDropDownBackground => Bg;
            public override Drawing.Color ImageMarginGradientBegin => Bg;
            public override Drawing.Color ImageMarginGradientMiddle => Bg;
            public override Drawing.Color ImageMarginGradientEnd => Bg;
            public override Drawing.Color MenuBorder => Border;
            public override Drawing.Color MenuItemBorder => Hover;
            public override Drawing.Color MenuItemSelected => Hover;
            public override Drawing.Color MenuItemSelectedGradientBegin => Hover;
            public override Drawing.Color MenuItemSelectedGradientEnd => Hover;
            public override Drawing.Color MenuItemPressedGradientBegin => Hover;
            public override Drawing.Color MenuItemPressedGradientEnd => Hover;
            public override Drawing.Color CheckBackground => Drawing.Color.Transparent;
            public override Drawing.Color CheckSelectedBackground => Drawing.Color.Transparent;
            public override Drawing.Color CheckPressedBackground => Drawing.Color.Transparent;
            public override Drawing.Color SeparatorDark => Drawing.Color.FromArgb(52, 59, 74);
            public override Drawing.Color SeparatorLight => Drawing.Color.FromArgb(52, 59, 74);
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }
}
