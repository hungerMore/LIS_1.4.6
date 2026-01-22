using HslCommunication;
using HslCommunication.Profinet.AllenBradley;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TsLib;

namespace AbEipPLC
{
    public delegate void AbEventHandler(string isReconnect, string msg);
    public delegate void AbAlarmHandler(string msg);

    /// <summary>
    /// AB PLC
    /// </summary>
    public class AbEipTcp
    {
        public AllenBradleyNet allenBradleyNet;
        public string _ip;
        public int _port;
        public byte _slot;

        /// <summary>
        /// 连接状态
        /// </summary>
        public bool BOOL = false;

        public AbEventHandler AbReconnection; // 重连回调
        public AbAlarmHandler AbGiveAlarm;    // 报警回调

        public AbEipTcp(string ip, int port = 44818, byte slot = 0)
        {
            _ip = ip;
            _port = port;
            _slot = slot;
            Open();
        }

        #region 连接/重连
        public bool Open()
        {
            try
            {
                BOOL = false;

                // AB EtherNet/IP
                allenBradleyNet = new AllenBradleyNet
                {
                    IpAddress = _ip,
                    Port = _port,
                    Slot = _slot,
                    ConnectTimeOut = 3000
                };

                OperateResult connect = allenBradleyNet.ConnectServer();
                if (connect.IsSuccess)
                {
                    BOOL = true;
                    AbReconnection?.Invoke("false", "PLC连接成功！");
                    return true;
                }
                else
                {
                    BOOL = false;
                    AbReconnection?.Invoke("false", $"PLC连接失败：{connect.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                BOOL = false;
                AbReconnection?.Invoke("false", $"PLC连接异常：{ex.Message}");
                return false;
            }
        }

        public void ConnectCloses()
        {
            try
            {
                allenBradleyNet?.ConnectClose();
            }
            catch { }
            finally
            {
                BOOL = false;
            }
        }

        /// <summary>
        /// 按指定间隔重连（ms）
        /// </summary>
        public async void ContinueConnection(int intervalMs = 3000)
        {
            await Task.Run(async () =>
            {
                while (!BOOL)
                {
                    try
                    {
                        if (intervalMs < 0)
                        {
                            AbReconnection?.Invoke("false", "写入时间不能为负数");
                            return;
                        }

                        await Task.Delay(intervalMs);
                        Open();
                        if (BOOL)
                        {
                            AbReconnection?.Invoke("true", "与PLC重新链接成功！");
                            return;
                        }
                    }
                    catch
                    {
                        // 忽略，继续循环
                    }
                }
            });
        }
        #endregion

        #region 读写基础方法（AB：address = TagName）
        public bool ReadBool(string address)
        {
            try
            {
                var r = allenBradleyNet.ReadBool(address);
                return r.IsSuccess ? r.Content : false;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return false;
            }
        }

        public bool[] ReadBoolArray(string address, int length)
        {
            try
            {
                var r = allenBradleyNet.ReadBool(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteBool(string address, bool value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public byte ReadByte(string address)
        {
            try
            {
                // 适用 SINT / USINT 类型 Tag
                var r = allenBradleyNet.ReadByte(address);
                return r.IsSuccess ? r.Content : (byte)0;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0;
            }
        }

        public byte[] ReadByteArray(string address, int length)
        {
            try
            {
                // 适用 SINT[] / BYTE[] 之类数组 Tag（按 byte 数读取）
                var r = allenBradleyNet.Read(address, (ushort)length);
                return r.IsSuccess ? (r.Content ?? Array.Empty<byte>()) : null;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteByte(string address, byte value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public ushort ReadUInt16(string address)
        {
            try
            {
                var r = allenBradleyNet.ReadUInt16(address);
                return r.IsSuccess ? r.Content : (ushort)0;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0;
            }
        }

        public ushort[] ReadUInt16Array(string address, int length)
        {
            try
            {
                var r = allenBradleyNet.ReadUInt16(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteUInt16(string address, ushort value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);   
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public bool Writeshort(string address, short value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public int ReadInt(string address)
        {
            try
            {
                var r = allenBradleyNet.ReadInt32(address);
                return r.IsSuccess ? r.Content : 0;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");   
                return 0;
            }
        }

        public int[] ReadIntArray(string address, int length)
        {
            try
            {
                var r = allenBradleyNet.ReadInt32(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteInt(string address, int value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public float ReadFloat(string address)
        {
            try
            {
                var r = allenBradleyNet.ReadFloat(address);
                return r.IsSuccess ? r.Content : 0f;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0f;
            }
        }

        public float[] ReadFloatArray(string address, int length)
        {
            try
            {
                var r = allenBradleyNet.ReadFloat(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteFloat(string address, float value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        /// <summary>
        /// AB 字符串建议用 STRING 类型 Tag（Logix STRING），HSL 的 ReadString/Write 可用时直接用。
        /// 若现场是 SINT[] 存字符串，则用 address + wordLength/byteLength 的方式读写更合适。
        /// </summary>
        public string ReadString(string address, ushort wordLength)
        {
            try
            {
                var r = allenBradleyNet.ReadString(address, wordLength);
                string s = r.IsSuccess ? (r.Content ?? "") : "";
                return s.Replace("\0", "");
            }
            catch
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return "";
            }
        }

        public bool WriteString(string address, string value)
        {
            try
            {
                var r = allenBradleyNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public string ReadLogixString(string tag, Encoding encoding = null)
        {
            encoding ??= Encoding.ASCII;

            try
            {
                // 1) 读 LEN（Logix STRING 的标准成员）
                var lenRes = allenBradleyNet.ReadInt32($"{tag}.LEN");
                if (!lenRes.IsSuccess)
                {
                    AbGiveAlarm?.Invoke($"读取PLC地址：{tag}.LEN失败：{lenRes.Message}");
                    return "";
                }

                int len = lenRes.Content;
                if (len <= 0) return "";

                // 2) 读 DATA
                var dataRes = allenBradleyNet.Read($"{tag}.DATA[0]", (ushort)len);
                if (!dataRes.IsSuccess)
                {
                    AbGiveAlarm?.Invoke($"读取PLC地址：{tag}.DATA[0]失败：{dataRes.Message}");
                    //LogHelper.Event_LogShow("##读取PLC地址" + "ReadLogixString失败", IsShowInUi: true);
                    return "";
                }

                return encoding.GetString(dataRes.Content, 0, len);
            }
            catch (Exception ex)
            {
                AbGiveAlarm?.Invoke($"读取PLC地址：{tag}失败：{ex.Message}");
                //LogHelper.Event_LogShow("##PLC地址"  + "ReadLogixString写入失败值" + tag, IsShowInUi: true);
                return "";
            }
        }

        public bool WriteLogixString(string tag, string value, int maxDataLength = 82, Encoding encoding = null)
        {
            encoding ??= Encoding.ASCII;
            value ??= "";

            try
            {
                // 1) 编码成字节（AB现场一般 ASCII；如果你们写的是UTF-8/GBK再改）
                byte[] bytes = encoding.GetBytes(value);

                // 2) 截断到最大长度（Logix STRING 默认 DATA[82]，也可能是别的）
                int len = Math.Min(bytes.Length, maxDataLength);

                // 3) 先写 LEN
                var wLen = allenBradleyNet.Write($"{tag}.LEN", len);
                LogHelper.Event_LogShow("##当前WriteLogixString地址为" + tag + "，写入的值为：" + value, IsShowInUi: true);
                if (!wLen.IsSuccess)
                {
                    AbGiveAlarm?.Invoke($"写入PLC地址：{tag}.LEN失败：{wLen.Message}");
                    return false;
                }

                // 4) 写 DATA（先清空再写更稳，避免旧尾巴残留）
                // 4.1 清空 DATA[0..max-1]
                var clear = allenBradleyNet.Write($"{tag}.DATA[0]", new byte[maxDataLength]);
                if (!clear.IsSuccess)
                {
                    AbGiveAlarm?.Invoke($"清空PLC地址：{tag}.DATA失败：{clear.Message}");
                    return false;
                }

                // 4.2 写入实际内容
                if (len > 0)
                {
                    var wData = allenBradleyNet.Write($"{tag}.DATA[0]", bytes.Take(len).ToArray());
                    if (!wData.IsSuccess)
                    {
                        AbGiveAlarm?.Invoke($"写入PLC地址：{tag}.DATA失败：{wData.Message}");
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                AbGiveAlarm?.Invoke($"写入PLC地址：{tag}失败：{ex.Message}");
                return false;
            }
        }
        #endregion

        #region 订阅读取
        private CancellationTokenSource _cts;
        private object[] _lastValue;
        private int _index = 0;

        /// <summary>
        /// 订阅回调
        /// </summary>
        public Action<object, string, ReadTypes> ValueRead { get; set; }

        public void SubscriptionRead(List<VariableRead> variableReads, int intervalMs = 10)
        {
            if (variableReads == null || variableReads.Count == 0)
            {
                AbGiveAlarm?.Invoke("订阅地址数量小于或等于0");
                return;
            }

            _lastValue = new object[variableReads.Count];
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        // 断线：尝试重连
                        if (!BOOL)
                        {
                            AbGiveAlarm?.Invoke("PLC已断开，尝试重连...");
                            Open();
                            await Task.Delay(2000, token);
                            continue;
                        }

                        for (int i = 0; i < variableReads.Count; i++)
                        {
                            _index = i;
                            var vr = variableReads[i];

                            object newValue;
                            lock (allenBradleyNet) // 保守：防止并发读写冲突
                            {
                                newValue = ReadByType(vr);
                            }

                            if (newValue == null) continue;

                            if (_lastValue[i] == null || HasChanged(_lastValue[i], newValue, vr.TypesRead))
                            {
                                _lastValue[i] = CloneIfNeeded(newValue);
                                ValueRead?.Invoke(newValue, vr.ReadAddress, vr.TypesRead);
                            }
                        }

                        await Task.Delay(intervalMs, token);
                    }
                    catch (Exception ex)
                    {
                        string addr = (variableReads != null && variableReads.Count > _index) ? variableReads[_index].ReadAddress : "";
                        AbGiveAlarm?.Invoke($"订阅循环异常，当前订阅地址：{addr}，报错信息：{ex}");
                        BOOL = false; // 让下一轮进入重连
                        await Task.Delay(1000, token);
                    }
                }
            }, token);
        }

        public void StopSubscription()
        {
            _cts?.Cancel();
            _cts = null;
        }

        private object ReadByType(VariableRead vr)
        {
            try
            {
                switch (vr.TypesRead)
                {
                    case ReadTypes.ReadBool:
                        return ReadBool(vr.ReadAddress);

                    case ReadTypes.ReadBoolArray:
                        return ReadBoolArray(vr.ReadAddress, int.Parse(vr.StringLength));

                    case ReadTypes.ReadByte:
                        return ReadByte(vr.ReadAddress);

                    case ReadTypes.ReadByteArray:
                        return ReadByteArray(vr.ReadAddress, int.Parse(vr.StringLength));

                    case ReadTypes.ReadUInt16:
                        return ReadUInt16(vr.ReadAddress);

                    case ReadTypes.ReadUInt16Array:
                        return ReadUInt16Array(vr.ReadAddress, int.Parse(vr.StringLength));

                    case ReadTypes.ReadInt:
                        return ReadInt(vr.ReadAddress);

                    case ReadTypes.ReadIntArray:
                        return ReadIntArray(vr.ReadAddress, int.Parse(vr.StringLength));

                    case ReadTypes.ReadFloat:
                        return ReadFloat(vr.ReadAddress);

                    case ReadTypes.ReadFloatArray:
                        return ReadFloatArray(vr.ReadAddress, int.Parse(vr.StringLength));

                    case ReadTypes.ReadString:
                        return ReadString(vr.ReadAddress, ushort.Parse(vr.StringLength));

                    case ReadTypes.ReadLogixString:
                        return ReadLogixString(vr.ReadAddress);

                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                AbGiveAlarm?.Invoke($"读取失败，地址：{vr.ReadAddress}，类型：{vr.TypesRead}，异常：{ex.Message}");
                BOOL = false;
                return null;
            }
        }

        private static bool HasChanged(object oldVal, object newVal, ReadTypes type)
        {
            switch (type)
            {
                case ReadTypes.ReadBoolArray:
                    return !((bool[])oldVal).SequenceEqual((bool[])newVal);

                case ReadTypes.ReadByteArray:
                    return !((byte[])oldVal).SequenceEqual((byte[])newVal);

                case ReadTypes.ReadUInt16Array:
                    return !((ushort[])oldVal).SequenceEqual((ushort[])newVal);

                case ReadTypes.ReadIntArray:
                    return !((int[])oldVal).SequenceEqual((int[])newVal);

                case ReadTypes.ReadFloatArray:
                    return !((float[])oldVal).SequenceEqual((float[])newVal);

                default:
                    return !Equals(oldVal, newVal);
            }
        }

        private static object CloneIfNeeded(object val)
        {
            if (val is bool[] b) return b.ToArray();
            if (val is byte[] bb) return bb.ToArray();
            if (val is ushort[] u16) return u16.ToArray();
            if (val is int[] i32) return i32.ToArray();
            if (val is float[] f) return f.ToArray();
            return val;
        }
        #endregion
    }

    public class VariableRead
    {
        public string ReadAddress;
        public ReadTypes TypesRead;
        public string StringLength;
    }

    public enum ReadTypes
    {
        ReadBool,
        ReadBoolArray,
        ReadByte,
        ReadByteArray,
        ReadUInt16,
        ReadUInt16Array,
        ReadInt,
        ReadIntArray,
        ReadFloat,
        ReadFloatArray,
        ReadString,
        ReadLogixString,
    }
}
