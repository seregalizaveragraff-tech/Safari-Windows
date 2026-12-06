using System;
using System.Diagnostics;
using System.IO;

namespace SafariDPI.Services
{
    public class ProcessManager
    {
        private Process? _process;
        public event Action<string>? OnLogReceived;

        public bool IsRunning => _process != null && !_process.HasExited;

        public bool Start(string arguments)
        {
            if (IsRunning) return true;

            string enginePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Engine", "ciadpi.exe");
            if (!File.Exists(enginePath))
            {
                OnLogReceived?.Invoke($"[Ошибка] Не найден файл движка: {enginePath}");
                return false;
            }

            try
            {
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

                OnLogReceived?.Invoke($"[Система] Движок запущен с параметрами: {arguments}");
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
