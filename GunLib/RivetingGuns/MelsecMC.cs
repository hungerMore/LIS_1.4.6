using HslCommunication;
using HslCommunication.Profinet.Melsec;

namespace TsLib
{
    public class MelsecMC : Plc
    {
        private MelsecMcNet melsecMc;

        public MelsecMC(string ip, int port) : base(ip, port)
        {
            melsecMc = new MelsecMcNet(_ip, _port) { ConnectTimeOut = 3000 };
        }

        public override bool Connect()
        {
            OperateResult connect = melsecMc.ConnectServer();
            return connect.IsSuccess;
        }

        public override void Disconnect()
        {
            melsecMc.ConnectClose();
        }

        public override bool ReadBool(string ReadAddress)
        {
            bool result = false;

            int count = 0;

            try
            {
                for (int i = 0; i < _pintRetryCount; i++)
                {
                    OperateResult<bool> operateResult = this.melsecMc.ReadBool(ReadAddress);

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

        public override float ReadFloat(string ReadAddress)
        {
            throw new NotImplementedException();
        }
        public override ushort ReadUInt16(string ReadAddress)
        {
            throw new NotImplementedException();
        }
        public override bool WriteUInt16(string WriteAddress, ushort WriteData)
        {
            throw new NotImplementedException();
        }
        public override uint ReadUInt(string ReadAddress)
        {
            throw new NotImplementedException();
        }

        public override int ReadInt(string ReadAddress)
        {
            throw new NotImplementedException();
        }

        public override bool WriteBool(string WriteAddress, bool WriteData)
        {
            int count = 0;
            bool flag = false;
            try
            {

                for (int i = 1; i <= _pintRetryCount; i++)
                {

                    OperateResult operateResult = this.melsecMc.Write(WriteAddress, WriteData);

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

        public override bool WriteFloat(string WriteAddress, float WriteData)
        {
            throw new NotImplementedException();
        }

        public override bool WriteInt(string WriteAddress, int WriteData)
        {
            throw new NotImplementedException();
        }

        public override bool WriteUInt(string WriteAddress, uint WriteData)
        {
            throw new NotImplementedException();
        }

        public override double ReadDouble(string ReadAddress)
        {
            throw new NotImplementedException();
        }

        public override bool WriteDouble(string WriteAddress, double WriteData)
        {
            throw new NotImplementedException();
        }
    }
}
