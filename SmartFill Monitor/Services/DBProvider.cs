using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFill_Monitor.Services
{
    public static class DBProvider
    {
        private static readonly object _lock = new object();//确保线程安全

        public static IFreeSql Fsql { get;private set; }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <param name="date">数据库类型</param>
        public static void Initialize(string connectionString,FreeSql.DataType date = FreeSql.DataType.Sqlite)
        {
            if (Fsql != null) return;
            lock(_lock)
            {
                if (Fsql != null) return;

                Fsql = new FreeSql.FreeSqlBuilder()
                    .UseConnectionString(FreeSql.DataType.Sqlite, connectionString)
                    .UseAdoConnectionPool(true)
                    .UseMonitorCommand(
                            cmd =>
                            {
                                //sql执行时
                            },
                            (cmd, traceLog) =>
                            {
                                Console.Write($"[SQL] {cmd.CommandText}\r\n  ->{traceLog}"); 
                            }
                            )//监视SQL命令执行
                    .UseAutoSyncStructure(true)//自动同步实体结构到数据库
                    .UseLazyLoading(false)
                    .Build();

            }
        }
    }
}
