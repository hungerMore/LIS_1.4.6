namespace TsLib
{
    public abstract class Gun
    {
        private int m_id = 0;
        private string m_name = "";
        private string m_conn_mode = "";
        private string m_default_pset = "";
        private int m_net_port = 0;
        private string m_ip = "";
        private string m_serial_port = "";
        private string m_serial_baud = "";
        private bool m_is_com = false;

        public bool save_protocol_message = false;

        public List<string> defaultPsetList = new List<string>();
        public  List<ByteDataWithInfo> gCommuList = new List<ByteDataWithInfo>();

        protected int m_receiveTimeout;
        protected int m_sendTimeout;

        public bool updatePsetFlag = false;

        public string LOG_TAG = "TsLib-Gun, ";

        public Gun(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud)
        {
            m_id = id;
            m_name = name;
            m_conn_mode = conn_mode;
            m_default_pset = default_pset;
            m_ip = net_ip;
            m_net_port = net_port;
            m_serial_port = serial_port;
            m_serial_baud = serial_baud;

            if (conn_mode == "Net-LAN")
            {
                m_is_com = false;
            }
            else if (conn_mode == "Com-IO")
            {
                m_is_com = true;
            }
            m_receiveTimeout = GlobalData.publicData.GunReceiveTimeout;
            m_sendTimeout = GlobalData.publicData.GunSendTimeout;
        }

        public bool IsCom
        {
            get
            {
                return m_is_com;
            }
            set
            {
                m_is_com = value;
            }
        }

        public int ID
        {
            get
            {
                return m_id;
            }
            set
            {
                m_id = value;
            }
        }

        public string Name
        {
            get
            {
                return m_name;
            }
            set
            {
                m_name = value;
            }
        }

        public string ConnMode
        {
            get
            {
                return m_conn_mode;
            }
            set
            {
                m_conn_mode = value;
            }
        }

        public string DefaultPset
        {
            get
            {
                return m_default_pset;
            }
            set
            {
                m_default_pset = value;
            }
        }

        public string IP
        {
            get
            {
                return m_ip;
            }
            set
            {
                m_ip = value;
            }
        }

        public int NetPort
        {
            get
            {
                return m_net_port;
            }
            set
            {
                m_net_port = value;
            }
        }

        public string SerialPort
        {
            get
            {
                return m_serial_port;
            }
            set
            {
                m_serial_port = value;
            }
        }

        public string SerialBaud
        {
            get
            {
                return m_serial_baud;
            }
            set
            {
                m_serial_baud = value;
            }
        }

        public abstract void Open();

        public abstract void Close();

        public abstract void Enable(int index=-1);

        public abstract void Disable(int index=-1);

        public abstract void SetPset(string id);

        public abstract List<string> GetPsetList();

        public abstract bool GetStatus();

        public abstract void SaveMessage(bool enable);
        ~Gun()
        {
        }

        //public void Event_LogShow(string logText)
        //{
        //    lock (this)
        //    {
        //        StreamWriter? sw = null;
        //        try
        //        {
        //            bool b_temp = CreateLogFile("D:\\Log_File\\Log\\Event\\");
        //            if (b_temp)
        //            {
        //                string filePath = "D:\\Log_File\\Log\\Event\\" + "Event-" + System.DateTime.Now.ToLongDateString().ToString() + "-Gun-" + ID.ToString() + ".txt";
        //                sw = new StreamWriter(filePath, true, System.Text.Encoding.UTF8);
        //                //if (str_text != logText)
        //                //{
        //                sw.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "：" + logText + "\t\n");
        //                //str_text = logText;
        //                //}
        //                sw.Flush();
        //                sw.Dispose();
        //                sw.Close();
        //            }
        //        }
        //        catch (Exception)
        //        {
        //            if (sw != null)
        //            {
        //                sw.Dispose();
        //                sw.Close();
        //            }
        //        }
        //    }
        //}
        //public bool CreateLogFile(string filePath)
        //{
        //    if (!Directory.Exists(filePath))
        //    {
        //        try
        //        {
        //            Directory.CreateDirectory(filePath);
        //            return true;
        //        }
        //        catch (Exception ex)
        //        {
        //            ex.ToString();
        //            return false;
        //        }
        //    }
        //    return true;
        //}

        public void Packet_LogShow(string logText)
        {
            lock (this)
            {
                StreamWriter sw = null;
                try
                {
                    bool b_temp = CreateLogFile("D:\\Log_File\\GunLog\\");
                    if (b_temp)
                    {
                        string filePath = "D:\\Log_File\\GunLog\\" + "Packet-" + System.DateTime.Now.ToLongDateString().ToString() + "-Gun-" + m_id + ".txt";
                        sw = new StreamWriter(filePath, true, System.Text.Encoding.UTF8);
                        //if (str_text != logText)
                        //{
                        sw.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "：" + logText);
                        //str_text = logText;
                        //}
                        sw.Flush();
                        sw.Dispose();
                        sw.Close();
                    }
                }
                catch (Exception ex)
                {
                    if (sw != null)
                    {
                        sw.Dispose();
                        sw.Close();
                    }
                }
            }
        }
        public bool CreateLogFile(string filePath)
        {
            if (!Directory.Exists(filePath))
            {
                try
                {
                    Directory.CreateDirectory(filePath);
                    return true;
                }
                catch (Exception ex)
                {
                    ex.ToString();
                    return false;
                }
            }
            return true;
        }

        public bool GetPsetStatus()
        {
            return updatePsetFlag;
        }
    }
}
