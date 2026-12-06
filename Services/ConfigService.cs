using System;
using System.IO;
using System.Text.Json;

namespace SafariDPI.Services
{
    public class AppConfig
    {
        public int Port { get; set; } = 1080;
        public string SelectedProfile { get; set; } = "Стандартный (Авто)";
        public string Arguments { get; set; } = "-i 127.0.0.1 -p 1080 -s1 -o1 -Ar -o1 -At -f-1 -r1+s -As";
        public bool AutoProxy { get; set; } = true;
    }

    public static class ConfigService
    {
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
                }
            }
            catch
            {
                // Если файл поврежден, вернем стандартные настройки
            }
            return new AppConfig();
        }

        public static void Save(AppConfig config)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(ConfigPath, json);
            }
            catch
            {
                // Игнорируем ошибки записи при отсутствии прав
            }
        }
    }
}
