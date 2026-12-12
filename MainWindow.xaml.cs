using SafariDPI.Services;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SafariDPI
{
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        private readonly ProcessManager _processManager = new();
        private AppConfig _config = new();
        private bool _isConnected = false;

        public MainWindow()
        {
            InitializeComponent();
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
                IconPower.Foreground = Brushes.White;
                BtnPowerGlow.BlurRadius = 35;
                BtnPowerGlow.Opacity = 0.95;

                TxtStatus.Text = "Защита активна";
                TxtStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00F0FF"));
                TxtSubStatus.Text = $"Локальный прокси 127.0.0.1:{_config.Port}";
            }
            else
            {
                BtnPower.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1500E5FF"));
                BtnPower.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00E5FF"));
                IconPower.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00E5FF"));
                BtnPowerGlow.BlurRadius = 18;
                BtnPowerGlow.Opacity = 0.45;

                TxtStatus.Text = "Отключено";
                TxtStatus.Foreground = Brushes.White;
                TxtSubStatus.Text = "Нажмите для запуска защиты";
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

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            SaveSettings();
            _processManager.Stop();
            ProxyService.DisableProxy();
        }
    }
}
