using System;
using System.IO;
using System.Text.Json;

namespace TempWidgetV3
{
    public sealed class WidgetSettings
    {
        public double? Left { get; set; }
        public double? Top { get; set; }
        public double NormalOpacity { get; set; } = 0.45;
        public bool Topmost { get; set; } = true;
        public bool HoverEnabled { get; set; } = true;
        public bool ClickThrough { get; set; } = false;
        public string ColorTheme { get; set; } = "OrangeGreen";
        public bool SuppressPawnIoPrompt { get; set; } = false;
        public string Language { get; set; } = "Auto";

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TempWidgetV3",
            "settings.json");

        public static WidgetSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<WidgetSettings>(json) ?? new WidgetSettings();
                }
            }
            catch
            {
                // Bozuk veya okunamayan ayar dosyasında varsayılanlara dön.
            }

            return new WidgetSettings();
        }

        public void Save()
        {
            try
            {
                string? dir = Path.GetDirectoryName(SettingsPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch
            {
                // Yazma hatasını sessizce yoksay.
            }
        }
    }
}
