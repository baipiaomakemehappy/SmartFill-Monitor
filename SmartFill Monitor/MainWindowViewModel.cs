using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services;
using SmartFill_Monitor.ViewModels;
using SmartFill_Monitor.Views;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace SmartFill_Monitor
{
    public partial class MainWindowViewModel:ObservableObject
    {
        [ObservableProperty]
        private object mainContent;

        [ObservableProperty]
        private string currentBatchNo;

        [ObservableProperty]
        private string currentTime;

        [ObservableProperty]
        private bool isPlcConnected;

        [ObservableProperty]
        private string currentUserDisplayName = "未登录";

        [ObservableProperty]
        private bool isUserLoggedIn;

        [ObservableProperty]
        private bool isAdmin;


        [ObservableProperty]
        private LightState indicatorState = LightState.Off;

        private readonly IServiceProvider _serviceProvider;
        private readonly DispatcherTimer _timer;


       public MainWindowViewModel(IServiceProvider serviceProvider)
       {
            _serviceProvider = serviceProvider;
            PlcService.ConnectionChanged += (x, connected) => IsPlcConnected = connected;
            PlcService.DataReceived += PlcService_DataReceived;

            UserService.LoginStateChanged += user =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    UpdateUser(user);

                });
            };

            UpdateUser(UserService.CurrentUser);

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();

            //NavigateToDashBoard();
            Navigate("Dashboard");
       }

        private void UpdateUser(User user)
        {
            if(user == null)
            {
                CurrentUserDisplayName = "未登录";
                IsUserLoggedIn = false;
                IsAdmin = false;
            }
            else
            {
                CurrentUserDisplayName = user.Username;
                IsUserLoggedIn = true;
                IsAdmin = user.Role == Role.Admin;
            }
        }

        private void PlcService_DataReceived(object? sender, DeviceState e)
        {

                CurrentBatchNo = e.BarCode;
           
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        #region Navigation Commands

        //[RelayCommand]
        //private void NavigateToDashBoard()
        //{
        //    MainContent = _serviceProvider.GetRequiredService<DashBoardViewModel>();
        //}

        [RelayCommand]
        private void Navigate(string destination)
        {
            if (string.IsNullOrEmpty(destination))
                return;
            switch(destination)
            {
                case "Dashboard":
                    MainContent = _serviceProvider.GetRequiredService<DashBoardViewModel>();
                    break;
                case "DataQuery":
                    MainContent = _serviceProvider.GetRequiredService<DashQueryViewModel>();
                    break;
                case "Logs":
                    MainContent = _serviceProvider.GetRequiredService<LogsViewModel>();
                    break;
                case "Alarms":
                    MainContent = _serviceProvider.GetRequiredService<AlarmsViewModel>();
                    break;
                case "Setting":
                    MainContent = _serviceProvider.GetRequiredService<SettingViewModel>();
                    break;
                default:
                    break;

            }
           
        }

        #endregion

        [RelayCommand]
        private void Login()
        {
            var loginWin = new LoginWindow()
            {
                Owner = Application.Current.MainWindow
            };

            loginWin.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var result = loginWin.ShowDialog();
            UpdateUser(UserService.CurrentUser);
        }

        [RelayCommand]
        private void ExecuteExit()
        {
            var result = MessageBox.Show("确认退出？", "提示", MessageBoxButton.YesNo);
            if(result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }
    }
}
