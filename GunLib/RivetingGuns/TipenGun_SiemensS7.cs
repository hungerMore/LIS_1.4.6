using TsLib;

namespace GunLib.RivetingGuns
{
    public class TipenGun_SiemensS7 : Gun
    {
        private SiemensS7? siemensS7;

        public bool b_GunConnect = false;

        bool receive_enable = false;

        public Thread? t_TSp;//电枪线程

        public Mutex log_mutex = new Mutex();

        string okResultAddress = "DB4.0.0";

        string ngResultAddress = "DB4.0.1";

        string enableAddress = "DB4.1.0";

        string unableAddress = "DB4.1.0";

        string runStateAddress = "DB4.0.2";

        string errorStateAddress = "DB4.0.3";

        string pullValueAddress = "DB4.2";

        string displacementvalueAddress = "DB4.6";

        bool b_enable = false;
        bool b_unable = true;


        public TipenGun_SiemensS7(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
            : base(id, name, conn_mode, default_pset, net_ip, net_port, serial_port, serial_baud)
        { }

        public override void SaveMessage(bool enable)
        {
            save_protocol_message = enable;
        }

        public override void Close()
        {
            if (t_TSp != null)
            {
                receive_enable = false;
                t_TSp.Join();
                t_TSp = null;
            }

            if (siemensS7 != null)
            {
                siemensS7.Disconnect();
                siemensS7 = null;
            }

            b_GunConnect = false;
        }

        public override void Disable(int index = -1)
        {
            if (siemensS7 == null)
            {
                return;
            }
            GlobalData.publicData.list_GunResult[ID].b_Rev = false;
            Thread.Sleep(10);

            if (enableAddress == unableAddress)
            {
                siemensS7.WriteBool(unableAddress, b_unable);
            }
            else
            {
                siemensS7.WriteBool(enableAddress, !b_enable);
                siemensS7.WriteBool(unableAddress, b_unable);
            }

            LogHelper.Event_LogShow("关闭电枪" + ID.ToString() + "使能");
        }

        public override void Enable(int i)
        {
            if (siemensS7 == null)
            {
                return;
            }
            GlobalData.publicData.list_GunResult[ID].b_Rev = false;
            Thread.Sleep(10);

            if (enableAddress == unableAddress)
            {
                siemensS7.WriteBool(enableAddress, b_enable);
            }
            else
            {
                siemensS7.WriteBool(enableAddress, b_enable);
                siemensS7.WriteBool(unableAddress, !b_unable);
            }


            LogHelper.Event_LogShow("打开电枪" + ID.ToString() + "使能");

        }

        public override List<string> GetPsetList()
        {
            return defaultPsetList;
        }

        public override bool GetStatus()
        {
            return b_GunConnect;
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

        public void Tcp_client_Run(string serve_IP, int server_Port)
        {
            LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp_client_Run");

            for (int i = 0; i < GlobalData.publicData.Err_Msg.Count; i++)
            {
                if (GlobalData.publicData.Err_Msg.Count > i)
                {
                    GlobalData.publicData.Err_Msg.RemoveAt(i);
                }
            }

            try
            {
                siemensS7 = new SiemensS7(serve_IP, server_Port);
                bool connect = siemensS7.Connect();
                if (!connect)
                {
                    LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp connect failed");
                    GlobalData.publicData.Err_Msg.Add("连接电枪" + ID.ToString() + "出错");
                    return;
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("电枪" + ID.ToString() + "界面：Tcp connect failed:" + ex.Message);
                GlobalData.publicData.Err_Msg.Add("连接电枪" + ID.ToString() + "出错：" + ex.Message);
                return;
            }

            if (!receive_enable)
            {
                b_GunConnect = true;
                receive_enable = true;
                t_TSp = new Thread(receiveMsg);
                t_TSp.Start();
            }

        }

        private void receiveMsg(object? obj)
        {
            while (receive_enable)
            {
                Thread.Sleep(10);
                if (siemensS7 == null)
                {
                    continue;
                }

                //bool run_state = siemensS7.ReadBool(runStateAddress);
                //bool err_state = siemensS7.ReadBool(errorStateAddress);

                //if (run_state/*&&!err_state*/)
                //{
                if (GlobalData.publicData.list_GunResult[ID].b_Rev)
                {
                    bool okResult = siemensS7.ReadBool(okResultAddress);
                    if (okResult)
                    {
                        if (GlobalData.publicData.list_GunResult[ID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                        {

                            GlobalData.publicData.list_GunResult[ID].b_Result = true;
                            GlobalData.publicData.list_GunResult[ID].str_Result = "OK";

                            LogHelper.Event_LogShow("---电枪" + ID.ToString() + "--反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "----");

                            //GlobalData.publicData.list_GunResult[ID].b_Rev = false;
                            Thread.Sleep(100);
                        }
                        else
                        {
                            GlobalData.publicData.list_GunResult[ID].b_Result = false;
                            GlobalData.publicData.list_GunResult[ID].str_Result = "";

                            LogHelper.Event_LogShow("由于到位信号为false，电枪" + ID.ToString() + "--反馈结果设为空；");
                        }
                    }
                    else
                    {
                        bool ngResut = siemensS7.ReadBool(ngResultAddress);

                        if (ngResut)
                        {
                            if (GlobalData.publicData.list_GunResult[ID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                            {
                                GlobalData.publicData.list_GunResult[ID].b_Result = true;
                                GlobalData.publicData.list_GunResult[ID].str_Result = "NG";

                                LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "--反馈结果信号：" + GlobalData.publicData.list_GunResult[ID].str_Result + "----");
                            }
                            else
                            {
                                GlobalData.publicData.list_GunResult[ID].b_Result = false;
                                GlobalData.publicData.list_GunResult[ID].str_Result = "";

                                LogHelper.Event_LogShow("  由于到位信号为false，电枪" + ID.ToString() + "--反馈结果设为空；");
                            }
                        }
                        else
                        {
                            GlobalData.publicData.list_GunResult[ID].str_Result = "";

                            LogHelper.Event_LogShow("  ----电枪" + ID.ToString() + "--没有反馈结果信号----");
                        }
                    }

                    //if (!string.IsNullOrEmpty(GlobalData.publicData.list_GunResult[ID].str_Result))
                    //{
                    //    GlobalData.publicData.list_GunResult[ID].d_toruqe = siemensS7.ReadUInt(pullValueAddress);
                    //    GlobalData.publicData.list_GunResult[ID].d_angle = siemensS7.ReadFloat(displacementvalueAddress);
                    //}


                    Thread.Sleep(10);
                }
                else
                {
                    GlobalData.publicData.list_GunResult[ID].b_Result = false;
                    Thread.Sleep(10);
                }
                //}
                //else
                //{
                //    GlobalData.publicData.list_GunResult[ID].b_Result = false;
                //    Thread.Sleep(10);
                //}


            }
        }

        public override void SetPset(string id)
        {

        }
    }
}
