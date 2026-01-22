using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib;

namespace GunLib.Guns
{
    public class LIYOUTECGun : Gun
    {
        public LIYOUTECGun(int id, string name, string conn_mode, string default_pset, string net_ip, int net_port, string serial_port, string serial_baud) : base(id, name, conn_mode, default_pset, net_ip, net_port, serial_port, serial_baud)
        {
        }

        //关闭连接
        public override void Close()
        {
            throw new NotImplementedException();
        }

        //关闭使能
        public override void Disable(int index = -1)
        {
            throw new NotImplementedException();
        }

        //打开使能
        public override void Enable(int index = -1)
        {
            throw new NotImplementedException();
        }

        public override List<string> GetPsetList()
        {
            throw new NotImplementedException();
        }

        public override bool GetStatus()
        {
            throw new NotImplementedException();
        }

        //连接电枪
        public override void Open()
        {
            throw new NotImplementedException();
        }

        public override void SaveMessage(bool enable)
        {
            throw new NotImplementedException();
        }

        public override void SetPset(string id)
        {
            throw new NotImplementedException();
        }
    }
}
