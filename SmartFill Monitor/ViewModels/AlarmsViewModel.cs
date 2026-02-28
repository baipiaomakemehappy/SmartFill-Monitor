using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services;
using SmartFill_Monitor.Services.Logs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace SmartFill_Monitor.ViewModels
{
    public partial class AlarmsViewModel:ObservableObject
    {
        public ObservableCollection<AlarmUiModel> ActiveAlarms { get; set; }
        public ObservableCollection<AlarmUiModel> HistoryAlarms { get; set; }

        [ObservableProperty]
        private int activeAlarmCount;

        [ObservableProperty]
        private DateTime historyStartDate = DateTime.Today.AddDays(-1);

        [ObservableProperty]
        private DateTime historyEndDate = DateTime.Today;

        public AlarmsViewModel()
        {
            ActiveAlarms = new ObservableCollection<AlarmUiModel>();
            HistoryAlarms = new ObservableCollection<AlarmUiModel>();

            AlarmService.AlarmTriggered += OnAlarmTriggered;

            _= LoadActiveAlarmsAsync();
        }

        /// <summary>
        /// 初始化界面的时候，加载报警
        /// </summary>
        /// <returns></returns>
        private async Task LoadActiveAlarmsAsync()
        {
            try
            {
                var records = await AlarmService.GetActiveAlarmsAsync();

                Application.Current.Dispatcher.Invoke(() =>
                {
                    ActiveAlarms.Clear();
                    foreach(var item in records)
                    {
                        ActiveAlarms.Add(AlarmUiModel.FormRecord(item));
                    }
                    ActiveAlarmCount = ActiveAlarms.Count;
                });

            }
            catch (Exception ex)
            {

                LogService.Error("加载活动报警异常",ex);
            }
        }


        private void OnAlarmTriggered(object? sender, AlarmRecord record)
        {
            Application.Current.Dispatcher.Invoke(() => 
            {
                var alarm = AlarmUiModel.FormRecord(record);

                //插入到列表开头（最新的报警在界面最上面）
                ActiveAlarms.Insert(0, alarm);
                ActiveAlarmCount = ActiveAlarms.Count;

                LogService.Error($"新报警：{alarm.Code}-{alarm.Title}");
            
            });
        }

        [RelayCommand]
        private async Task RefreshAsync()
        {
            await LoadHistoryAlarmsAsync();
        }

        [RelayCommand]
        private async Task LoadHistoryAlarmsAsync()
        {
            var recoder = await AlarmService.GetAlarmHistoyAsync(1, 20, HistoryStartDate, HistoryEndDate.AddDays(1), AlarmSeverity.All);

            Application.Current.Dispatcher.Invoke(() =>
            {
                HistoryAlarms.Clear();
                foreach (var item in recoder.Items)
                {
                    HistoryAlarms.Add(AlarmUiModel.FormRecord(item));
                }
            });
        }

        [RelayCommand]
        private async Task AcknowledgeAsync(AlarmUiModel alarm)
        {
            if (alarm == null) return;
            try
            {
                var success = await AlarmService.AcknowledgeAlarmAsync(alarm.Id,"");
                if(success)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        ActiveAlarms.Remove(alarm);
                        ActiveAlarmCount = ActiveAlarms.Count;

                    });
                }

                LogService.Info($"确认报警成功{alarm.Code}");
            }
            catch (Exception ex)
            {

                LogService.Error($"确认报警异常{alarm.Code}", ex);
            }
        }
    }
}
