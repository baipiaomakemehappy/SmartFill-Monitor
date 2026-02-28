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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SmartFill_Monitor.Views
{
    /// <summary>
    /// DashBoardView.xaml 的交互逻辑
    /// </summary>
    public partial class DashBoardView : UserControl
    {
        public DashBoardView()
        {
            InitializeComponent();
            var app = Application.Current as App;
            if (app.ServiceProvider != null)
            {
                DataContext = app.ServiceProvider.GetRequiredService<DashBoardViewModel>();



            }
        }
    }
}
