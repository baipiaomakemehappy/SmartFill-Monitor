using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FreeSql.DataAnnotations;

namespace SmartFill_Monitor.Models
{
    [Table(Name = "ProductionRecords")]
    public class ProductionRecord
    {
        [Column(IsPrimary = true,IsIdentity = true)]
        //ID，自增
        public long Id { get; set; }//主键

        //时间戳
        public DateTime Time { get; set; } = DateTime.Now;

        //批次号
        [Column(StringLength = 50)]
        public string? BatchNo { get; set; } 

        //设定温度
        public double SettingTemp { get; set; }

        //实际温度
        public double ActualTemp { get; set; }

        //灌装重量/容量
        public int FillWeight { get; set; }

        //当前累计产量
        public int ActualCount { get; set; }

        //目标产量
        public int TargetCount { get; set; }

        //是否NG
        public bool IsNG { get; set; }


        //NG原因
        [Column(StringLength = 100)]
        public string? NgReason { get; set; }

        //这一产品花费的时间
        public double CycleTime { get; set; }


        //操作员
        [Column(StringLength = 100)]
        public string? Operator { get; set; }

    }
}
