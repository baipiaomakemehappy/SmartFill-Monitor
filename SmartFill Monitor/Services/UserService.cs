using HandyControl.Controls;
using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services.Logs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace SmartFill_Monitor.Services
{
    public static class UserService
    {
        //用于密码加盐的固定字符串
        private const string StaticSalt = "MySuperSecretSalt_2026!@#";

        /// <summary>
        /// 登录状态发生改变的事件
        /// </summary>
        public static event Action<User?>? LoginStateChanged;

        private static User? _currentUser;
        public static User? CurrentUser
        {
            get => _currentUser;
            private set
            {
                if(_currentUser != value)
                {
                    _currentUser = value;
                    LoginStateChanged?.Invoke(_currentUser);
                }
            }
        }
        /// <summary>
        /// 初始化默认用户，只调用异常
        /// </summary>
        /// <returns></returns>
        public static async Task InitializeAsync()
        {
            try
            {
                bool hasUser = await DBProvider.Fsql.Select<User>().AnyAsync();
                if (!hasUser)
                {
                    var now = DateTime.Now;
                    var users = new List<User>
                    {
                        new User()
                        {
                            Username = "admin",
                            PasswordHash = HashPassword("admin"),
                            Role = Role.Admin,
                            CreatedAt = now,
                        },
                        new User()
                        {
                            Username = "engineer",
                            PasswordHash = HashPassword("engineer"),
                            Role = Role.Engineer,
                            CreatedAt = now,
                        }

                    };

                    var affrows = await DBProvider.Fsql.Insert(users).ExecuteAffrowsAsync();
                    if(affrows == 2)
                    {
                        LogService.Info("系统初始化：创建默认用户成功");

                    }
                    else
                    {
                        throw new Exception("创建失败");
                    }
                }

            }
            catch (Exception ex)
            {

                LogService.Error("系统初始化用户失败",ex);
            }
        }

        /// <summary>
        /// 验证用户登录凭证
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public static async Task<bool> AuthenticateAsync(string userName,string password)
        {
            if(string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
            {
                return false;
            }

            try
            {
                var user = await DBProvider.Fsql.Select<User>()
                    .Where(u => u.Username == userName)
                    .FirstAsync();

                if (user == null) return false;
                var inputHash = HashPassword(password);
                bool isValid = string.Equals(inputHash, user.PasswordHash, StringComparison.Ordinal);
                if(isValid)
                {
                    CurrentUser = user;
                    LogService.Info($"用户登录成功：{userName}");
                }
                else
                {
                    LogService.Warn($"用户{userName}尝试登录失败，密码错误");
                }
                return isValid;
            }
            catch (Exception ex)
            {

                LogService.Error("用户登录验证失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 用户登出
        /// </summary>
        /// <returns></returns>
        public static Task LogoutAsync()
        {
            if(CurrentUser != null)
            {
                LogService.Info($"用户{CurrentUser.Username}登出");
                CurrentUser = null;
            }

            return Task.CompletedTask;

        }

        /// <summary>
        /// 创建新用户并且保存到数据库
        /// </summary>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <param name="role"></param>
        /// <param name="displayName"></param>
        /// <returns></returns>
        public static async Task CreateUserAsync(string username,string password,Role role,string displayName = "")
        {
            if(string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("用户名和密码不能为空");
            }

            //检查用户名是否存在
            bool exists = await DBProvider.Fsql.Select<User>()
               .Where(u => u.Username == username)
               .AnyAsync();

            if(exists)
            {
                throw new InvalidOperationException($"用户{username}已存在");
            }

            var user = new User
            {
                Username = username,
                PasswordHash = HashPassword(password),
                Role = role,
                CreatedAt = DateTime.Now,
            };

            await DBProvider.Fsql.Insert<User>().ExecuteAffrowsAsync();
            LogService.Info($"创建新用户：{username}");
        }

        /// <summary>
        /// 获取所有用户列表
        /// </summary>
        /// <returns></returns>
        public static async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                return await DBProvider.Fsql.Select<User>()
                    .OrderBy(u => u.Username)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                LogService.Error("获取所有用户列表失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 对明文密码进行哈希并且返回十六进制大小写字符串
        /// </summary>
        /// <param name="password"></param>
        /// <returns></returns>
        private static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return string.Empty;
            string raw = password + StaticSalt;

            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));

            //优化容量
            var sb = new StringBuilder( bytes.Length * 2 );
            foreach (var b in bytes)
            {
                sb.Append( b.ToString( "X2" ) );
            }

            return sb.ToString();

        }
    }
}
