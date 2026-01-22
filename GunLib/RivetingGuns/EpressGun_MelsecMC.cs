using TsLib;

namespace GunLib.RivetingGuns
{
    public class EpressGun_MelsecMC : Gun
    {
        private MelsecMC? melsecMc;

        public bool b_GunConnect = false;

        bool receive_enable = false;

        public Thread? t_TSp;//电枪线程

        public Mutex log_mutex = new Mutex();

        string okResultAddress = "M2000";

        string ngResultAddress = "M2001";

        string enableAddress = "M1000";

        string unableAddress = "M1001";

        bool b_enable = true;
        bool b_unable = true;

        public EpressGun_MelsecMC(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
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

            if (melsecMc != null)
            {
                melsecMc.Disconnect();
                melsecMc = null;
            }

            b_GunConnect = false;
        }

        public override void Disable(int index = -1)
        {
            if (melsecMc == null)
            {
                return;
            }
            GlobalData.publicData.list_GunResult[ID].b_Rev = false;
            Thread.Sleep(10);

            if (enableAddress == unableAddress)
            {
                melsecMc.WriteBool(unableAddress, b_unable);
            }
            else
            {
                melsecMc.WriteBool(enableAddress, !b_enable);
                melsecMc.WriteBool(unableAddress, b_unable);
            }

            LogHelper.Event_LogShow("关闭电枪" + ID.ToString() + "使能");
        }

        public override void Enable(int i)
        {
            if (melsecMc == null)
            {
                return;
            }
            GlobalData.publicData.list_GunResult[ID].b_Rev = false;
            Thread.Sleep(10);



            if (enableAddress == unableAddress)
            {
                melsecMc.WriteBool(enableAddress, b_enable);
            }
            else
            {
                melsecMc.WriteBool(enableAddress, b_enable);
                melsecMc.WriteBool(unableAddress, !b_unable);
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
                melsecMc = new MelsecMC(serve_IP, server_Port);
                //var task = Task<OperateResult>.Run(() =>
                //{
                bool connect = melsecMc.Connect();
                //    return connect;
                //});
                //OperateResult connect = await task;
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
                if (melsecMc == null)
                {
                    continue;
                }

                if (GlobalData.publicData.list_GunResult[ID].b_Rev)
                {
                    bool okResult = melsecMc.ReadBool(okResultAddress);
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
                        bool ngResut = melsecMc.ReadBool(ngResultAddress);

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
                    Thread.Sleep(10);
                }
                else
                {
                    GlobalData.publicData.list_GunResult[ID].b_Result = false;
                    Thread.Sleep(10);
                }
            }
        }
        public override void SetPset(string id)
        {

        }
    }
}
