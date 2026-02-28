using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services.Logs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SmartFill_Monitor.Services
{
    //参数配置的管理：读取、保存配置
     public class ConfigServices
    {
        private const string SettingsFilName = "device-settings.json";
        private static readonly SemaphoreSlim IoLock = new SemaphoreSlim(1, 1);
        public static string GetSettingsPath() => Path.Combine(AppContext.BaseDirectory, SettingsFilName);

        public static async Task<DeviceSettings> LoadDeviceSettingsAsync()
        {
            var path = GetSettingsPath();
            DeviceSettings? settings = null;
            await IoLock.WaitAsync();//进入临界区，等待获取IO锁，确保只有一个线程进行文件操作

            try
            {
                if (File.Exists(path))
                {
                    try
                    {
                        var json = await File.ReadAllTextAsync(path);
                        var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };//设置属性名不分大小写，防止反序列化错误
                        settings = JsonSerializer.Deserialize<DeviceSettings>(json, opt);//反序列化成DeviceSettings类
                        if (settings != null)
                        {
                            LogService.Info($"配置文件加载成功;{path}");
                            return settings;
                        }
                    }
                    catch (JsonException jsonEx)
                    {
                        LogService.Error($"配置文件格式错误，将其重置为默认值;{jsonEx.Message}");
                        BackCorruptFile(path);//备份已经损坏的文件
                    }
                    catch (Exception ex)
                    {
                        LogService.Error($"读取配置文件失败;{ex.Message}");
                    }
                }
                else
                {
                    //提示文件不存在
                    LogService.Warn($"配置文件不存在{path}，将创建默认配置");
                }
            }
            finally
            {
                IoLock.Release();//释放IO锁,允许其他线程进入
                
            }

            if(settings == null)
            {
                //返回默认配置
                settings = new DeviceSettings();
                //保存方法
                await SaveDeviceSettingsAsync(settings);
            }

            return settings;
        }

        public static async Task<bool> SaveDeviceSettingsAsync(DeviceSettings settings)
        {
            if (settings == null) return false;
            var path = GetSettingsPath();
            var tempPath = path + ".tmp";//临时文件路径
            await IoLock.WaitAsync();//等待获取Io锁
            try
            {
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });//序列化成json字符串
                await File.WriteAllTextAsync(tempPath, json);//写入临时文件
                File.Move(tempPath, path,true);//覆盖原文件
                //提示保存成功
                LogService.Info($"配置已保存;");
                return true;
            }catch(Exception ex)
            {
                LogService.Error($"保存配置文件失败",ex);
                return false;
            }
            finally
            {
                IoLock.Release();
                if(File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {

                    }
                    
                }
            }
        }

        public static void BackCorruptFile(string originalPath)
        {
            try
            {
                //生成备份路径
                var backupPath = originalPath + ".currupt."+ DateTime.Now.ToString("yyyyMMddHHmmss");
                File.Copy(originalPath, backupPath, true);//拷贝
                LogService.Warn($"已备份损坏的配置文件{backupPath}");
            }
            catch 
            {

                throw;
            }
        }

    }
}
