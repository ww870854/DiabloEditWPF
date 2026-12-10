using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using D2Save.Core;

namespace DiabloEdit.App
{
    public partial class App : Application
    {
        /// <summary>启动期/运行期异常日志，落在程序所在目录，便于排查“双击没反应”。</summary>
        internal static readonly string LogPath =
            Path.Combine(AppContext.BaseDirectory, "startup-error.log");

        internal static void Log(Exception ex, string stage)
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                  .Append("] ").Append(stage).AppendLine();
                sb.AppendLine("BaseDirectory: " + AppContext.BaseDirectory);
                sb.AppendLine(ex == null ? "(无异常对象)" : ex.ToString());
                sb.AppendLine(new string('-', 60));
                // 进程可能因运行时初始化失败而没有控制台，这里同时写下标准错误，便于命令行捕获
                Console.Error.Write(sb.ToString());
                File.AppendAllText(LogPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // 日志失败不能再抛异常
            }
        }

        /// <summary>轻量里程碑日志：无异常也写一行，便于区分“崩溃”与“正常启动到某一步”。</summary>
        internal static void Trace(string stage)
        {
            try
            {
                var line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + stage
                           + " | " + AppContext.BaseDirectory + Environment.NewLine;
                File.AppendAllText(LogPath, line, Encoding.UTF8);
            }
            catch
            {
                // 日志失败不能再抛异常
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            Trace("OnStartup");
            // UI 线程异常
            DispatcherUnhandledException += (s, args) =>
            {
                Log(args.Exception, "DispatcherUnhandledException");
                MessageBox.Show(
                    "发生未处理的错误：\n" + args.Exception.Message +
                    "\n\n详细信息已写入：\n" + LogPath,
                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            // 非 UI 线程 / 运行时兜底异常
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                Log(args.ExceptionObject as Exception, "AppDomainUnhandledException");
            };

            try
            {
                base.OnStartup(e);
                Bootstrap();
            }
            catch (Exception ex)
            {
                Log(ex, "OnStartup");
                MessageBox.Show(
                    "程序启动失败：\n" + ex.Message +
                    "\n\n详细信息已写入：\n" + LogPath,
                    "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        private static void Bootstrap()
        {
            var baseDir = AppContext.BaseDirectory;
            var dataDir = Path.Combine(baseDir, "resources", "data");
            var iconDir = Path.Combine(baseDir, "resources", "icons");
            if (!Directory.Exists(dataDir)) dataDir = baseDir;
            if (!Directory.Exists(iconDir)) iconDir = baseDir;

            AppState.DataDir = dataDir;
            AppState.IconDir = iconDir;

            // 载入本机配置（战网修改开关与路径）；文件缺失或损坏时按默认值，不影响启动
            AppSettings.Load();

            var meta = new MetaDatabase();
            if (!meta.Load(dataDir))
            {
                MessageBox.Show(
                    "加载元数据失败：在\n" + dataDir + "\n下找不到 language.dat / itemdata.dat / property.dat（或文件损坏）。",
                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                Current.Shutdown(1);
                return;
            }

            AppState.Meta = meta;
            AppState.Character = new CCharacter();
            Trace("Bootstrap: 元数据已加载");

            var win = new MainWindow();
            Trace("Bootstrap: 主窗口已构造");
            Current.MainWindow = win;
            win.Show();
            Trace("Bootstrap: 主窗口已显示");
        }
    }
}
