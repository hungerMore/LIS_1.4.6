using System.Text;
using System.Net.Sockets;
using System.Net;
using EasyModbus;
using System.Text.RegularExpressions;

namespace TsLib
{
    public class DanikorGun : Gun
    {
        public Socket? client;
        PublicData publicData = GlobalData.publicData;
        public bool b_GunConnect = false;
        public Queue<byte[]> q_bytes = new Queue<byte[]>();    //用来存储发送的指令
        public List<byte[]> Pres_Mset_Id = new List<byte[]>{ Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3130 3030 3030 2020 2020 2020 2020 00"),
        Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3330 3030 3130 2020 2020 2020 2020 00")};//加载程序号
        public Thread? t_TSp = null;//电枪线程
        public byte[]? read;
        public Mutex log_mutex = new Mutex();
        public byte[] now_status = { 0 };    //记录当前是使能还是使不能
        public byte[] enable_cmd = Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 0B 52 30 33 30 31 30 30 31 3D 34 3B 03");
        public byte[] unable_cmd = Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 0B 52 30 33 30 31 30 30 31 3D 33 3B 03");
        int indext = 0;
        public bool b_Connect = false;
        public bool Ok_Ng = false;//反馈结果信息
        public int pset_num = 0;
        public string? studus_now;//电枪当前状态
        public bool no_msg = false;

        object obj_Modbus = new object();
        ModbusClient? modbusClient;
        Thread? ComThread;
        int i_open = 0;

        bool receive_enable = false;

        static System.Timers.Timer timer_keepalive = null;

        public DanikorGun(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
            : base(id, name, conn_mode, default_pset, net_ip, net_port, serial_port, serial_baud)
        { }

        public override void SaveMessage(bool enable)
        {
            save_protocol_message = enable;
        }

        public override void Open()
        {
            if (!b_GunConnect)
            {
                Tcp_client_Run(IP, NetPort);
            }

            if (b_GunConnect)
            {
                Disable();
            }
        }

        public override void Close()
        {
            if (b_GunConnect)
            {
                if (t_TSp != null)
                {
                    receive_enable = false;
                    t_TSp.Join();
                }
                if (client != null)
                {
                    client.Close();
                }

                if (timer_keepalive != null)
                {
                    if (timer_keepalive.Enabled)
                    {
                        timer_keepalive.Stop();
                    }
                }

                b_GunConnect = false;
            }
        }

        public override void Enable(int i)
        {
            if (b_GunConnect)
            {
                q_bytes.Enqueue(enable_cmd);
                LogHelper.Event_LogShow("打开电枪" + ID.ToString() + "使能");
            }
            else
            {
                LogHelper.Event_LogShow("电枪" + ID.ToString() + " 没有连接，不能打开使能");
            }
        }

        public override void Disable(int index = -1)
        {
            if (b_GunConnect)
            {
                q_bytes.Enqueue(unable_cmd);
                LogHelper.Event_LogShow("关闭电枪" + ID.ToString() + "使能");
            }
            else
            {
                LogHelper.Event_LogShow("电枪" + ID.ToString() + " 没有连接，不能关闭使能");
            }
        }

        public override void SetPset(string id)
        {
            try
            {
                //Console.WriteLine("pset_id_current: {0}", id);
                //lock (Obj_)
                //{
                //    LogHelper.Event_LogShow("设置电枪" + ID.ToString() + "打开P_Set：" + id);
                //}
                //byte[] byteArray = System.Text.Encoding.Default.GetBytes(id);
                //int asciicode = (int)(byteArray[0]);

                //string ASCIIstr = asciicode.ToString("x8").Remove(0, 6);

                //Console.WriteLine("ascii str: " + ASCIIstr);
                //string cmd = "30 30 32 33 30 30 31 38  30 30 31 30 20 20 20 20 30 30 20 20 30 30 " + ASCIIstr + "00";

                //sendCmd(cmd);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("设置电枪" + ID.ToString() + "控制程序编号报错：" + ex.ToString());
            }
        }

        public override List<string> GetPsetList()
        {
            //if (defaultPsetList.Count() == 0)
            //{
            //    defaultPsetList.Add("1");
            //    defaultPsetList.Add("2");
            //}

            return defaultPsetList;
        }

        public override bool GetStatus()
        {
            return b_GunConnect;
        }

        public void sendCmd(string cmd)
        {
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理(cmd));
        }

        public List<int> indexOf(byte[] data, byte[] pattern)
        {
            List<int> matchedPos = new List<int>();

            if (data.Length == 0 || data.Length < pattern.Length) return matchedPos;

            int end = data.Length - pattern.Length;
            bool matched = false;

            for (int i = 0; i <= end; i++)
            {
                for (int j = 0; j < pattern.Length || !(matched = (j == pattern.Length)); j++)
                {
                    if (data[i + j] != pattern[j]) break;
                }

                if (matched)
                {
                    matched = false;
                    matchedPos.Add(i);
                }
            }

            return matchedPos;
        }

        public bool array_是否相等(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            bool c = true;
            for (int i = 0; i < a.Length; i++)
            {
                c = c && a[i] == b[i];
                if (c == false) break;
            }
            return c;
        }
        public void InitTimer()
        {
            int interval = 2000;
            timer_keepalive = new System.Timers.Timer(interval);
            timer_keepalive.AutoReset = true;
            timer_keepalive.Enabled = true;
            timer_keepalive.Elapsed += new System.Timers.ElapsedEventHandler(TimerKeepAliveUp);
        }
        private void TimerKeepAliveUp(object sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                sendKeepAlive();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("发送心跳包失败，错误信息:" + ex.Message);
                //publicData.Send_Msg.Add("电枪" + ID.ToString() + "发送keepalive失败： " + ex.ToString());
            }
        }
        public byte[] sendKeepAlive()
        {
            byte[] sendMsgKeepAlive;
            sendMsgKeepAlive = Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 0D 52 30 30 30 33 30 30 31 3D 39 39 39 3B 03");

            if (client != null)
            {
                try
                {
                    client.Send(sendMsgKeepAlive, 0, sendMsgKeepAlive.Length, SocketFlags.None);
                }
                catch
                {
                    LogHelper.Event_LogShow("电枪" + ID.ToString() + "keepalive数据发送失败");

                    client.Close();

                    b_GunConnect = false;
                    Tcp_client_Run(IP, NetPort);

                    return new byte[] { 0x00 };
                }

                return sendMsgKeepAlive;
            }

            return new byte[] { 0x00 };
        }
        public void Tcp_client_Run(string serve_IP = "169.254.10.3", int server_Port = 4545)
        {
            LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp_client_Run" + ", IP: " + serve_IP.ToString() + ", server_port: " + server_Port.ToString());

            try
            {
                client = TimeOutSocket.Connect(new IPEndPoint(IPAddress.Parse(serve_IP), server_Port), 3000);
            }
            catch (Exception ex)
            {

                LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp connect failed:" + ex.Message);

                publicData.Err_Msg.Add("连接电枪" + ID.ToString() + "出错：" + ex.Message);

                return;
            }

            client.ReceiveTimeout = m_receiveTimeout;
            client.SendTimeout = m_sendTimeout;
            b_GunConnect = true;

            //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 05 52 30 31 30 31 03")); 
            //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 05 57 30 32 30 32 03")); 
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 05 52 30 32 30 32 03")); //result

            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 0B 52 30 33 30 31 30 30 31 3D 34 3B 03")); //pset


            now_status = unable_cmd;

            if (!receive_enable)
            {
                t_TSp = new Thread(reciveMsg);
                receive_enable = true;
                t_TSp.Start();//开启线程接收消息

                InitTimer();
                timer_keepalive.Start();
            }
        }
        private void reciveMsg()
        {
            receive_enable = true;

            while (receive_enable)
            {
                Thread.Sleep(10);
                if (client == null)
                {
                    continue;
                }

                byte[] sends = sendMsg();
                if (sends.Length == 1)
                {
                    break;
                }

                try
                {
                    read = new byte[500];

                    if (client.Available <= 0)
                    {
                        continue;
                    }

                    int length = client.Receive(read);
                    if (publicData.list_GunResult[ID].b_Rev)
                    {
                        if (length > 0)
                        {
                            read = read.Skip(0).Take(length).ToArray();
                            string res = Encoding.Default.GetString(read, 0, length);

                            log_mutex.WaitOne();
                            string str = string.Format("电枪" + ID.ToString() + "通讯接收的数据：\n十六进制显示: " + Character_string_字符串.BytesToHexStr_转化为16进制显示(read) + "\n" + "正常显示: " + res + "\n");
                            publicData.Rev_Msg.Add(str);

                            if (save_protocol_message)
                            {
                                Packet_LogShow("接收到: " + str);
                            }

                            log_mutex.ReleaseMutex();

                            if (array_是否相等(read.Skip(6).Take(7).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 32 30 32 30 30 31")))
                            {
                                byte[] data_byte = new byte[length];
                                data_byte = read.Skip(0).Take(length).ToArray();
                                string data_string = Encoding.Default.GetString(data_byte, 0, length);

                                string[] data_split = Regex.Split(data_string, ",", RegexOptions.IgnoreCase);

                                publicData.list_GunResult[ID].d_toruqe = Convert.ToDouble(data_split[5]);
                                publicData.list_GunResult[ID].d_angle = Convert.ToDouble(data_split[6]);

                                if (publicData.list_GunResult[ID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                                {
                                    if (data_split[9] == "1")
                                    {
                                        Ok_Ng = true;
                                    }
                                    else if (data_split[9] == "2")
                                    {
                                        Ok_Ng = false;
                                    }

                                    if (Ok_Ng)
                                    {
                                        publicData.list_GunResult[ID].str_Result = "OK";
                                    }
                                    else
                                    {
                                        publicData.list_GunResult[ID].str_Result = "NG";
                                    }

                                    LogHelper.Event_LogShow("------电枪" + ID.ToString() + "反馈结果信号：" + publicData.list_GunResult[ID].str_Result + "------");

                                    publicData.list_GunResult[ID].b_Result = true;
                                }
                                else
                                {
                                    publicData.list_GunResult[ID].b_Result = false;
                                    publicData.list_GunResult[ID].str_Result = " ";

                                    LogHelper.Event_LogShow("  由于到位信号为false，电枪" + ID.ToString() + "反馈结果设为空；");
                                }
                            }
                            else if (array_是否相等(read.Skip(4).Take(9).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("0F 54 30 31 30 31 30 30 31")))
                            {
                                byte[] count = new byte[3];
                                //count = read.Skip(20).Take(3).ToArray();
                                //string count_res = Encoding.Default.GetString(count, 0, 3);
                                //Console.WriteLine("count: {0}", count_res);
                                //Console.WriteLine("count: {0:d}", Convert.ToInt32(count_res));
                                //pset_num = Convert.ToInt32(count_res);
                                //publicData.list_GunResult[ID].P_set = pset_num;
                                //publicData.P_set = pset_num;
                            }
                            else
                            {
                                //++indext;
                                Thread.Sleep(50);
                            }
                        }
                    }
                    else
                    {
                        publicData.list_GunResult[ID].b_Result = false;
                        Thread.Sleep(10);
                    }
                }
                catch (Exception ex)
                {
                    if (!ex.ToString().Contains("由于连接方在一段时间后没有正确答复或连接的主机没有反应，连接尝试失败"))
                    {
                        LogHelper.Event_LogShow("电枪" + ID.ToString() + "接受线程报错：" + ex.ToString());
                        GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}接收线程报错");
                    }
                }
            }
        }
        public byte[] sendMsg()
        {
            if (client == null)
            {
                return new byte[] { 0x00, 0x00 };
            }

            byte[] sendMsg;
            if (q_bytes.Count() == 0)
            {
                return new byte[] { 0x00, 0x00 };
            }
            else
            {
                try
                {

                    sendMsg = q_bytes.Dequeue();
                    no_msg = false;

                    bool bool1 = array_是否相等(sendMsg, enable_cmd);
                    bool bool2 = array_是否相等(sendMsg, unable_cmd);
                    if (bool1 || bool2)
                    {
                        if (false == array_是否相等(sendMsg, now_status))
                        {
                            now_status = sendMsg;
                            studus_now = bool1 ? "enable" : "unable";
                        }
                        else
                        {
                            no_msg = true;

                            return new byte[] { 0x00, 0x00 };
                        }
                    }
                }
                catch
                {
                    return new byte[] { 0x00, 0x00 };
                }
            }

            if (!array_是否相等(sendMsg.Take(19).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("02 00 00 00 0D 52 30 30 30 33 30 30 31 3D 39 39 39 3B 03")))
            {
                log_mutex.WaitOne();
                string msg = string.Format("电枪" + ID.ToString() + "发送的指令：" + Character_string_字符串.BytesToHexStr_转化为16进制显示(sendMsg) + "\n");
                publicData.Send_Msg.Add(msg);

                if (save_protocol_message)
                {
                    Packet_LogShow("发送: " + msg);
                }

                log_mutex.ReleaseMutex();
            }

            try
            {
                string str_msg = string.Format("电枪" + ID.ToString() + "发送的指令：" + Character_string_字符串.BytesToHexStr_转化为16进制显示(sendMsg) + "\n");
                client.Send(sendMsg, 0, sendMsg.Length, SocketFlags.None);
            }
            catch (Exception ex)
            {
                log_mutex.WaitOne();
                publicData.Send_Msg.Add("电枪" + ID.ToString() + "数据发送失败,连接可能已经断开,需要检查网络连接后重新启动:" + ex.ToString());
                log_mutex.ReleaseMutex();
                client.Close();
                b_GunConnect = false;
                GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}断线，重连中...");
                Tcp_client_Run(IP, NetPort);
                if (b_GunConnect)
                {
                    GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}出现断线，重连已完成");
                }

                LogHelper.Event_LogShow("电枪" + ID.ToString() + "数据发送失败,连接可能已经断开,需要检查网络连接后重新启动:" + ex.ToString());

                return new byte[] { 0x00 };
            }

            return sendMsg;
        }
    }
}
