using SafariDPI.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Point = System.Windows.Point;

namespace SafariDPI
{
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        private readonly ProcessManager _processManager = new();
        private AppConfig _config = new();
        private bool _isConnected = false;
        private bool _isExplicitExit = false;
        private bool _isAutoTuning = false;
        private Forms.NotifyIcon? _trayIcon;
        private Forms.ToolStripMenuItem? _toggleMenuItem;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTrayIcon();
            LoadSettings();

            _processManager.OnLogReceived += message =>
            {
                Dispatcher.Invoke(() =>
                {
                    TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
                    TxtLogs.ScrollToEnd();
                });
            };
        }

        private void InitializeTrayIcon()
        {
            Drawing.Icon? appIcon = null;
            try
            {
                var uri = new Uri("pack://application:,,,/app.ico");
                var streamInfo = System.Windows.Application.GetResourceStream(uri);
                if (streamInfo != null)
                {
                    appIcon = new Drawing.Icon(streamInfo.Stream);
                }
            }
            catch
            {
                appIcon = Drawing.SystemIcons.Shield;
            }

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = appIcon ?? Drawing.SystemIcons.Shield,
                Text = "Safari DPI — Отключено",
                Visible = true
            };

            _trayIcon.DoubleClick += (s, e) => RestoreFromTray();

            var contextMenu = new Forms.ContextMenuStrip();
            var openItem = new Forms.ToolStripMenuItem("Открыть Safari DPI", null, (s, e) => RestoreFromTray());
            openItem.Font = new Drawing.Font(openItem.Font, Drawing.FontStyle.Bold);

            _toggleMenuItem = new Forms.ToolStripMenuItem("Включить защиту", null, (s, e) =>
            {
                Dispatcher.Invoke(() => BtnPower_Click(this, new RoutedEventArgs()));
            });

            var exitItem = new Forms.ToolStripMenuItem("Выход", null, (s, e) => ExitApplication());

            contextMenu.Items.Add(openItem);
            contextMenu.Items.Add(_toggleMenuItem);
            contextMenu.Items.Add(new Forms.ToolStripSeparator());
            contextMenu.Items.Add(exitItem);

            _trayIcon.ContextMenuStrip = contextMenu;
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void ExitApplication()
        {
            _isExplicitExit = true;
            SaveSettings();
            _processManager.Stop();
            ProxyService.DisableProxy();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            System.Windows.Application.Current.Shutdown();
        }

        private void LoadSettings()
        {
            _config = ConfigService.Load();
            TxtPort.Text = _config.Port.ToString();
            TxtArguments.Text = _config.Arguments;
            TglAutoProxy.IsChecked = _config.AutoProxy;

            foreach (ComboBoxItem item in CmbProfile.Items)
            {
                if (item.Content?.ToString() == _config.SelectedProfile)
                {
                    CmbProfile.SelectedItem = item;
                    break;
                }
            }
        }

        private void SaveSettings()
        {
            if (int.TryParse(TxtPort.Text, out int port))
                _config.Port = port;

            _config.Arguments = TxtArguments.Text;
            _config.AutoProxy = TglAutoProxy.IsChecked == true;
            _config.SelectedProfile = (CmbProfile.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Пользовательский";

            ConfigService.Save(_config);
        }

        private void BtnPower_Click(object sender, RoutedEventArgs e)
        {
            if (_isAutoTuning) return;

            if (!_isConnected)
            {
                SaveSettings();
                string args = TxtArguments.Text.Trim();

                if (_processManager.Start(args))
                {
                    if (TglAutoProxy.IsChecked == true)
                        ProxyService.EnableProxy(_config.Port);

                    SetConnectedState(true);
                }
            }
            else
            {
                _processManager.Stop();
                ProxyService.DisableProxy();
                SetConnectedState(false);
            }
        }

        private async void BtnAutoTune_Click(object sender, RoutedEventArgs e)
        {
            if (_isAutoTuning) return;

            _isAutoTuning = true;
            BtnAutoTune.IsEnabled = false;
            BtnPower.IsEnabled = false;

            if (_isConnected)
            {
                _processManager.Stop();
                ProxyService.DisableProxy();
                SetConnectedState(false);
            }

            if (!int.TryParse(TxtPort.Text, out int port)) port = 1080;

            var strategies = new List<(string Name, string Args)>
            {
                ("Стратегия 1 (Split + OOB)", $"-i 127.0.0.1 -p {port} -s1 -o1 -Ar -o1 -At -f-1 -r1+s -As"),
                ("Стратегия 2 (Disorder + AutoTTL)", $"-i 127.0.0.1 -p {port} -s1 -d1 -At"),
                ("Стратегия 3 (Fake TLS + Split)", $"-i 127.0.0.1 -p {port} -f-1 -t5 -n google.com -s1 -o1 -At"),
                ("Стратегия 4 (TlsRec + Disorder)", $"-i 127.0.0.1 -p {port} -r1+s -d1 -At"),
                ("Стратегия 5 (OOB + Fake)", $"-i 127.0.0.1 -p {port} -o2 -f-1 -r1+s -At"),
                ("Стратегия 6 (Агрессивный Split)", $"-i 127.0.0.1 -p {port} -s1 -s2 -o1 -d1 -At")
            };

            TxtStatus.Text = "Автоподбор...";
            TxtSubStatus.Text = "Тестирование стратегий обхода";
            TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] [Автоподбор] Запуск проверки {strategies.Count} стратегий...\n");
            TxtLogs.ScrollToEnd();

            string? bestArgs = null;
            string? bestName = null;
            long bestPing = long.MaxValue;

            foreach (var strategy in strategies)
            {
                TxtSubStatus.Text = $"Проверка: {strategy.Name}";
                TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] [Автоподбор] Пробуем {strategy.Name}...\n");
                TxtLogs.ScrollToEnd();

                if (_processManager.Start(strategy.Args))
                {
                    await Task.Delay(700);
                    long ping = await TestProxyConnectionAsync(port);
                    _processManager.Stop();

                    if (ping > 0)
                    {
                        TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] [Успех] {strategy.Name} ответила за {ping} мс!\n");
                        if (ping < bestPing)
                        {
                            bestPing = ping;
                            bestArgs = strategy.Args;
                            bestName = strategy.Name;
                        }
                        break;
                    }
                    else
                    {
                        TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] [Неудача] {strategy.Name} не прошла проверку.\n");
                    }
                }
                await Task.Delay(250);
            }

            _isAutoTuning = false;
            BtnAutoTune.IsEnabled = true;
            BtnPower.IsEnabled = true;

            if (bestArgs != null)
            {
                TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] [Автоподбор] Выбрана {bestName} ({bestPing} мс).\n");
                foreach (ComboBoxItem item in CmbProfile.Items)
                {
                    if (item.Content?.ToString() == "Пользовательский")
                    {
                        CmbProfile.SelectedItem = item;
                        break;
                    }
                }
                TxtArguments.Text = bestArgs;
                SaveSettings();

                if (_processManager.Start(bestArgs))
                {
                    if (TglAutoProxy.IsChecked == true)
                        ProxyService.EnableProxy(port);
                    SetConnectedState(true);
                }
            }
            else
            {
                TxtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] [Автоподбор] Рабочая стратегия не найдена. Попробуйте другой порт или ручные аргументы.\n");
                SetConnectedState(false);
            }
            TxtLogs.ScrollToEnd();
        }

        private async Task<long> TestProxyConnectionAsync(int port)
        {
            try
            {
                var handler = new HttpClientHandler
                {
                    Proxy = new WebProxy($"socks5://127.0.0.1:{port}"),
                    UseProxy = true
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(4)
                };

              string testUrl = "https://www.youtube" + ".com/generate_204";
                var sw = Stopwatch.StartNew();
                var response = await client.GetAsync(testUrl);
