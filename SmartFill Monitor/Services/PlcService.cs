using Modbus.Device;
using SmartFill_Monitor.Models;
using SmartFill_Monitor.Services.Logs;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFill_Monitor.Services
{
    /// <summary>
    /// PLC通信服务，用于Modbus rtu串口通信读取数据
    /// 功能包含：
    /// -管理串口，连接断开等操作
    /// -周期性轮询PLC数据并且通过事件公布
    /// -提供一些命令接口给上层调用
    /// 
    /// </summary>
    public static class PlcService
    {
        //串口对象
        private static SerialPort? _serialPort;

        //NModbus4提供的Modbus master接口，用于读取/写入寄存器
        private static IModbusSerialMaster? _modbusMaster;

        //取消令牌源，用于停止后台轮询任务
        private static CancellationTokenSource? _cts;

        //异步锁，确保同时只有一个读写操作正在进行，防止串口冲突
        private static readonly SemaphoreSlim _ioLock = new SemaphoreSlim(1, 1);

        //Modbus 从站ID,通常PLC默认为1
        private const byte SlaveId = 1;
        /// <summary>
        /// 当读取到新的数据时候触发该事件，用于UI层显示
        /// </summary>
        public static event EventHandler<DeviceState>? DataReceived;

        /// <summary>
        /// 当连接状态发生变化时候触发该事件（true已经连上，false表示断开了）
        /// </summary>
        public static event EventHandler<bool> ConnectionChanged;

        //只读属性，表示当前是否已经连接上PLC
        public static bool IsConnected => _serialPort != null && _serialPort.IsOpen;



        /// <summary>
        /// 根据传入的系统设置，建立串口连接对象并且自动连接
        /// </summary>
        /// <param name="settings"></param>
        /// <returns></returns>
        public static async Task Initialize(DeviceSettings settings)
        {
            //先断开旧的连接，防止资源泄露或者重复打开串口
            await DisConnectAsync();

            if(settings is {AutoConnect : true })
            {
                _serialPort = new SerialPort
                {
                    PortName = settings.PorName,
                    BaudRate = settings.BaudRate,
                    DataBits = settings.DataBits,
                    Parity = ParseParity(settings.Parity),//字符串转枚举
                    StopBits = ParseStops(settings.StopBits),
                };

                await ConnectAsync();
            }
        }


        private static Parity ParseParity(string s)=>Enum.TryParse<Parity>(s,true,out var p)? p: Parity.None;

        private static StopBits ParseStops(string s) => Enum.TryParse<StopBits>(s, true, out var stops) ? stops :StopBits.One;



        /// <summary>
        /// 打开串口并且创建Modbus master对象，并且开启后台轮询数据
        /// </summary>
        /// <returns></returns>
        public static async Task ConnectAsync()
        {
            if (_serialPort == null) return;
            if (IsConnected) return;

            try
            {
                _serialPort.Open();

                _modbusMaster = ModbusSerialMaster.CreateRtu(_serialPort);
                _modbusMaster.Transport.ReadTimeout = 1000;//传输超时时间设置为1s
                _modbusMaster.Transport.WriteTimeout = 1000;

                ConnectionChanged?.Invoke(null, true);
                LogService.Info($"PLC连接成功{_serialPort.PortName}");

                _cts = new CancellationTokenSource();
                _ = Task.Run(() => PollDataLoop(_cts.Token));
            }
            catch (Exception ex)
            {
                ConnectionChanged?.Invoke(null, false);
                LogService.Error($"断开串口失败{_serialPort?.PortName}", ex);
            }

            await Task.CompletedTask;//保持签名一致，此处没有其他异步操作，所有直接完成状态
        } 

        /// <summary>
        /// 安全断开并且释放所有资源（取消后台轮询）
        /// </summary>
        /// <returns></returns>
        public static async Task DisConnectAsync()
        {
            //取消后台实时查询任务
            _cts?.Cancel();

            //等待异步锁，防止并发冲突
            await _ioLock.WaitAsync();

            try
            {
                if(_serialPort != null)
                {
                    if(_serialPort.IsOpen) _serialPort.Close();

                    _serialPort.Dispose();

                    _serialPort = null;

                }

                if(_modbusMaster != null)
                {
                    _modbusMaster.Dispose();
                    _modbusMaster = null;
                }
            }
            finally
            {
                //释放锁，允许其他操作继续
                _ioLock.Release();
                //通知订阅者已经断开了
                ConnectionChanged?.Invoke(null, false);
            }
        }


        /// <summary>
        /// 后台轮询循环：持续读取PLC状态并且DataReceived事件公布数据
        /// </summary>
        private static async Task PollDataLoop(CancellationToken token)
        {
            int errCount = 0;
            while(!token.IsCancellationRequested)
            {
                try
                {
                    if(!IsConnected)
                    {
                        await Task.Delay(1000, token);
                        continue;
                    }
                    var state = await ReadStateAsync();
                    errCount = 0;
                    DataReceived?.Invoke(null, state);
                    await Task.Delay(200, token);//200ms轮询间隔
                }
                catch(OperationCanceledException ex)
                {
                    break;//收到取消请求，跳出循环
                }
                catch (Exception ex)
                {
                    errCount++;
                    if(errCount >= 3)
                    {
                        LogService.Warn($"PLC通信异常：{ex.Message}");
                        ConnectionChanged?.Invoke(null, false);
                        errCount = 0;

                    }

                    await Task.Delay(1000, token);//等待一段时间再尝试
                    
                }
            }
        }

        /// <summary>
        /// 从PLC读取当前设备状态并且封装为DeviceState对象返回
        /// </summary>
        /// <returns></returns>
        private static async Task<DeviceState> ReadStateAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (_modbusMaster == null) throw new InvalidOperationException("未连接");

                //1.读取数值区（假设读取10个寄存器）
                ushort[] registers = await _modbusMaster.ReadHoldingRegistersAsync(SlaveId, 0, 10);
                //2.读取条码区（假设从地址10开始读取，长度为10个寄存器）
                const ushort barcodeStart = 10;
                const ushort barcodeLength = 10;
                string barcode = string.Empty;

                try
                {
                    ushort[] barcodeRes = await _modbusMaster.ReadHoldingRegistersAsync(SlaveId, barcodeStart, barcodeLength);
                    barcode = ConvertRegisterToString(barcodeRes);

                    
                }
                catch (Exception ex)
                {
                    LogService.Warn($"读取条码失败{ex.Message}");
                    
                }

                return new DeviceState
                {
                    ActualCount = registers[ModbusConfigHelper.ActualCount],
                    TargetCount = registers[ModbusConfigHelper.TargetCount],
                    //温度和时间类数据假设需要除以100得到实际值
                    CurrentTemp = registers[ModbusConfigHelper.CurrentTemp]/100.0,
                    SettingTemp = registers[ModbusConfigHelper.SettingTemp] / 100.0,
                    RunningTime = registers[ModbusConfigHelper.RunningTime] / 100.0,
                    CurrentCycleTime = registers[ModbusConfigHelper.CurrentCycleTime] / 100.0,
                    StandardCycleTime = registers[ModbusConfigHelper.StandardCycleTime] / 100.0,
                    LiquidLevel = registers[ModbusConfigHelper.LiquidLevel] / 100.0,
                    ValueOpen = registers[ModbusConfigHelper.ValueOpen] == 1,//数字1表示打开阀门，0为关闭阀门
                    BarCode = barcode
                };
            }

            finally
            {
                _ioLock.Release();
            }
        }


        private static string ConvertRegisterToString(ushort[] regs)
        {
            //空检查
            if (regs == null || regs.Length == 0) return string.Empty;

            List<byte> bytes = new List<byte>();
            foreach(var reg in regs)
            {
                //如果寄存器为0，常用设备将0作为字符串结束，直接结束解析
                if (reg == 0) break;

                byte high = (byte)(reg >> 8);//high为寄存器的高8位(高字节)
                byte low = (byte)(reg & 0xff);//low为寄存器的低8位（低字节）

                if(high != 0) bytes.Add(high);
                if (low != 0) bytes.Add(low);
            }
            //安装ASCII解码字节序列化为字符串，并且去掉两端留白
            return Encoding.ASCII.GetString(bytes.ToArray()).Trim();
        }

        /// <summary>
        /// 向PLC写入命令
        /// </summary>
        /// <param name="command"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static async Task WriteCommandAsync(string command,bool value)
        {
            ushort address = command == "Start" ? (ushort)1 : (ushort)2;
            await _ioLock.WaitAsync();
            try
            {
                if (_modbusMaster == null) return;
                await _modbusMaster.WriteSingleCoilAsync(SlaveId, address, value);
                LogService.Info($"写入指令：{command} = {value}");
            }
            catch (Exception ex)
            {

               LogService.Error($"写入指令失败：{command} = {value}",ex);
            }
            finally
            {
                _ioLock.Release();//最终确保释放IO锁

            }
        }

        /// <summary>
        /// 获得计算机可用串口列表
        /// </summary>
        /// <returns></returns>
        public static string[] GetAvailablePorts()=>SerialPort.GetPortNames();
    }
}
