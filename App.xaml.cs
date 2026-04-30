using System;
using System.IO;
using System.Reflection;
using System.Windows;

namespace DiagramDesigner
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // 全局未处理异常捕获
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var ex = (Exception)args.ExceptionObject;
                LogException("AppDomain", ex);
                MessageBox.Show(
                    $"发生未处理异常：{ex.Message}\n详情已记录到日志文件。",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            };

            DispatcherUnhandledException += (sender, args) =>
            {
                LogException("Dispatcher", args.Exception);
                args.Handled = true;
                MessageBox.Show(
                    $"UI 线程异常：{args.Exception.Message}",
                    "警告",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            };

            base.OnStartup(e);
        }

        private static void LogException(string source, Exception ex)
        {
            try
            {
                string logPath = Path.Combine(
                    Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
                    "error.log");
                File.AppendAllText(logPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}] {ex}\n");
            }
            catch
            {
                // 日志写入失败时不做处理
            }
        }
    }
}
