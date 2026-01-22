using HslCommunication;
using HslCommunication.Profinet.Siemens;

namespace TsLib
{
    public class SiemensS7 : Plc
    {
        private SiemensS7Net siemensS7;

        public SiemensS7(string ip, int port) : base(ip, port)
        {
            siemensS7 = new SiemensS7Net(SiemensPLCS.S1200) { IpAddress = _ip, Port = _port, ConnectTimeOut = 3000 };
        }

        public override bool Connect()
        {
            OperateResult connect = siemensS7.ConnectServer();
            return connect.IsSuccess;
        }

        public override void Disconnect()
        {
            siemensS7.ConnectClose();
        }

        public override bool ReadBool(string ReadAddress)
        {
            bool result = false;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<bool> operateResult = this.siemensS7.ReadBool(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content;
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public override bool WriteBool(string WriteAddress, bool WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        public override ushort ReadUInt16(string ReadAddress)
        {
            ushort result = 0;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<ushort> operateResult = this.siemensS7.ReadUInt16(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content;
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return 0;
            }
        }

        public override bool WriteUInt16(string WriteAddress, ushort WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        public override uint ReadUInt(string ReadAddress)
        {
            uint result = 0;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<uint> operateResult = this.siemensS7.ReadUInt32(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content;
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return 0;
            }
        }

        public override bool WriteUInt(string WriteAddress, uint WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        public override int ReadInt(string ReadAddress)
        {
            int result = 0;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<int> operateResult = this.siemensS7.ReadInt32(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content;
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return 0;
            }
        }

        public override bool WriteInt(string WriteAddress, int WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        public override float ReadFloat(string ReadAddress)
        {
            float result = 0;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<float> operateResult = this.siemensS7.ReadFloat(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content;
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return 0;
            }
        }

        public override bool WriteFloat(string WriteAddress, float WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        public override double ReadDouble(string ReadAddress)
        {
            double result = 0;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<double> operateResult = this.siemensS7.ReadDouble(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content;
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return -1;
            }
        }

        public override bool WriteDouble(string WriteAddress, double WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        public string ReadString(string ReadAddress)
        {
            string result = "";

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<string> operateResult = this.siemensS7.ReadString(ReadAddress);

                    if (!operateResult.IsSuccess)
                    {
                        count++;
                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {
                        result = operateResult.Content.Replace("\0", "");
                        break;
                    }
                }

                return result;

            }
            catch (Exception ex)
            {
                return "";
            }
        }

        public bool WriteString(string WriteAddress, string WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {
                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.siemensS7.Write(WriteAddress, WriteData);

                    if (!operateResult.IsSuccess)
                    {
                        count++;

                    }

                    if ((count > 3) || operateResult.IsSuccess)
                    {

                        flag = operateResult.IsSuccess;

                        break;
                    }
                }
                return flag;
            }
            catch (Exception ex)
            {

                return false;
            }
        }
    }
}
