using System.Text;
using System.Net.Sockets;
using System.Net;
using EasyModbus;

namespace TsLib
{
    public class DummyGun : Gun
    {
        public Socket? client;
        PublicData publicData = GlobalData.publicData;
        public bool b_GunConnect = false;
        public Queue<byte[]> q_bytes = new Queue<byte[]>();    //用来存储发送的指令
        public List<byte[]> Pres_Mset_Id = new List<byte[]>{ Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3130 3030 3030 2020 2020 2020 2020 00"),
    Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3330 3030 3130 2020 2020 2020 2020 00")};//加载程序号
        public Thread? t_TSp;//电枪线程
        public byte[]? read;
        public Mutex log_mutex = new Mutex();
        public byte[] now_status = { 0 };    //记录当前是使能还是使不能
        public byte[] enable_cmd = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3433 3030 3130 2020 2020 3030 2020 00");
        public byte[] unable_cmd = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3432 3030 3130 2020 2020 3030 2020 00");
        int indext = 0;
        public bool b_Connect = false;
        public bool Ok_Ng = false;//反馈结果信息
        public int pset_num = 0;
        public string? studus_now;//电枪当前状态
        public bool no_msg = false;

        object obj_Modbus = new object();
        ModbusClient? modbusClient = null;
        Thread? ComThread;
        int i_open = 0;

        public bool receive_enable = false;

        public DummyGun(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
            : base(id, name, conn_mode, default_pset, net_ip, net_port, serial_port, serial_baud)
        { }

        public override void SaveMessage(bool enable)
        {
            save_protocol_message = enable;
        }

        public override void Open()
        {
            now_status = enable_cmd;
            Tcp_client_Run(IP, NetPort);
            b_Connect = true;

            LogHelper.Event_LogShow(LOG_TAG + "电枪" + ID.ToString() + "连接创建", true);
        }

        public override void Close()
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

            b_Connect = false;

            LogHelper.Event_LogShow(LOG_TAG + "电枪" + ID.ToString() + "连接关闭", true);
        }

        public override void Enable(int i)
        {
            q_bytes.Enqueue(enable_cmd);
            LogHelper.Event_LogShow(LOG_TAG + "电枪" + ID.ToString() + "开使能", true);
        }

        public override void Disable(int index=-1)
        {
            q_bytes.Enqueue(unable_cmd);
            LogHelper.Event_LogShow(LOG_TAG + "电枪" + ID.ToString() + "关使能", true);
        }

        public override void SetPset(string id)
        {
            try
            {
                Console.WriteLine("pset_id_current: {0}", id);
                LogHelper.Event_LogShow("设置电枪" + ID.ToString() + "打开P_Set：" + id);

                byte[] byteArray = System.Text.Encoding.Default.GetBytes(id);
                int asciicode = (int)(byteArray[0]);

                string ASCIIstr = asciicode.ToString("x8").Remove(0, 6);

                Console.WriteLine("ascii str: " + ASCIIstr);
                string cmd = "30 30 32 33 30 30 31 38  30 30 31 30 20 20 20 20 30 30 20 20 30 30 " + ASCIIstr + "00";

                sendCmd(cmd);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("设置电枪" + ID.ToString() + "控制程序编号报错：" + ex.ToString());
            }
        }

        public override List<string> GetPsetList()
        {
            if (defaultPsetList.Count() == 0)
            {
                defaultPsetList.Add("1");
                defaultPsetList.Add("2");
            }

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
        public void Tcp_client_Run(string serve_IP = "169.254.10.3", int server_Port = 4545)
        {

            LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp_client_Run");

            //client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);//创建客户端
            try
            {
                client = TimeOutSocket.Connect(new IPEndPoint(IPAddress.Parse(serve_IP), server_Port), 3000);

                //client.Connect(new IPEndPoint(IPAddress.Parse(serve_IP), server_Port));//将客户端连接到服务器
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp connect failed:" + ex.Message);

                GlobalData.publicData.Err_Msg.Add("连接电枪" + ID.ToString() + "出错：" + ex.Message);
                return;
            }

            client.ReceiveTimeout = m_receiveTimeout;
            client.SendTimeout = m_sendTimeout;
            b_GunConnect = true;


            //建立连接
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3031 3030 3630 2020 2020 3030 2020 00"));
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3031 3030 3530 2020 2020 3030 2020 00"));
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3031 3030 3430 2020 2020 3030 2020 00"));
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3031 3030 3330 2020 2020 3030 2020 00"));
            //保持连接
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 3030 3630 2020 2020 3030 2020 00"));
            //加载程序号
            q_bytes.Enqueue(Pres_Mset_Id[0]);
            q_bytes.Enqueue(Pres_Mset_Id[1]);

            //打开结果反馈
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3630 3030 3130 2020 2020 3030 2020 00"));
            //打开系统警报
            //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3730 3030 3130 2020 2020 2020 2020 00"));
            //使不能
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3432 3030 3130 2020 2020 3030 2020 00"));
            q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3433 3030 3130 2020 2020 3030 2020 00"));//确保推出前使得电枪系统处于使能状态

            if (!receive_enable)
            {
                t_TSp = new Thread(reciveMsg);
                receive_enable = true;
                t_TSp.Start();//开启线程接收消息
            }
            
        }
        private void reciveMsg()
        {
            while (receive_enable)
            {
                Thread.Sleep(10);
                if (client == null)
                {
                    continue;
                }

                byte[] sends = sendMsg();
                if (sends.Length == 1) break;
                try
                {
                    read = new byte[500];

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
                            log_mutex.ReleaseMutex();

                            if (array_是否相等(read.Take(8).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 32 33 31 30 30 36 31")))
                            {
                                byte[] toruqe_value = new byte[5];
                                toruqe_value = read.Skip(141).Take(5).ToArray();
                                string toruqe_res = Encoding.Default.GetString(toruqe_value, 0, 5);
                                publicData.list_GunResult[ID].d_toruqe = Convert.ToDouble(toruqe_res) * 0.01;

                                byte[] angle_value = new byte[4];
                                angle_value = read.Skip(170).Take(4).ToArray();
                                string angle_res = Encoding.Default.GetString(angle_value, 0, 4);
                                publicData.list_GunResult[ID].d_angle = Convert.ToDouble(angle_res);

                                if (publicData.list_GunResult[ID].b_StartWork|| GlobalData.publicData.OutPositionReceive)
                                {
                                    Ok_Ng = res.Substring(107, 1) == "1" ? true : false;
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
                            else if (array_是否相等(read.Skip(5).Take(3).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 31 31")))
                            {
                                byte[] count = new byte[3];
                                count = read.Skip(20).Take(3).ToArray();
                                string count_res = Encoding.Default.GetString(count, 0, 3);
                                Console.WriteLine("count: {0}", count_res);
                                Console.WriteLine("count: {0:d}", Convert.ToInt32(count_res));
                                pset_num = Convert.ToInt32(count_res);
                                publicData.list_GunResult[ID].P_set = pset_num;
                                publicData.P_set = pset_num;
                            }
                            else
                            {
                                ++indext;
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
                return new byte[] { 0x00 };
            }

            //已发送指令,默认为使不能
            //byte[] conmand = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3432 3030 3130 2020 2020 3030 2020 00");
            byte[] sendMsg;
            if (q_bytes.Count() == 0)
            {
                sendMsg = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 3030 3030 2020 2020 3030 2020 00");//若是无数据那么发送呼吸指令   
            }
            else
            {
                try
                {
                    //my_mutex.WaitOne();
                    sendMsg = q_bytes.Dequeue();
                    //my_mutex.ReleaseMutex();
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

                            sendMsg = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 3030 3030 2020 2020 3030 2020 00");//若是无数据那么发送呼吸指令   
                        }
                    }
                }
                catch
                {

                    sendMsg = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 3030 3030 2020 2020 3030 2020 00");//若是无数据那么发送呼吸指令   

                }
            }

            if (!array_是否相等(sendMsg.Take(8).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939")))
            {
                log_mutex.WaitOne();
                string msg = string.Format("电枪" + ID.ToString() + "发送的指令：" + Character_string_字符串.BytesToHexStr_转化为16进制显示(sendMsg) + "\n");
                publicData.Send_Msg.Add(msg);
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
                //System.Windows.Forms.MessageBox.Show("数据发送失败,连接可能已经断开,需要检查网络连接后重新启动");
                //Param.OnShowMessageBoxCallBack.Invoke("数据发送失败,连接可能已经断开,需要检查网络连接后重新启动");
                client.Close();
                b_GunConnect = false;
                GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}断线，重连中...");
                Tcp_client_Run(IP, NetPort);
                if (b_GunConnect)
                {
                    GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}出现断线，重连已完成");
                }
                LogHelper.Event_LogShow("电枪" + ID.ToString() + "数据发送失败,连接可能已经断开,需要检查网络连接后重新启动:" + ex.ToString(), true, LogLevel.Error);
                return new byte[] { 0x00 };
            }
            return sendMsg;
        }
    }
}
