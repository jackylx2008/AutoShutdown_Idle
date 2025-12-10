using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Runtime.InteropServices;
using Windows.Graphics;

namespace AutoShutdown_Idle
{
    public sealed partial class MainWindow : Window
    {
        private DispatcherTimer _timer;
        private bool _hasTriggeredShutdown = false;

        public MainWindow()
        {
            this.InitializeComponent();

            this.Title = "自动关机助手";
            ResizeWindow(500, 500);

            // 初始化时间下拉列表
            PopulateTimeComboBoxes();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void PopulateTimeComboBoxes()
        {
            if (HourComboBox == null || MinuteComboBox == null) return;

            HourComboBox.Items.Clear();
            for (int h = 0; h < 24; h++)
            {
                HourComboBox.Items.Add(h.ToString("D2"));
            }

            MinuteComboBox.Items.Clear();
            for (int m = 0; m < 60; m++)
            {
                MinuteComboBox.Items.Add(m.ToString("D2"));
            }

            var now = DateTime.Now;
            HourComboBox.SelectedItem = now.Hour.ToString("D2");
            MinuteComboBox.SelectedItem = now.Minute.ToString("D2");
        }

        private void TimeSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            if (HourComboBox != null && MinuteComboBox != null)
            {
                bool isEnabled = TimeSwitch.IsOn;
                HourComboBox.IsEnabled = isEnabled;
                MinuteComboBox.IsEnabled = isEnabled;
            }
        }

        private void ResizeWindow(int width, int height)
        {
            IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            Microsoft.UI.WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
            Microsoft.UI.Windowing.AppWindow appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
            appWindow.Resize(new SizeInt32(width, height));
        }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        private void Timer_Tick(object sender, object e)
        {
            if (_hasTriggeredShutdown) return;

            var idleTime = GetIdleTime();
            if (CurrentIdleText != null)
            {
                CurrentIdleText.Text = $"当前已空闲: {idleTime.TotalSeconds:F0} 秒";
            }

            if (IdleThresholdBox != null && int.TryParse(IdleThresholdBox.Text, out int limitMinutes) && limitMinutes > 0)
            {
                if (idleTime.TotalMinutes >= limitMinutes)
                {
                    PerformShutdown("空闲超时");
                }
            }

            if (TimeSwitch != null && TimeSwitch.IsOn && HourComboBox != null && MinuteComboBox != null)
            {
                string hourStr = HourComboBox.Text;
                string minStr = MinuteComboBox.Text;

                if (int.TryParse(hourStr, out int targetHour) && int.TryParse(minStr, out int targetMin))
                {
                    var now = DateTime.Now;
                    if (now.Hour == targetHour && now.Minute == targetMin && now.Second < 5)
                    {
                        PerformShutdown("定时点到达");
                    }
                }
            }
        }

        private TimeSpan GetIdleTime()
        {
            LASTINPUTINFO lastInputInfo = new LASTINPUTINFO();
            lastInputInfo.cbSize = (uint)Marshal.SizeOf(lastInputInfo);

            if (GetLastInputInfo(ref lastInputInfo))
            {
                uint envTicks = (uint)Environment.TickCount;
                uint lastInputTicks = lastInputInfo.dwTime;
                return TimeSpan.FromMilliseconds(envTicks - lastInputTicks);
            }
            return TimeSpan.Zero;
        }

        private void PerformShutdown(string reason)
        {
            _hasTriggeredShutdown = true;
            _timer.Stop();

            if (StatusText != null)
                StatusText.Text = $"正在关机 ({reason})...";

            try
            {
                System.Diagnostics.Process.Start("shutdown", "/s /t 0");
            }
            catch (Exception ex)
            {
                if (StatusText != null)
                    StatusText.Text = "关机失败: " + ex.Message;
            }
        }
    }
}