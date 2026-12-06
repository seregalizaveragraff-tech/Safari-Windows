using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace SafariDPI.Services
{
    public class ProcessManager
    {
        private Process? _process;
        public event Action<string>? OnLogReceived;

        public bool IsRunning => _process != null && !_process.HasExited;

        private string EnsureEngineExtracted()
        {
            string appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SafariDPI");
            Directory.CreateDirectory(appDataDir);
            string targetPath = Path.Combine(appDataDir, "ciadpi.exe");

            if (!File.Exists(targetPath))
            {
                var assembly = Assembly.GetExecutingAssembly();
                using Stream? stream = assembly.GetManifestResourceStream("SafariDPI.Engine.ciadpi.exe");
                if (stream == null)
                {
                    throw new FileNotFoundException("Встроенный ресурс ядра не найден внутри программы.");
                }

                using FileStream fileStream = File.Create(targetPath);
                stream.CopyTo(fileStream);
            }

            return targetPath;
        }

        public bool Start(string arguments)
        {
            if (IsRunning) return true;

            try
            {
                string enginePath = EnsureEngineExtracted();

                var startInfo = new ProcessStartInfo
                {
                    FileName = enginePath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                _process = new Process { StartInfo = startInfo };
                _process.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) OnLogReceived?.Invoke(e.Data); };
                _process.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) OnLogReceived?.Invoke(e.Data); };

                _process.Start();
                _process.BeginOutputReadLine();
                _process.BeginErrorReadLine();

                OnLogReceived?.Invoke($"[Система] Движок запущен: {arguments}");
                return true;
            }
            catch (Exception ex)
            {
                OnLogReceived?.Invoke($"[Ошибка запуска] {ex.Message}");
                return false;
            }
        }

        public void Stop()
        {
            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.Kill();
                    _process.Dispose();
                    _process = null;
                    OnLogReceived?.Invoke("[Система] Движок остановлен.");
                }
            }
            catch (Exception ex)
            {
                OnLogReceived?.Invoke($"[Ошибка остановки] {ex.Message}");
            }
        }
    }
}
