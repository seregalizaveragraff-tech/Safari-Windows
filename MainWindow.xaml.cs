using SafariDPI.Services;
using System;
using System.ComponentModel;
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

        private void SetConnectedState(bool connected)
        {
            _isConnected = connected;
            if (connected)
            {
                var neonGradient = new LinearGradientBrush(
                    (Color)ColorConverter.ConvertFromString("#00F0FF"),
                    (Color)ColorConverter.ConvertFromString("#0057FF"),
                    new Point(0, 0),
                    new Point(1, 1));

                BtnPower.Background = neonGradient;
                BtnPower.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#80F7FF"));
                IconPower.Foreground = System.Windows.Media.Brushes.White;
                BtnPowerGlow.BlurRadius = 35;
                BtnPowerGlow.Opacity = 0.95;

                TxtStatus.Text = "Защита активна";
                TxtStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00F0FF"));
                TxtSubStatus.Text = $"Локальный прокси 127.0.0.1:{_config.Port}";

                if (_trayIcon != null) _trayIcon.Text = "Safari DPI — Защита активна";
                if (_toggleMenuItem != null) _toggleMenuItem.Text = "Отключить защиту";
            }
            else
            {
                BtnPower.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1500E5FF"));
                BtnPower.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00E5FF"));
                IconPower.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00E5FF"));
                BtnPowerGlow.BlurRadius = 18;
                BtnPowerGlow.Opacity = 0.45;

                TxtStatus.Text = "Отключено";
                TxtStatus.Foreground = System.Windows.Media.Brushes.White;
                TxtSubStatus.Text = "Нажмите для запуска защиты";

                if (_trayIcon != null) _trayIcon.Text = "Safari DPI — Отключено";
                if (_toggleMenuItem != null) _toggleMenuItem.Text = "Включить защиту";
            }
        }

        private void CmbProfile_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TxtArguments == null) return;

            if (CmbProfile.SelectedItem is ComboBoxItem selected && selected.Tag is string tag && !string.IsNullOrEmpty(tag))
            {
                TxtArguments.Text = tag;
            }
        }

        private void BtnClearLogs_Click(object sender, RoutedEventArgs e)
        {
            TxtLogs.Clear();
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_isExplicitExit)
            {
                e.Cancel = true;
                Hide();
                _trayIcon?.ShowBalloonTip(
                    1500,
                    "Safari DPI",
                    "Приложение свёрнуто в область уведомлений и продолжает работать.",
                    Forms.ToolTipIcon.Info);
            }
        }
    }
}
