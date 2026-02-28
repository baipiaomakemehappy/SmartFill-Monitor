using Microsoft.Extensions.DependencyInjection;
using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services;
using SmartFill_Monitor.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SmartFill_Monitor.Views
{
    /// <summary>
    /// LoginWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();

            Loaded += async (s, e) =>
            {
                await LoadedUserAsync();
                if (PasswordBox!= null)
                {
                    PasswordBox.Focus();//设置焦点到密码框
                }
            };

            KeyDown += LoginWindow_KeyDown;
        }


        private void LoginWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            if(e.Key == Key.Enter)
            {
                Login_Click(this, new RoutedEventArgs());
            }else if(e.Key == Key.Escape)
            {
                Cancle_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private  async Task LoadedUserAsync()
        {
            try
            {
                List<User> users = await UserService.GetAllUsersAsync();
                UserNameCombo.ItemsSource = users;
                if(users!=null && users.Count>0)
                {
                    UserNameCombo.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {

                throw;
            }
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if(e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            var username = (UserNameCombo.SelectedValue as string) ?? string.Empty;
            var password = PasswordBox.Password ?? string.Empty;
            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("请输入用户名","提示", MessageBoxButton.OK, MessageBoxImage.Information);
                UserNameCombo.Focus();
                return;
            }

            IsEnabled = true;//简单锁定UI，防止重复点击

            try
            {
                var ok = await UserService.AuthenticateAsync(username, password);
                if (ok)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("用户名或密码错误", "登录失败", MessageBoxButton.OK, MessageBoxImage.Error);
                    PasswordBox.Clear();
                    PasswordBox.Focus();
                }

            }
            finally
            {
                IsEnabled = true;
            }


        }

        private void Cancle_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

    }
}
