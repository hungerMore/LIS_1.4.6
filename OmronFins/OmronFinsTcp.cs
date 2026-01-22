using HslCommunication;
using HslCommunication.Profinet.Omron;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Omron
{
    public delegate void OmronEventHandler(string isReconnect, string msg);
    public delegate void OmronAlarmHandler(string msg);

    public class OmronFinsTcp
    {
        public OmronFinsNet omronFinsNet;
        public string _ip;
        public int _port;

        /// <summary>
        /// 连接状态（与你原来的 BOOL 保持一致）
        /// </summary>
        public bool BOOL = false;

        public OmronEventHandler OmronReconnection; // 重连回调
        public OmronAlarmHandler OmronGiveAlarm;    // 报警回调

        public OmronFinsTcp(string ip, int port)
        {
            _ip = ip;
            _port = port;
            Open();
        }

        #region 连接/重连
        public bool Open()
        {
            try
            {
                BOOL = false;

                omronFinsNet = new OmronFinsNet();
                omronFinsNet.ConnectTimeOut = 3000;
                // 你也可以按现场需要配置：DA1/SA1/DNA/SNA/GCT/ICF 等（这里先保持你原来最小配置）
                omronFinsNet.IpAddress = _ip;
                omronFinsNet.Port = _port;

                OperateResult connect = omronFinsNet.ConnectServer();
                if (connect.IsSuccess)
                {
                    BOOL = true;
                    OmronReconnection?.Invoke("false", "PLC连接成功！");
                    return true;
                }
                else
                {
                    BOOL = false;
                    OmronReconnection?.Invoke("false", $"PLC连接失败：{connect.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                BOOL = false;
                OmronReconnection?.Invoke("false", $"PLC连接异常：{ex.Message}");
                return false;
            }
        }

        public void ConnectCloses()
        {
            try
            {
                omronFinsNet?.ConnectClose();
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
                            OmronReconnection?.Invoke("false", "写入时间不能为负数");
                            return;
                        }

                        await Task.Delay(intervalMs);
                        Open();
                        if (BOOL)
                        {
                            OmronReconnection?.Invoke("true", "与PLC重新链接成功！");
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

        #region 读写基础方法
        public bool ReadBool(string address)
        {
            try
            {
                var r = omronFinsNet.ReadBool(address);
                return r.IsSuccess ? r.Content : false;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return false;
            }
        }

        public bool[] ReadBoolArray(string address, int length)
        {
            try
            {
                var r = omronFinsNet.ReadBool(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteBool(string address, bool value)
        {
            try
            {
                var r = omronFinsNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public byte ReadByte(string address)
        {
            try
            {
                var r = omronFinsNet.ReadInt16(address);
                return r.IsSuccess ? (byte)r.Content : (byte)0;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0;
            }
        }

        public byte[] ReadByteArray(string address, int length)
        {
            try
            {
                int wordLen = (int)Math.Ceiling(length / 2.0);
                var r = omronFinsNet.Read(address, (ushort)wordLen);
                if (!r.IsSuccess) return null;

                byte[] buf = r.Content ?? Array.Empty<byte>();
                return buf.Length <= length ? buf : buf.Take(length).ToArray();
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteByte(string address, byte value)
        {
            try
            {
                var r = omronFinsNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public ushort ReadUInt16(string address)
        {
            try
            {
                var r = omronFinsNet.ReadUInt16(address);
                return r.IsSuccess ? r.Content : (ushort)0;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0;
            }
        }

        public ushort[] ReadUInt16Array(string address, int length)
        {
            try
            {
                var r = omronFinsNet.ReadUInt16(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteUInt16(string address, ushort value)
        {
            try
            {
                var r = omronFinsNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public int ReadInt(string address)
        {
            try
            {
                var r = omronFinsNet.ReadInt32(address);
                return r.IsSuccess ? r.Content : 0;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0;
            }
        }

        public int[] ReadIntArray(string address, int length)
        {
            try
            {
                var r = omronFinsNet.ReadInt32(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }


        public bool WriteInt(string address, int value)
        {
            try
            {
                var r = omronFinsNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public float ReadFloat(string address)
        {
            try
            {
                var r = omronFinsNet.ReadFloat(address);
                return r.IsSuccess ? r.Content : 0f;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return 0f;
            }
        }

        public float[] ReadFloatArray(string address, int length)
        {
            try
            {
                var r = omronFinsNet.ReadFloat(address, (ushort)length);
                return r.IsSuccess ? r.Content : null;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return null;
            }
        }

        public bool WriteFloat(string address, float value)
        {
            try
            {
                var r = omronFinsNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }

        public string ReadString(string address, ushort wordLength)
        {
            try
            {
                var r = omronFinsNet.ReadString(address, wordLength);
                string s = r.IsSuccess ? (r.Content ?? "") : "";
                return s.Replace("\0", "");
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"读取PLC地址：{address}失败");
                return "";
            }
        }

        public bool WriteString(string address, string value)
        {
            try
            {
                var r = omronFinsNet.Write(address, value);
                return r.IsSuccess;
            }
            catch
            {
                OmronGiveAlarm?.Invoke($"写入PLC地址：{address}的值：{value}失败");
                return false;
            }
        }
        #endregion


        #region 订阅读取
        private CancellationTokenSource _cts;
        private object[] _lastValue;
        private int _index = 0;

        /// <summary>
        /// 订阅回调：ValueRead(value, address, type)
        /// </summary>
        public Action<object, string, ReadTypes> ValueRead { get; set; }

        public void SubscriptionRead(List<VariableRead> variableReads, int intervalMs = 10)
        {
            if (variableReads == null || variableReads.Count == 0)
            {
                OmronGiveAlarm?.Invoke("订阅地址数量小于或等于0");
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
                        // 断线：尝试重连（保持和你西门子订阅一致的体验）
                        if (!BOOL)
                        {
                            OmronGiveAlarm?.Invoke("PLC已断开，尝试重连...");
                            Open();
                            await Task.Delay(2000, token);
                            continue;
                        }

                        for (int i = 0; i < variableReads.Count; i++)
                        {
                            _index = i;
                            var vr = variableReads[i];

                            object newValue;
                            lock (omronFinsNet) // 保守起见，和你西门子那份一样加锁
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
                        OmronGiveAlarm?.Invoke($"订阅循环异常，当前订阅地址：{addr}，报错信息：{ex}");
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

                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                OmronGiveAlarm?.Invoke($"读取失败，地址：{vr.ReadAddress}，类型：{vr.TypesRead}，异常：{ex.Message}");
                BOOL = false;
                return null;
            }
        }

        private static bool HasChanged(object oldVal, object newVal, ReadTypes type)
        {
            // 数组深比较；其他用 Equals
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
            // 防止外部引用同一数组导致 lastValue 被改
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
        /// <summary>
        /// 数组长度 / string 读取 wordLength
        /// </summary>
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
    }
}
