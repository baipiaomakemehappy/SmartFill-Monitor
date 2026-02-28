using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services.Logs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFill_Monitor.Services
{
    /// <summary>
    /// 管理系统或者设备的报警，并且提供了操作数据库的一些方法
    /// </summary>
    public static class AlarmService
    {
        //报警触发事件，(用于订阅事件或弹窗)
        public static event EventHandler<AlarmRecord>? AlarmTriggered;

        //报警消除事件，(用于订阅事件消除报警红灯)
        public static event EventHandler<AlarmRecord>? AlarmRecovered;


        /// <summary>
        /// 触发报警
        /// </summary>
        /// <param name="alarmRecord"></param>
        /// <returns></returns>
        public static async Task TriggerAlarmAsync(AlarmRecord alarmRecord)
        {
            try
            {
                bool isAlreadyActive = await DBProvider.Fsql.Select<AlarmRecord>()
                                       .Where(a => a.AlarmCode == alarmRecord.AlarmCode && a.IsActive).AnyAsync();
                if (isAlreadyActive) return;//已经存在报警了，就直接返回

                //插入数据库
                await DBProvider.Fsql.Insert(alarmRecord).ExecuteAffrowsAsync();

                var lastRecord = await DBProvider.Fsql.Select<AlarmRecord>()
                    .Where(a => a.AlarmCode == alarmRecord.AlarmCode).FirstAsync();
                if(lastRecord != null)
                {
                    alarmRecord = lastRecord;
                }

                LogService.Warn($"[报警触发] {alarmRecord.AlarmCode}:{alarmRecord.Message}");

                //通知UI触发报警
                AlarmTriggered?.Invoke(null, alarmRecord);
            }
            catch (Exception ex)
            {

                LogService.Error($"触发报警异常{alarmRecord.AlarmCode}",ex);
            }



        }
        /// <summary>
        /// 报警恢复（比如PLC信号变为正常时调用）
        /// </summary>
        /// <param name="alarmCode"></param>
        /// <returns></returns>
        public static async Task RecoverAlarmAsync(AlarmCode alarmCode)
        {
            try
            {
                var activeAlarm = await DBProvider.Fsql.Select<AlarmRecord>()
                                       .Where(a => a.AlarmCode == alarmCode && a.IsActive).FirstAsync();
                if (activeAlarm == null) 
                {
                    return;
                };//没有报警，忽略

                activeAlarm.IsActive = false; //标记为非活动
                activeAlarm.EndTime = DateTime.Now;
                activeAlarm.DurationSeconds = (activeAlarm.EndTime - activeAlarm.StartTime).TotalSeconds;

                await DBProvider.Fsql.Update<AlarmRecord>()
                    .SetSource(activeAlarm)
                    .UpdateColumns(a => new { a.IsActive, a.EndTime, a.DurationSeconds }).ExecuteAffrowsAsync();

                LogService.Info($"[报警恢复] {activeAlarm.AlarmCode}");


                AlarmRecovered?.Invoke(null, activeAlarm);
            }
            catch (Exception ex)
            {

                LogService.Error($"恢复报警异常{alarmCode}", ex);
            }

        }

        /// <summary>
        /// 人工确认报警(比如点击确认按钮)
        /// </summary>
        /// <param name="alarmid"></param>
        /// <param name="operatorName"></param>
        /// <returns></returns>
        public static async Task<bool> AcknowledgeAlarmAsync(long alarmid,string operatorName)
        {
            try
            {
                var result = await DBProvider.Fsql.Update<AlarmRecord>()
                   .Set(a => a.IsAcknowledged, true)
                   .Set(a => a.AckTime, DateTime.Now)
                   .Set(a => a.AckUser, operatorName)
                   .Where(a => a.Id == alarmid && !a.IsAcknowledged)//防止重复确认
                   .ExecuteAffrowsAsync();

                if(result > 0)
                {
                    LogService.Info($"报警已确认：ID={alarmid} by {operatorName}");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {

                LogService.Error($"确认报警功能异常,ID = {alarmid}", ex);
                return false;
            }
        }

        /// <summary>
        /// 获取当前实时的报警
        /// </summary>
        /// <returns></returns>
        public static async Task<List<AlarmRecord>>GetActiveAlarmsAsync()
        {
            return await DBProvider.Fsql.Select<AlarmRecord>()
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();

        }
        /// <summary>
        /// 获取历史报警（带分页）,支持分时间范围过严重度过滤
        /// </summary>
        /// <returns></returns>
        public static async Task<(List<AlarmRecord> Items,long Total)> GetAlarmHistoyAsync(int pageIndex,int pageSize,DateTime?startTime=null,DateTime?endTime=null,AlarmSeverity alarmSeverity = AlarmSeverity.All)
        {
            try
            {
                var query = DBProvider.Fsql.Select<AlarmRecord>();
                if(startTime.HasValue)
                {
                    query = query.Where(w => w.StartTime >= startTime.Value);
                }
                if(endTime.HasValue)
                {
                    query = query.Where(w => w.EndTime <= endTime.Value);
                }
                if(alarmSeverity!=AlarmSeverity.All)
                {
                    query = query.Where(w => w.AlarmSeverity == alarmSeverity);
                }

                var total = await query.CountAsync();
                var list = await query
                    .OrderByDescending(a => a.StartTime)
                    .Page(pageIndex, pageSize)
                    .ToListAsync();
                return (list, total);
            }
            catch(Exception ex)
            {
                LogService.Error("查询历史报警失败",ex);
                return (new List<AlarmRecord>(), 0);
            }
        }

    }
}
