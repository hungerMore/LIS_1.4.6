namespace TsLib
{
    public abstract class Plc
    {
        protected const int _pintRetryCount = 3;

        protected string _ip;

        protected int _port;

        public Plc(string ip, int port)
        {
            _ip = ip;
            _port = port;
        }

        public abstract bool Connect();
        public abstract bool ReadBool(string ReadAddress);
        public abstract bool WriteBool(string WriteAddress, bool WriteData);
        public abstract ushort ReadUInt16(string ReadAddress);
        public abstract bool WriteUInt16(string WriteAddress, ushort WriteData);
        public abstract uint ReadUInt(string ReadAddress);
        public abstract bool WriteUInt(string WriteAddress, uint WriteData);
        public abstract int ReadInt(string ReadAddress);
        public abstract bool WriteInt(string WriteAddress, int WriteData);
        public abstract float ReadFloat(string ReadAddress);
        public abstract bool WriteFloat(string WriteAddress, float WriteData);
        public abstract double ReadDouble(string ReadAddress);
        public abstract bool WriteDouble(string WriteAddress, double WriteData);
        public abstract void Disconnect();
    }
}
