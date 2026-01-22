using EasyModbus;

namespace TsLib
{
    public class HantasGun : Gun
    {
        public ModbusClient? modbusClient;
        //public static List<string> log_text = new List<string>();
        //public static Mutex log_mutex = new Mutex();
        public int GunID = -1;
        public int pset_num = 15;
        public Thread? t_TSp;//电枪线程
        public bool connect_state = false;
        PublicData publicData = GlobalData.publicData;
        int[]? m_tighten_state, m_run_state, m_torque, m_angle;

        public bool b_Connect = false;
        public bool receive_enable = false;

        int run = -1;
        int state = -1;
        double torque = 0;
        double angle = 0;

        public HantasGun(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
            : base(id, name, conn_mode, default_pset, net_ip, net_port, serial_port, serial_baud)
        { }

        public override void SaveMessage(bool enable)
        {
            save_protocol_message = enable;
        }

        public override void Open()
        {
            modbus_tcp_init(ID, IP, NetPort);
            modbus_tcp_connect();
            b_Connect = true;
        }

        public override void Close()
        {
            modbus_tcp_disconnect();
            b_Connect = false;
        }

        public override void Enable(int i)
        {
            try
            {
                enable_drill();

                LogHelper.Event_LogShow("打开电枪" + ID.ToString() + "使能");
            }
            catch (Exception e)
            {
                publicData.Err_Msg.Add("打开电枪出错：" + e.Message);
                LogHelper.Event_LogShow("打开电枪出错：" + e.Message);
            }
        }

        public override void Disable(int index)
        {
            try
            {
                disable_drill();

                LogHelper.Event_LogShow("关闭电枪" + ID.ToString() + "使能");
            }
            catch (Exception e)
            {
                publicData.Err_Msg.Add("关闭电枪出错：" + e.Message);
                LogHelper.Event_LogShow("关闭电枪出错：" + e.Message);
            }
        }

        public override void SetPset(string id)
        {
            try
            {
                int id_num = Convert.ToInt32(id);
                select_pset(id_num);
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
            return connect_state;
        }

        public bool get_connect_state()
        {
            return connect_state;
        }
        public void modbus_tcp_init(int gunID, string serve_IP = "192.168.1.100", int server_Port = 5000)
        {
            modbusClient = new ModbusClient(serve_IP, server_Port);
            modbusClient.ConnectionTimeout = 5000;
            GunID = gunID;
        }
        public void modbus_tcp_connect()
        {
            if (modbusClient == null) return;
            try
            {
                if (!modbusClient.Connected)
                {
                    modbusClient.Connect();
                    Console.WriteLine("Device connect successfully!");
                    t_TSp = new Thread(reciveMsg);
                    t_TSp.Name = "电枪连接: 接收数据";
                    t_TSp.Start();//开启线程接收消息
                }
                else
                {
                    Console.WriteLine("Device already connect!");
                }

                connect_state = true;
            }
            catch (Exception e)
            {
                publicData.Err_Msg.Add("连接电枪出错：" + e.Message);
            }
        }
        public void modbus_tcp_disconnect()
        {
            if (modbusClient == null) return;

            try
            {
                if (modbusClient.Connected)
                {
                    modbusClient.Disconnect();
                    Console.WriteLine("Device disconnect successfully!");
                    if (t_TSp != null)
                    {
                        receive_enable = false;
                        t_TSp.Join();
                    }
                }
                else
                {
                    Console.WriteLine("Device already disconnect!");
                }

                connect_state = false;
            }
            catch (Exception)
            {

            }
        }
        private void reciveMsg()
        {
            receive_enable = true;
            while (receive_enable)
            {
                Thread.Sleep(10);
                try
                {
                    m_run_state = read_run_state();
                    m_tighten_state = read_tighten_state();
                    string str = string.Format("电枪通讯接收的数据：运行状态：" + m_run_state[0].ToString() + "状态: " + m_tighten_state[0].ToString() + "\n");
                    if (run != m_run_state[0] || state != m_tighten_state[0])
                    {
                        publicData.Rev_Msg.Add(str);
                        run = m_run_state[0];
                        state = m_tighten_state[0];
                    }
                    if (m_run_state[0] == 0)
                    {
                        if (publicData.list_GunResult[GunID].b_Rev)
                        {
                            if (publicData.list_GunResult[GunID].b_StartWork || GlobalData.publicData.OutPositionReceive)
                            {
                                if (m_tighten_state[0] == 1)
                                {
                                    publicData.list_GunResult[GunID].str_Result = "OK";
                                    //publicData.list_GunResult[GunID].b_Rev = false;
                                }
                                else if (m_tighten_state[0] > 1 && state != m_tighten_state[0])
                                {
                                    publicData.list_GunResult[GunID].str_Result = "NG";
                                }
                                else
                                {
                                    publicData.list_GunResult[GunID].str_Result = "";
                                }
                                if (publicData.list_GunResult[GunID].str_Result != "")
                                {
                                    LogHelper.Event_LogShow("------电枪" + GunID.ToString() + "反馈结果信号：" + publicData.list_GunResult[GunID].str_Result + "------");
                                }
                                if (publicData.list_GunResult[GunID].str_Result != "" || publicData.list_GunResult[GunID].str_Result != null)
                                {
                                    m_torque = read_torque();
                                    publicData.list_GunResult[GunID].d_toruqe = m_torque[0] / 100.0;
                                    m_angle = read_angle();
                                    publicData.list_GunResult[GunID].d_angle = m_angle[0] / 100.0;
                                    str = string.Format("电枪通讯接收的数据：扭矩：" + publicData.list_GunResult[GunID].d_toruqe.ToString() + "角度: " + publicData.list_GunResult[GunID].d_angle.ToString() + "\n");
                                    if (torque != publicData.list_GunResult[GunID].d_toruqe || angle != publicData.list_GunResult[GunID].d_angle)
                                    {
                                        publicData.Rev_Msg.Add(str);
                                        angle = publicData.list_GunResult[GunID].d_angle;
                                        torque = publicData.list_GunResult[GunID].d_toruqe;
                                        publicData.list_GunResult[GunID].b_Result = true;
                                    }
                                }
                                else
                                {
                                    publicData.list_GunResult[GunID].b_Result = false;
                                }
                            }
                            else
                            {
                                publicData.list_GunResult[GunID].b_Result = false;
                                publicData.list_GunResult[GunID].str_Result = " ";

                                LogHelper.Event_LogShow("  由于到位信号为false，电枪反馈结果设为空；");
                            }
                        }
                        else
                        {
                            publicData.list_GunResult[GunID].b_Result = false;
                            Thread.Sleep(10);
                        }
                    }

                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("接受线程报错：" + ex.ToString());
                    GlobalData.publicData.GunDisconnectAction?.Invoke($"电枪{ID}接收线程报错");
                }
            }
        }
        public void select_pset(int id)
        {
            if (modbusClient != null && modbusClient.Connected)
            {
                if (id > 15 || id < 1)
                {
                    id = 1;
                }
                modbusClient.WriteSingleRegister(4004, id);
                Console.WriteLine("select pset");
            }
        }
        public void enable_drill()
        {
            if (modbusClient != null && modbusClient.Connected)
            {
                modbusClient.WriteSingleRegister(4001, 0);
                Console.WriteLine("enable drill");
            }
        }
        public void disable_drill()
        {
            if (modbusClient != null && modbusClient.Connected)
            {
                modbusClient.WriteSingleRegister(4001, 1);
                Console.WriteLine("disable drill");
            }
        }
        public int[] read_tighten_state()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read tighten state");
                ret = modbusClient.ReadInputRegisters(3305, 1);
            }
            return ret;
        }
        public int[] read_run_state()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read run state");
                ret = modbusClient.ReadInputRegisters(3307, 1);
            }

            return ret;
        }
        public int[] read_torque()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read torque");
                ret = modbusClient.ReadInputRegisters(3204, 1);
            }

            return ret;
        }
        public int[] read_angle()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read angle");
                ret = modbusClient.ReadInputRegisters(3208, 1);
            }

            return ret;
        }
        public int[] read_speed()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read speed");
                ret = modbusClient.ReadInputRegisters(3301, 1);
            }

            return ret;
        }
        public int[] read_target_torque()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read target torque");
                ret = modbusClient.ReadInputRegisters(3203, 1);
            }

            return ret;
        }
        public int[] read_target_speed()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read target speed");
                ret = modbusClient.ReadInputRegisters(3205, 1);
            }

            return ret;
        }
        public int[] read_fastening_time()
        {
            int[] ret = { 0 };
            if (modbusClient != null && modbusClient.Connected)
            {
                Console.WriteLine("read target angle");
                ret = modbusClient.ReadInputRegisters(3201, 1);
            }

            return ret;
        }
    }
}
