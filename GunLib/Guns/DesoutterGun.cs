using System.Text;
using System.Net.Sockets;
using System.Net;
using EasyModbus;
using HslCommunication.ModBus;

namespace TsLib
{
    public class DesoutterGun : Gun
    {
        public Socket? client;
        //PublicData publicData = new PublicData();
        public bool b_GunConnect = false;
        public Queue<ByteDataWithInfo> q_bytes = new Queue<ByteDataWithInfo>();    //用来存储发送的指令
        public List<byte[]> Pres_Mset_Id = new List<byte[]>{ Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3130 3030 3030 2020 2020 2020 2020 00"),//加载程序号
    Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3330 3030 3130 2020 2020 2020 2020 00"),
    //Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3134 2020 3120 2020 2020 2020 2020 00")};
    Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3134 3030 3131 2020 2020 2020 2020 00")};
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
        public int pset_current = 0;
        public string? studus_now;//电枪当前状态
        public bool no_msg = false;

        object obj_Modbus = new object();
        ModbusClient? modbusClient;
        Thread? ComThread;
        int i_open = 0;

        bool receive_enable = false;
        static System.Timers.Timer timer_keepalive;

        public string TAG = "GunComm_DesoutterGun";
        private ModbusRtu? busRtuClient = null; volatile bool lastOK = false;
        volatile bool lastNG = false;
        volatile bool lastEnable = false;
        volatile bool lastUnable = false;
        public DesoutterGun(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
            : base(id, name, conn_mode, default_pset, net_ip, net_port, serial_port, serial_baud)
        { }

        public override void SaveMessage(bool enable)
        {
            save_protocol_message = enable;
        }

        public override void Open()
        {
            if (IsCom)
            {
                OpenCom();
            }
            else
            {
                now_status = enable_cmd;
                Tcp_client_Run(IP, NetPort);
            }

            if (b_GunConnect)
            {
                Disable();
            }
        }

        public override void Close()
        {
            if (IsCom)
            {
                CloseCom();
                b_GunConnect = false;
            }
            else
            {
                //while (q_bytes.Count() != 0)
                //{
                //    Thread.Sleep(100);
                //}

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

        public override void Enable(int index)
        {
            if (IsCom)
            {
                OpenComEnable();
            }
            else
            {
                //q_bytes.Enqueue(enable_cmd);
                ByteDataWithInfo byteDataWithInfo = new ByteDataWithInfo();
                byteDataWithInfo.index=index;
                byteDataWithInfo.time = DateTime.Now;
                byteDataWithInfo.commuType = CommuType.到位加入消息队列;
                byteDataWithInfo.data = enable_cmd;
                byteDataWithInfo.guid = Guid.NewGuid();
                gCommuList.Add(byteDataWithInfo);
                q_bytes.Enqueue(byteDataWithInfo.Clone());
                LogHelper.Event_LogShow($"byteDataWithInfo:第{byteDataWithInfo.index}");
            }

            LogHelper.Event_LogShow(TAG + ": " + "打开电枪" + ID.ToString() + "使能");
        }
        int gindex = -1;
        
        public override void Disable(int index = -1)
        {
            if (IsCom)
            {
                CloseComEnable();
            }
            else
            {

                //q_bytes.Enqueue(unable_cmd);
                ByteDataWithInfo byteDataWithInfo = new ByteDataWithInfo();
                byteDataWithInfo.index = index;
                byteDataWithInfo.time = DateTime.Now;
                byteDataWithInfo.commuType = CommuType.不到位加入消息队列;
                byteDataWithInfo.data = unable_cmd;
                byteDataWithInfo.guid = Guid.NewGuid();
                gCommuList.Add(byteDataWithInfo);
                q_bytes.Enqueue(byteDataWithInfo.Clone());

            }

            LogHelper.Event_LogShow("关闭电枪" + ID.ToString() + "使能");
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
                string cmd = "30 30 32 33 30 30 31 38  20 20 20 20 20 20 20 20 20 20 20 20 30 30 " + ASCIIstr + "00";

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
                if (pset_num != 0)
                {
                    for (int i = 0; i < pset_num; i++)
                    {
                        defaultPsetList.Add((i + 1).ToString());
                    }
                }
            }

            return defaultPsetList;
        }

        public override bool GetStatus()
        {
            return b_GunConnect;
        }

        public void sendCmd(string cmd)
        {
            //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理(cmd));
            ByteDataWithInfo byteDataWithInfo = new ByteDataWithInfo();
            byteDataWithInfo.index = -1;
            byteDataWithInfo.time = DateTime.Now;
            byteDataWithInfo.commuType = CommuType.切换pset加入消息队列;
            byteDataWithInfo.data = Character_string_字符串.HexStrToBytes_按16进制字符串处理(cmd);
            byteDataWithInfo.guid = Guid.NewGuid();
            gCommuList.Add(byteDataWithInfo);
            q_bytes.Enqueue(byteDataWithInfo.Clone());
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

            for (int i = 0; i < GlobalData.publicData.Err_Msg.Count; i++)
            {
                if (GlobalData.publicData.Err_Msg.Count > i)
                {
                    GlobalData.publicData.Err_Msg.RemoveAt(i);
                }
            }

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
            updatePsetFlag = false;


            //建立连接
            //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3031 3030 3630 2020 2020 3030 2020 00"));
            q_bytes.Enqueue(new ByteDataWithInfo(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3031 2020 2020 2020 2020 2020 2020 00")));

            //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 3030 3030 2020 2020 3030 2020 00"));

            q_bytes.Enqueue(new ByteDataWithInfo(Pres_Mset_Id[0]));
            q_bytes.Enqueue(new ByteDataWithInfo(Pres_Mset_Id[1]));
            q_bytes.Enqueue(new ByteDataWithInfo(Pres_Mset_Id[2]));

            //打开结果反馈
            q_bytes.Enqueue(new ByteDataWithInfo(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3630 3030 3030 2020 2020 3030 2020 00")));

            q_bytes.Enqueue(new ByteDataWithInfo(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3432 3030 3130 2020 2020 3030 2020 00")));
            q_bytes.Enqueue(new ByteDataWithInfo(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3433 3030 3130 2020 2020 3030 2020 00")));//确保推出前使得电枪系统处于使能状态

            
            q_bytes.Enqueue(new ByteDataWithInfo(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3531 3030 3130 2020 2020 3030 2020 00")));//条码订阅

            if (!receive_enable)
            {
                receive_enable = true;
                t_TSp = new Thread(reciveMsg);
                //t_TSp.Name = "电枪连接: 接收数据";
                //t1.IsBackground = true;
                t_TSp.Start();//开启线程接收消息

                InitTimer();
                timer_keepalive.Start();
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
                    //if (client.Available <= 0) continue;
                    //if (client == null) return;
                    int length = client.Receive(read);
                    if (GlobalData.publicData.list_GunResult[ID].b_Rev)
                    {
                        if (length > 0)
                        {
                            read = read.Skip(0).Take(length).ToArray();
                            string res = Encoding.Default.GetString(read, 0, length);

                            log_mutex.WaitOne();
                            string str = string.Format("电枪" + ID.ToString() + "通讯接收的数据：\n十六进制显示: " + Character_string_字符串.BytesToHexStr_转化为16进制显示(read) + "\n" + "正常显示: " + res + "\n");
                            GlobalData.publicData.Rev_Msg.Add(str);
                            log_mutex.ReleaseMutex();

                            if (save_protocol_message)
                            {
                                Packet_LogShow("接收到: " + str);
                            }

                            if (array_是否相等(sends.Take(12).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3233 3030 3138 3030 3130")))
                            {
                                //ShowRXMsg(richTextBox_Msg, "正在修改选择的电枪程序！");
                                /*
                                                           if (!array_是否相等(read, Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3234 3030 3035 2020 2020 2020 2020 3030 3030 3030 3138 00")))
                                                           {
                                                               q_bytes.Enqueue(unable);
                                                           }
                                                           */
                            }

                            if (array_是否相等(read.Take(8).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 32 33 31 30 30 36 31")))
                            {
                                if (save_protocol_message)
                                {
                                    Packet_LogShow("read length: " + read.Length);
                                }

                                byte[] toruqe_value = new byte[6];
                                toruqe_value = read.Skip(140).Take(6).ToArray();
                                string toruqe_res = Encoding.Default.GetString(toruqe_value, 0, 6);
                                GlobalData.publicData.list_GunResult[ID].d_toruqe = Convert.ToDouble(toruqe_res) * 0.01;

                                byte[] angle_value = new byte[5];
                                angle_value = read.Skip(169).Take(5).ToArray();
                                string angle_res = Encoding.Default.GetString(angle_value, 0, 5);
                                GlobalData.publicData.list_GunResult[ID].d_angle = Convert.ToDouble(angle_res);

                                //q_bytes.Enqueue(Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3632 3030 3020 2020 2020 2020 2020 00"));
                                ByteDataWithInfo byteDataWithInfo = new ByteDataWithInfo();
                                byteDataWithInfo.index = -1;
                                byteDataWithInfo.time = DateTime.Now;
                                byteDataWithInfo.commuType = CommuType.回复加入消息队列;
                                byteDataWithInfo.data = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3632 3030 3020 2020 2020 2020 2020 00");
                                byteDataWithInfo.guid = Guid.NewGuid();
                                gCommuList.Add(byteDataWithInfo);
                                q_bytes.Enqueue(byteDataWithInfo.Clone());

                                if (GlobalData.publicData.list_GunResult[ID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                                {
                                    Ok_Ng = res.Substring(107, 1) == "1" ? true : false;

                                    if (Ok_Ng)
                                    {
                                        GlobalData.publicData.list_GunResult[ID].str_Result = "OK";
                                    }
                                    else
                                    {
                                        GlobalData.publicData.list_GunResult[ID].str_Result = "NG";
                                    }

                                    LogHelper.Event_LogShow("------电枪" + ID.ToString() + "反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "------");

                                    GlobalData.publicData.list_GunResult[ID].b_Result = true;
                                }
                                else
                                {
                                    GlobalData.publicData.list_GunResult[ID].b_Result = false;
                                    GlobalData.publicData.list_GunResult[ID].str_Result = " ";

                                    LogHelper.Event_LogShow("  由于到位信号为false，电枪" + ID.ToString() + "反馈结果设为空；");
                                }
                            }
                            else if (array_是否相等(read.Skip(5).Take(3).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 31 31")))
                            {
                                byte[] count = new byte[3];
                                count = read.Skip(20).Take(3).ToArray();
                                string count_res = Encoding.Default.GetString(count, 0, 3);
                                //Console.WriteLine("count: {0}", count_res);
                                //Console.WriteLine("count: {0:d}", Convert.ToInt32(count_res));
                                pset_num = Convert.ToInt32(count_res);
                                GlobalData.publicData.list_GunResult[ID].P_set = pset_num;
                                GlobalData.publicData.P_set = pset_num;

                                updatePsetFlag = true;
                            }
                            else if (array_是否相等(read.Skip(4).Take(4).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 30 31 35")))
                            {
                                byte[] id = new byte[3];
                                id = read.Skip(20).Take(3).ToArray();
                                string id_res = Encoding.Default.GetString(id, 0, 3);
                                //Console.WriteLine("id: {0}", id_res);
                                //Console.WriteLine("id: {0:d}", Convert.ToInt32(id_res));
                                pset_current = Convert.ToInt32(id_res);
                                GlobalData.publicData.Pset_current = pset_current;
                            }
                            else if (array_是否相等(read.Take(8).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("30 30 34 35 30 30 35 32")))
                            {

                                string barcode = Encoding.Default.GetString(read.Skip(20).Take(25).ToArray()).Trim();
                                GlobalData.publicData.GunBarCodeAction?.Invoke(barcode);

                                ByteDataWithInfo byteDataWithInfo = new ByteDataWithInfo();
                                byteDataWithInfo.index = -1;
                                byteDataWithInfo.time = DateTime.Now;
                                byteDataWithInfo.commuType = CommuType.回复加入消息队列;
                                byteDataWithInfo.data = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3030 3533 3030 3120 2020 2020 2020 2020 00");
                                byteDataWithInfo.guid = Guid.NewGuid();
                                gCommuList.Add(byteDataWithInfo);
                                q_bytes.Enqueue(byteDataWithInfo.Clone());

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
                        GlobalData.publicData.list_GunResult[ID].b_Result = false;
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
            ByteDataWithInfo byteDataWithInfo;
            ByteDataWithInfo byteDataWithInfo2 = new ByteDataWithInfo();
            if (client == null)
            {
                return new byte[] { 0x00, 0x00 };
            }

            byte[] sendMsg = new byte[] { 0x00 };
            if (q_bytes.Count() == 0)
            {
                return new byte[] { 0x00, 0x00 };
            }
            else
            {
                try
                {
                     byteDataWithInfo = q_bytes.Dequeue();
                    sendMsg = byteDataWithInfo.data;
                    if (sendMsg == null)
                    {
                        return new byte[] { 0x00, 0x00 };
                    }

                    //no_msg = false;

                    bool bool1 = array_是否相等(sendMsg, enable_cmd);
                    bool bool2 = array_是否相等(sendMsg, unable_cmd);
                    if (bool1 || bool2)
                    {
                        //if (false == array_是否相等(sendMsg, now_status))
                        //{
                        now_status = sendMsg;
                        studus_now = bool1 ? "enable" : "unable";
                        //}
                        //else
                        //{
                        //    no_msg = true;

                        //    sendMsg = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 2020 2020 2020 2020 2020 2020 00");//若是无数据那么发送呼吸指令   
                        //}
                        byteDataWithInfo2.commuType = bool1 ? CommuType.实际发送解枪 : CommuType.实际发送锁枪;
                    }
                    else
                    {
                        byteDataWithInfo2.commuType = CommuType.实际发送其他;
                    }
                    byteDataWithInfo2.guid = byteDataWithInfo.guid;
                }
                catch
                {
                    return new byte[] { 0x00, 0x00 };
                }
            }

            if (!array_是否相等(sendMsg.Take(8).ToArray(), Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939")))
            {
                log_mutex.WaitOne();
                string msg = string.Format("电枪" + ID.ToString() + "发送的指令：" + Character_string_字符串.BytesToHexStr_转化为16进制显示(sendMsg) + "\n");
                GlobalData.publicData.Send_Msg.Add(msg);
                log_mutex.ReleaseMutex();

                if (save_protocol_message)
                {
                    Packet_LogShow("发送: " + msg);
                }
            }

            try
            {
                string str_msg = string.Format("电枪" + ID.ToString() + "发送的指令：" + Character_string_字符串.BytesToHexStr_转化为16进制显示(sendMsg) + "\n");
                client.Send(sendMsg, 0, sendMsg.Length, SocketFlags.None);
                
                byteDataWithInfo2.index = byteDataWithInfo.index;
                byteDataWithInfo2.time = DateTime.Now;
                
                byteDataWithInfo2.data = sendMsg;
                gCommuList.Add(byteDataWithInfo2);
                
            }
            catch (Exception ex)
            {
                log_mutex.WaitOne();
                GlobalData.publicData.Send_Msg.Add("电枪" + ID.ToString() + "数据发送失败,连接可能已经断开,需要检查网络连接后重新启动:" + ex.ToString());
                log_mutex.ReleaseMutex();

                client.Close();
                b_GunConnect = false;
                GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}断线，重连中...");
                Tcp_client_Run(IP, NetPort);
                if(b_GunConnect)
                {
                    GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}出现断线，重连已完成");
                }

                LogHelper.Event_LogShow("电枪" + ID.ToString() + "数据发送失败,连接可能已经断开,需要检查网络连接后重新启动:" + ex.ToString(), true, LogLevel.Error);

                return new byte[] { 0x00 };
            }

            return sendMsg;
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
                Console.WriteLine("发送心跳包失败，错误信息:" + ex.Message);
                GlobalData.publicData.Send_Msg.Add("电枪" + ID.ToString() + "发送keepalive失败： " + ex.ToString());
            }
        }
        byte[] sendKeepAlive()
        {
            byte[] sendMsgKeepAlive;
            sendMsgKeepAlive = Character_string_字符串.HexStrToBytes_按16进制字符串处理("3030 3230 3939 3939 2020 2020 2020 2020 2020 2020 00");

            if (client != null)
            {
                try
                {
                    client.Send(sendMsgKeepAlive, 0, sendMsgKeepAlive.Length, SocketFlags.None);
                }
                catch (Exception ex)
                {
                    GlobalData.publicData.Err_Msg.Add("发送心跳包失败，错误信息:" + ex.Message);
                    LogHelper.Event_LogShow("发送心跳包失败，错误信息:" + ex.Message);
                    client.Close();
                    b_GunConnect = false;
                    Tcp_client_Run(IP, NetPort);
                    return new byte[] { 0x00 };
                }

                return sendMsgKeepAlive;
            }

            return new byte[] { 0x00 };
        }

        //public void OpenCom()
        //{
        //    try
        //    {
        //        modbusClient = new ModbusClient(SerialPort);
        //        modbusClient.Baudrate = Convert.ToInt32(SerialBaud);  // default baudrate = 9600
        //        modbusClient.Parity = System.IO.Ports.Parity.None;
        //        modbusClient.StopBits = System.IO.Ports.StopBits.One;
        //        modbusClient.ConnectionTimeout = 100;
        //        modbusClient.Connect();

        //        LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：打开串口，进行通讯");

        //        b_Connect = true;
        //        ComThread = new Thread(reciveCom);
        //        ComThread.Start();
        //        b_GunConnect = true;
        //        LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：开启接受线程");
        //    }
        //    catch (Exception ex)
        //    {
        //        GlobalData.publicData.Err_Msg.Add("连接电枪" + ID.ToString() + "出错：连接串口失败，请重新连接:" + ex.Message);

        //        LogHelper.Event_LogShow("电枪" + ID.ToString() + "报错：连接串口失败，请重新连接:" + ex.Message);

        //        return;
        //    }
        //}
        //public void CloseCom()
        //{
        //    if (ComThread != null)
        //    {
        //        receive_enable = false;
        //        ComThread.Join();
        //        ComThread = null;
        //    }
        //    if (modbusClient != null)
        //    {
        //        modbusClient.Disconnect();
        //        modbusClient = null;
        //    }
        //    b_GunConnect = false;
        //}
        //private void OpenComEnable()
        //{
        //    if (modbusClient == null)
        //    {
        //        return;
        //    }

        //    GlobalData.publicData.list_GunResult[ID].b_Rev = false;
        //    Thread.Sleep(10);
        //    if (GlobalData.publicData.i_enable == GlobalData.publicData.i_unable)
        //    {
        //        lock (obj_Modbus)
        //        {
        //            modbusClient.WriteSingleCoil(GlobalData.publicData.i_enable, GlobalData.publicData.b_enable);
        //        }
        //    }
        //    else
        //    {
        //        LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置打开使能");

        //        if (GlobalData.publicData.b_unable)
        //        {
        //            lock (obj_Modbus)
        //            {
        //                modbusClient.WriteSingleCoil(GlobalData.publicData.i_unable, false);
        //            }
        //        }
        //        else
        //        {
        //            lock (obj_Modbus)
        //            {
        //                modbusClient.WriteSingleCoil(GlobalData.publicData.i_unable, true);
        //            }
        //        }

        //        LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_unable.ToString() + "为false");

        //        lock (obj_Modbus)
        //        {
        //            modbusClient.WriteSingleCoil(GlobalData.publicData.i_enable, GlobalData.publicData.b_enable);
        //        }

        //        LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_enable.ToString() + "为true");
        //    }
        //    i_open = 1;
        //}
        //private void CloseComEnable()
        //{
        //    if (modbusClient == null)
        //    {
        //        return;
        //    }

        //    GlobalData.publicData.list_GunResult[ID].b_Rev = false;

        //    LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置关闭使能");

        //    Thread.Sleep(10);
        //    if (i_open >= 0)
        //    {
        //        i_open = -1;
        //        if (GlobalData.publicData.i_enable == GlobalData.publicData.i_unable)
        //        {
        //            lock (obj_Modbus)
        //            {
        //                modbusClient.WriteSingleCoil(GlobalData.publicData.i_unable, GlobalData.publicData.b_unable);
        //            }

        //            LogHelper.Event_LogShow("电枪" + ID.ToString() + "：关闭使能完成");
        //        }
        //        else
        //        {
        //            LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置关闭使能");

        //            if (GlobalData.publicData.b_enable)
        //            {
        //                lock (obj_Modbus)
        //                {
        //                    modbusClient.WriteSingleCoil(GlobalData.publicData.i_enable, false);
        //                }
        //            }
        //            else
        //            {
        //                lock (obj_Modbus)
        //                {
        //                    modbusClient.WriteSingleCoil(GlobalData.publicData.i_enable, true);
        //                }
        //            }

        //            LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_enable.ToString() + "为false");

        //            lock (obj_Modbus)
        //            {
        //                modbusClient.WriteSingleCoil(GlobalData.publicData.i_unable, GlobalData.publicData.b_unable);
        //            }

        //            LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_unable.ToString() + "为true");
        //        }
        //        i_open = -2;
        //    }
        //}
        //private void reciveCom()
        //{
        //    receive_enable = true;
        //    while (receive_enable)
        //    {
        //        Thread.Sleep(10);
        //        if (modbusClient == null)
        //        {
        //            return;
        //        }

        //        if (GlobalData.publicData.list_GunResult[ID].b_Rev)
        //        {
        //            try
        //            {
        //                bool[] read_value = new bool[10];
        //                lock (obj_Modbus)
        //                {
        //                    read_value = modbusClient.ReadDiscreteInputs(GlobalData.publicData.i_OK, 1);
        //                }
        //                if (read_value[0] == GlobalData.publicData.b_OK)
        //                {
        //                    if (GlobalData.publicData.list_GunResult[ID].b_StartWork)
        //                    {

        //                        GlobalData.publicData.list_GunResult[ID].b_Result = true;
        //                        GlobalData.publicData.list_GunResult[ID].str_Result = "OK";

        //                        LogHelper.Event_LogShow("---电枪" + ID.ToString() + "--IO反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "----");

        //                        //GlobalData.publicData.list_GunResult[ID].b_Rev = false;
        //                        Thread.Sleep(100);
        //                    }
        //                    else
        //                    {
        //                        GlobalData.publicData.list_GunResult[ID].b_Result = false;
        //                        GlobalData.publicData.list_GunResult[ID].str_Result = "";

        //                        LogHelper.Event_LogShow("由于到位信号为false，电枪" + ID.ToString() + "--IO反馈结果设为空；");
        //                    }
        //                }
        //                else
        //                {
        //                    bool[] read_value_1 = new bool[10];
        //                    lock (obj_Modbus)
        //                    {
        //                        read_value_1 = modbusClient.ReadDiscreteInputs(GlobalData.publicData.i_NG, 1);
        //                    }
        //                    if (read_value_1[0] == GlobalData.publicData.b_NG)
        //                    {
        //                        if (GlobalData.publicData.list_GunResult[ID].b_StartWork)
        //                        {
        //                            GlobalData.publicData.list_GunResult[ID].b_Result = true;
        //                            GlobalData.publicData.list_GunResult[ID].str_Result = "NG";

        //                            LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "--IO反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "----");
        //                        }
        //                        else
        //                        {
        //                            GlobalData.publicData.list_GunResult[ID].b_Result = false;
        //                            GlobalData.publicData.list_GunResult[ID].str_Result = "";

        //                            LogHelper.Event_LogShow("  由于到位信号为false，电枪" + ID.ToString() + "--IO反馈结果设为空；");
        //                        }
        //                    }
        //                    else
        //                    {
        //                        GlobalData.publicData.list_GunResult[ID].str_Result = "";

        //                        LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "--IO 没有反馈结果信号----");
        //                    }
        //                }
        //                Thread.Sleep(10);
        //            }
        //            catch (Exception ex)
        //            {
        //                LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "IO反馈结果信号报错：" + ex.ToString() + "----");
        //            }
        //        }
        //        else
        //        {
        //            GlobalData.publicData.list_GunResult[ID].b_Result = false;
        //            Thread.Sleep(10);
        //        }

        //    }
        //}
        public void OpenCom()
        {
            try
            {

                busRtuClient = new ModbusRtu();
                busRtuClient.SerialPortInni(sp =>
                {
                    sp.PortName = SerialPort;
                    sp.BaudRate = Convert.ToInt32(SerialBaud);
                    sp.DataBits = 8;
                    sp.StopBits = System.IO.Ports.StopBits.One;
                    sp.Parity = System.IO.Ports.Parity.None;
                });
                busRtuClient.Open(); // 打开

                LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：打开串口，进行通讯");

                b_GunConnect = true;
                ComThread = new Thread(reciveCom);
                ComThread.Start();
                b_GunConnect = true;
                LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：开启接受线程");
            }
            catch (Exception ex)
            {
                GlobalData.publicData.Err_Msg.Add("连接电枪" + ID.ToString() + "出错：连接串口失败，请重新连接:" + ex.Message);

                LogHelper.Event_LogShow("电枪" + ID.ToString() + "报错：连接串口失败，请重新连接:" + ex.Message);

                return;
            }
        }
        public void CloseCom()
        {
            if (ComThread != null)
            {
                receive_enable = false;
                ComThread.Join();
                ComThread = null;
            }
            if (busRtuClient != null)
            {
                busRtuClient.Close();
                busRtuClient = null;
            }
        }
        private void OpenComEnable()
        {
            if (busRtuClient == null)
            {
                return;
            }

            GlobalData.publicData.list_GunResult[ID].b_Rev = false;
            Thread.Sleep(10);
            if (GlobalData.publicData.i_enable == GlobalData.publicData.i_unable)
            {
                lock (obj_Modbus)
                {
                    busRtuClient.Write(GlobalData.publicData.i_enable.ToString(), GlobalData.publicData.b_enable);
                    lastEnable = GlobalData.publicData.b_enable;
                }
            }
            else
            {
                LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置打开使能");


                lock (obj_Modbus)
                {
                    busRtuClient.Write(GlobalData.publicData.i_unable.ToString(), !GlobalData.publicData.b_unable);
                    lastUnable = !GlobalData.publicData.b_unable;
                }


                LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_unable.ToString() + "为false");

                lock (obj_Modbus)
                {
                    busRtuClient.Write(GlobalData.publicData.i_enable.ToString(), GlobalData.publicData.b_enable);
                    lastEnable = GlobalData.publicData.b_enable;
                }

                LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_enable.ToString() + "为true");
            }
            i_open = 1;
        }
        private void CloseComEnable()
        {
            if (busRtuClient == null)
            {
                return;
            }

            GlobalData.publicData.list_GunResult[ID].b_Rev = false;

            LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置关闭使能");

            Thread.Sleep(10);
            if (i_open >= 0)
            {
                i_open = -1;
                if (GlobalData.publicData.i_enable == GlobalData.publicData.i_unable)
                {
                    lock (obj_Modbus)
                    {
                        busRtuClient.Write(GlobalData.publicData.i_unable.ToString(), GlobalData.publicData.b_unable);
                        lastEnable = GlobalData.publicData.b_unable;
                    }

                    LogHelper.Event_LogShow("电枪" + ID.ToString() + "：关闭使能完成");
                }
                else
                {
                    LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置关闭使能");


                    lock (obj_Modbus)
                    {
                        busRtuClient.Write(GlobalData.publicData.i_enable.ToString(), !GlobalData.publicData.b_enable);
                        lastEnable = !GlobalData.publicData.b_enable;
                    }


                    LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_enable.ToString() + "为false");

                    lock (obj_Modbus)
                    {
                        busRtuClient.Write(GlobalData.publicData.i_unable.ToString(), GlobalData.publicData.b_unable);
                        lastUnable = GlobalData.publicData.b_unable;
                    }

                    LogHelper.Event_LogShow("电枪" + ID.ToString() + "：设置" + GlobalData.publicData.i_unable.ToString() + "为true");
                }
                i_open = -2;
            }
        }
        private void reciveCom()
        {
            receive_enable = true;
            while (receive_enable)
            {
                Thread.Sleep(10);
                if (busRtuClient == null)
                {
                    return;
                }


                //if (count >= 10)
                //{
                //    count = 0;

                //    if (GlobalData.publicData.i_enable == GlobalData.publicData.i_unable)
                //    {
                //        lock (obj_Modbus)
                //        {
                //            busRtuClient.Write(GlobalData.publicData.i_enable.ToString(), lastEnable);
                //        }


                //        LogHelper.Event_LogShow("--------------电枪" + ID.ToString() + "：设置使能为" + lastEnable);
                //    }
                //    else
                //    {
                //        lock (obj_Modbus)
                //        {
                //            busRtuClient.Write(GlobalData.publicData.i_enable.ToString(), lastEnable);
                //            busRtuClient.Write(GlobalData.publicData.i_unable.ToString(), lastUnable);
                //        }

                //    }


                //}
                //else
                //{
                //    count++;
                //}

                if (GlobalData.publicData.list_GunResult[ID].b_Rev)
                {
                    try
                    {

                        HslCommunication.OperateResult<bool[]> read_value;
                        lock (obj_Modbus)
                        {
                            read_value = busRtuClient.ReadBool("x=2;" + GlobalData.publicData.i_OK.ToString(), 1);
                        }

                        if (read_value.Content[0] == GlobalData.publicData.b_OK)
                        {
                            if (lastOK != read_value.Content[0])
                            {
                                if (GlobalData.publicData.list_GunResult[ID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                                {

                                    GlobalData.publicData.list_GunResult[ID].b_Result = true;
                                    GlobalData.publicData.list_GunResult[ID].str_Result = "OK";

                                    LogHelper.Event_LogShow("---电枪" + ID.ToString() + "--IO反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "----");

                                    //GlobalData.publicData.list_GunResult[ID].b_Rev = false;
                                    Thread.Sleep(100);
                                }
                                else
                                {
                                    GlobalData.publicData.list_GunResult[ID].b_Result = false;
                                    GlobalData.publicData.list_GunResult[ID].str_Result = "";

                                    LogHelper.Event_LogShow("由于到位信号为false，电枪" + ID.ToString() + "--IO反馈结果设为空；");
                                }
                                lastOK = read_value.Content[0];
                            }
                        }
                        else
                        {
                            lastOK = read_value.Content[0];
                            HslCommunication.OperateResult<bool[]> read_value_1;
                            lock (obj_Modbus)
                            {
                                read_value_1 = busRtuClient.ReadBool("x=2;" + GlobalData.publicData.i_NG.ToString(), 1);
                            }
                            if (read_value_1.Content[0] == GlobalData.publicData.b_NG)
                            {
                                if (lastNG != read_value_1.Content[0])
                                {
                                    if (GlobalData.publicData.list_GunResult[ID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                                    {
                                        GlobalData.publicData.list_GunResult[ID].b_Result = true;
                                        GlobalData.publicData.list_GunResult[ID].str_Result = "NG";

                                        LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "--IO反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "----");
                                    }
                                    else
                                    {
                                        GlobalData.publicData.list_GunResult[ID].b_Result = false;
                                        GlobalData.publicData.list_GunResult[ID].str_Result = "";

                                        LogHelper.Event_LogShow("  由于到位信号为false，电枪" + ID.ToString() + "--IO反馈结果设为空；");
                                    }
                                    lastNG = read_value_1.Content[0];
                                }
                            }
                            else
                            {
                                lastNG = read_value_1.Content[0];

                                GlobalData.publicData.list_GunResult[ID].str_Result = "";

                                LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "--IO 没有反馈结果信号----");
                            }
                        }
                        Thread.Sleep(10);
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "IO反馈结果信号报错：" + ex.ToString() + "----");
                    }
                }
                else
                {
                    GlobalData.publicData.list_GunResult[ID].b_Result = false;
                    Thread.Sleep(10);
                }

            }
        }
    }
}
