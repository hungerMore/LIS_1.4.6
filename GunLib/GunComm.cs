using GunLib.Guns;
using GunLib.RivetingGuns;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TsLib
{
    public static class GlobalData
    {
        public static PublicData publicData { get; } = PublicData.Instance;

        /// <summary>
        /// 电枪型号list（常用作ItemsSource，因此每次都返回一个新的实例）
        /// </summary>
        public static List<string> GunTypeList => new() { "Atlas PF4000", "Atlas PF600", "Atlas PF6000", "Hantas MDC26", "Desoutter CVI3", "Danikor PTC DSH", "Aet HMA2541N", "Rexroth Sys350", "Epress MelsecMC", "Tipen SiemensS7", "Amt", "Yannes", "IngersollRand QCXD" , "LIYOUTEC" };
    }

    //电枪信息参数
    public struct Gun_Info
    {
        public int GunID;//电枪编号
        public string Type;//
        public string Mode;//电枪型号
        public bool b_Com;//通讯方式
        public int P_Set;//P_Set_NU
        public string Str_IP;//网口IP
        public int Port;//端口号
        public string Str_Com; //串口号
        public string Str_Baud;//波特率
        public string Color_box;
    }

    public class Gun_Result
    {
        public int Gun_ID = -1;
        public string str_Result = "";
        public bool b_Result = false;
        public double d_toruqe = 0;
        public double d_angle = 0;
        public int P_set = 0;
        public bool b_StartWork = false;
        public bool b_Rev = false;
    }

    class TimeOutSocket
    {
        private static bool IsConnectionSuccessful = false;
        private static Exception socketexception;
        private static ManualResetEvent TimeoutObject = new ManualResetEvent(false);

        public static Socket Connect(IPEndPoint remoteEndPoint, int timeoutMSec)
        {
            TimeoutObject.Reset();
            socketexception = null;

            string serverip = Convert.ToString(remoteEndPoint.Address);
            int serverport = remoteEndPoint.Port;
            //TcpClient tcpclient = new TcpClient();
            Socket tcpclient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);//创建客户端

            tcpclient.BeginConnect(serverip, serverport,
                new AsyncCallback(CallBackMethod), tcpclient);

            if (TimeoutObject.WaitOne(timeoutMSec, false))
            {
                if (IsConnectionSuccessful)
                {
                    return tcpclient;
                }
                else
                {
                    throw socketexception;
                }
            }
            else
            {
                tcpclient.Close();
                throw new TimeoutException("TimeOut Exception");
            }
        }
        private static void CallBackMethod(IAsyncResult asyncresult)
        {
            try
            {
                IsConnectionSuccessful = false;
                Socket tcpclient = asyncresult.AsyncState as Socket;

                if (tcpclient != null)
                {
                    tcpclient.EndConnect(asyncresult);
                    IsConnectionSuccessful = true;
                }
            }
            catch (Exception ex)
            {
                IsConnectionSuccessful = false;
                socketexception = ex;
            }
            finally
            {
                TimeoutObject.Set();
            }
        }
    }

    public class Character_string_字符串
    {
        /// <summary>
        /// 将ascll字符串编码为16进制字符串
        /// </summary>
        /// <param name="inputStr">待編碼的字符串</param>
        /// <param name="encoding">字符編碼</param>
        /// <returns></returns>
        public static string AscllToHexStr(string inputStr, Encoding encoding)
        {
            byte[] tembyte = encoding.GetBytes(inputStr);
            StringBuilder sb = new StringBuilder();
            foreach (byte item in tembyte)
            {
                sb.AppendFormat("{0:X2}", item);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 將16進制字符串解密,即16进制转ascll
        /// </summary>
        /// <param name="decryptString">待解密字符串</param>
        /// <param name="encoding">字符編碼</param>
        /// <returns></returns>
        public static string HexStrToAscll(string decryptStr, Encoding encoding)
        {
            decryptStr = decryptStr.Replace(" ", "");//空格缩掉
            decryptStr = decryptStr.Replace("\r\n", "");//取消回车换行
            string txt16 = decryptStr;
            byte[] inputByteArray = new byte[txt16.Length / 2];
            for (int i = 0; i < inputByteArray.Length; i++)
            {
                inputByteArray[i] = Convert.ToByte(txt16.Substring(i * 2, 2), 16);
            }
            return encoding.GetString(inputByteArray);
        }

        /// <summary>
        /// 十六进制字符串编码成字节数组（十进制显示）方便通讯发送，将普通字符串当作十六进制字符串发送
        /// </summary>
        /// <param name="hs"></param>
        /// <returns></returns>
        public static byte[] HexStrToBytes_按16进制字符串处理(string hs)
        {
            byte[] ret = { 0 };

            if (hs == null) return ret;

            string s = "";
            hs = hs.Replace(" ", "");
            if (hs.Length == 0)
            {
                //System.Windows.Forms.MessageBox.Show("数据长度为0");
                // Param.OnShowMessageBoxCallBack.Invoke("数据长度为0");
                return ret;
            }
            if (hs.Length % 2 != 0)
            {
                //System.Windows.Forms.MessageBox.Show("数据长度为奇数");
                //Param.OnShowMessageBoxCallBack.Invoke("数据长度为奇数");
                return ret;
            }
            for (int i = 0; i < hs.Length / 2; i++)
            {
                s += hs.Substring(2 * i, 2) + " ";
            }
            hs = s;
            string[] strArr = hs.Trim().Split(' ');
            byte[] b = new byte[strArr.Length];
            //逐个字符变为16进制字节数据
            for (int i = 0; i < strArr.Length; i++)
            {
                b[i] = Convert.ToByte(strArr[i], 16);
            }
            //按照指定编码将字节数组变为字符串
            return b;
        }

        /// <summary>
        /// 字节数组转16进制字符串显示,同labview的十六进制显示
        /// </summary>
        /// <param name="my_bt"></param>
        /// <returns></returns>
        public static string BytesToHexStr_转化为16进制显示(byte[] my_bt)
        {
            string s = "";
            foreach (byte b in my_bt)
            {
                string h = Convert.ToString(Convert.ToInt32(b.ToString()), 16);
                if (h.Length < 2) h = "0" + h;
                s += h;
            }
            return s.ToUpper();
        }
    }
    public class ByteDataWithInfo
    {
        public int index;
        public DateTime time;
        public CommuType commuType;
        public byte[] data;
        public Guid guid;

        public ByteDataWithInfo() { }
        public ByteDataWithInfo(byte[] data1)
        {
            this.index = -1;
            this.time = DateTime.Now;
            this.commuType = CommuType.连接;
            this.data = data1;
        }
        //public ByteDataWithInfo(int index1,DateTime time1, CommuType commuType1, byte[] data1)
        //{
        //    this.index = index1;
        //    this.time = time1;
        //    this.commuType = commuType1;
        //    this.data = data1;
        //    this.starttime = this.time;
        //}
        public ByteDataWithInfo(int index1, DateTime time1, CommuType commuType1, byte[] data1, Guid guid1)
        {
            this.index = index1;
            this.time = time1;
            this.commuType = commuType1;
            this.data = data1;
            this.guid = guid1;
        }
        public ByteDataWithInfo Clone()
        {
            return new ByteDataWithInfo(index, time, commuType, (byte[])data.Clone(), guid);
        }
    }

    public enum CommuType
    {
        是否到位计算结束,
        到位加入消息队列,
        实际发送解枪,
        实际发送锁枪,
        // 解或锁枪,
        不到位加入消息队列,
        实际发送其他,
        接收信息,
        切换pset加入消息队列,
        发送切换pset,
        回复加入消息队列,
        连接
    }

    public class GunInstance
    {
        private Gun? m_gun = null;
        private bool bControl = true;

        //public GunInstance(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
        public GunInstance(Gun_Info info)
        {
            if (info.Type == "Dummy V1")
            {
                m_gun = new DummyGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Atlas PF4000" || info.Type == "Atlas PF600")
            {
                m_gun = new AtlasGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Atlas PF6000")
            {
                m_gun = new AtlasPF6000Gun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "IngersollRand QCXD")
            {
                m_gun = new IngersollRandGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Desoutter CVI3")
            {
                m_gun = new DesoutterGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Hantas MDC26")
            {
                m_gun = new HantasGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Danikor PTC DSH")
            {
                m_gun = new DanikorGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Aet HMA2541N")
            {
                m_gun = new AetGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Rexroth Sys350")
            {
                m_gun = new RexrothGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Epress MelsecMC")
            {
                m_gun = new EpressGun_MelsecMC(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Tipen SiemensS7")
            {
                m_gun = new TipenGun_SiemensS7(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Amt")
            {
                m_gun = new AmtGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if (info.Type == "Yannes")
            {
                m_gun = new Yannes(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else if(info.Type == "LIYOUTEC")
            {
                m_gun = new LIYOUTECGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
            }
            else
            {
                //m_gun = new DummyGun(info.GunID, info.Type, info.Mode, info.P_Set.ToString(), info.Str_IP, info.Port, info.Str_Com, info.Str_Baud);
                m_gun = null;
                LogHelper.Event_LogShow("非法的电枪型号!", IsShowInUi: true, LogLevel.Error);
            }
        }

        public void SetControlFlag(bool control)
        {
            bControl = control;
        }

        public void Open(bool enableLog)
        {
            if (m_gun != null)
            {
                m_gun.Open();

                if (enableLog)
                {
                    m_gun.SaveMessage(enableLog);
                }

                if (!bControl)
                {
                    m_gun.Enable();
                }
            }
        }

        public void Close()
        {
            if (m_gun != null)
            {
                m_gun.Close();
            }
        }

        public void Enable(int index = -1)
        {
            if (!bControl)
            {
                return;
            }

            if (m_gun != null)
            {
                m_gun.Enable(index);
            }
        }

        public void Disable(int index = -1)
        {
            if (!bControl)
            {
                return;
            }

            if (m_gun != null)
            {
                m_gun.Disable(index);
            }
        }

        public void SetPset(string id)
        {
            if (m_gun != null)
            {
                m_gun.SetPset(id);
            }
        }

        public List<string> GetPsetList()
        {
            List<string> list = new List<string>();
            if (m_gun != null)
            {
                return m_gun.GetPsetList();
            }

            return list;
        }

        public bool GetPsetStatus()
        {
            if (m_gun != null)
            {
                if (m_gun.IsCom)
                {
                    return true;
                }
                else
                {
                    return m_gun.GetPsetStatus();
                }
            }

            return false;
        }

        public bool GetStatus()
        {
            if (m_gun != null)
            {
                return m_gun.GetStatus();
            }

            return false;
        }

        public List<ByteDataWithInfo> GetCommuList()
        {
            List<ByteDataWithInfo> list = new List<ByteDataWithInfo>();
            if (m_gun != null)
            {
                return m_gun.gCommuList;
            }

            return list;
        }

        public static bool IsSupportGunOffset(string type)
        {
            if (type == "Desoutter CVI3"|| type == "Atlas PF6000" || type == "IngersollRand QCXD")
            {
                return true;
            }

            return false;
        }
    }
}
