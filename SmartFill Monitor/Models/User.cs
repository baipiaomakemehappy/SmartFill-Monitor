using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.DirectoryServices.ActiveDirectory;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FreeSql.DataAnnotations;

namespace SmartFill_Monitor.Models
{
    [Table(Name = "Users")]
    [Index("idx_unique_username", "Username", true)]
    public class User
    {
        [Column(IsPrimary = true, IsIdentity = true)]
        public long Id { get; set; }

        [Column(StringLength = 50, IsNullable = false)]
        public string Username { get; set; }

        /// <summary>
        /// 显示名称
        /// </summary>
        [Column(StringLength = 50)]
        public string DisplayName { get; set; }

        /// <summary>
        /// 存储哈希后的密码
        /// </summary>
        [Column(StringLength = 128, IsNullable = false)]
        public string PasswordHash { get; set; }

        /// <summary>
        /// 角色
        /// </summary>
        [Column(MapType = typeof(int))]
        public Role Role { get; set; }

        //是否禁用
        public bool IsDisable { get; set; } = false;

        //创建时间
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastLoginTime { get; set; }


        //方便UI绑定，（不映射到数据库）
        [Column(IsIgnore = true)]
        public string RoleName => Role switch
        {
            Role.Admin => "管理员",
            Role.Engineer => "工程师",
            Role.Operator => "操作员",
            _ => "未知"
        };
    }

    public enum Role
    {
        [Description("管理员")]
        Admin = 0,
        [Description("工程师")]
        Engineer = 1,
        [Description("操作员")]
        Operator = 2

    }
}
