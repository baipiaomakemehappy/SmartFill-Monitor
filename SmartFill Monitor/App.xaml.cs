using Microsoft.Extensions.DependencyInjection;
using Serilog;
using SmartFill_Monitor.Services;
using SmartFill_Monitor.Services.Logs;
using SmartFill_Monitor.ViewModels;
using SmartFill_Monitor.Views;
using System.Configuration;
using System.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SmartFill_Monitor
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        //全局唯一的日志框
        public static RichTextBox LogView = new RichTextBox()
        {
            IsReadOnly = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brushes.Black,
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Consolas")
        };

        private const string LogTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss fff} [{Level}] ({ThreadId}) {Message}{NewLine}{Exception}";
        private const string LogPath = "Logs\\log-.txt";
        private const string DbFilePath = "SmartFillMonitorLogs.db";
        private const string DbConnectionString = "Data Source=SmartFillMonitorLogs.db";//给Freesql使用

        public IServiceProvider ServiceProvider { get; private set; }//保存已经构建的DI服务，让其他类可以解析到依赖
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            SetExceptionHandling();//设置全局异常处理

            ConfigLogging();//配置日志系统
            try
            {
                var services = new ServiceCollection();//创建新的DI服务集合
                ConfigureServices(services);
                ServiceProvider = services.BuildServiceProvider();//供外部调用

                await InitialCoreServicesAsync();

                await InitialLoginFolowAsync();

                LogService.DeBug("Initializing PLC_Service...");
                var plcSettings = await ConfigServices.LoadDeviceSettingsAsync();
                await PlcService.Initialize(plcSettings);
            }
            catch (Exception ex)
            {
                LogService.Fatal("应用程序启动失败：{0}", ex);
                MessageBox.Show("应用程序启动失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(-1);
            }


        }

        protected override void OnExit(ExitEventArgs e)
        {
            Log.CloseAndFlush();//确保log缓存日志写入文件
            base.OnExit(e);
        }

        private async Task InitialCoreServicesAsync()
        {
            Log.Debug("Initialzie Database......");
            DBProvider.Initialize(DbConnectionString);

            await UserService.InitializeAsync();//确保数据库结构存在

            LogService.Info("Core Services Initialized successfully");

        }

        private async Task InitialLoginFolowAsync()
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var loginWindow = new LoginWindow
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            bool? result =loginWindow.ShowDialog();

            if(result == true)
            {
                LogService.Info("登录成功，启动主窗口");
                var mainVM = ServiceProvider.GetRequiredService<MainWindowViewModel>();
                var mainWindow = new MainWindow
                {
                    DataContext = mainVM,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };
                Current.MainWindow = mainWindow;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                mainWindow.Show();


            }
            else
            {
                Shutdown();
            }
        }

        private void ConfigLogging()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .Enrich.WithThreadId()
                .WriteTo.RichTextBox(LogView, outputTemplate: LogTemplate)
                .WriteTo.Console(outputTemplate: LogTemplate)
                .WriteTo.File(LogPath,rollingInterval:RollingInterval.Day,outputTemplate:LogTemplate,shared:true)
                .WriteTo.SQLite(DbFilePath,tableName:"SystemLog",storeTimestampInUtc:false)
                .CreateLogger();
        }

        #region DI
        private void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<AlarmsViewModel>();
            services.AddSingleton<DashBoardViewModel>();
            services.AddSingleton<DashQueryViewModel>();
            services.AddSingleton<LogsViewModel>();
            services.AddSingleton<SettingViewModel>();
            services.AddSingleton<MainWindowViewModel>();
            
        }
        #endregion


        private void SetExceptionHandling()
        {
            //1、UI线程捕获异常
            DispatcherUnhandledException += (s, e) =>
            {
                LogService.Error("UI线程未处理异常：{0}", e.Exception);
                e.Handled = true;
                MessageBox.Show($"UI异常{e.Exception.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            };

            //2、非UI线程捕获异常
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                LogService.Fatal("非UI线程未处理异常");
            };

            //3、Task内部捕获异常
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                LogService.Error("Task.UnobservedTaskException");
                e.SetObserved();//标记为已处理
            };
        }


    }

}
