using HslCommunication;
using HslCommunication.ModBus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication.Protocol
{
    public class ModbusTcpClientComm : AbstractComm
    {

        private ModbusTcpNet _modbusTcp = null;

        private bool _isConnected = false;

        public ModbusTcpClientComm(CommInfo info) : base(info)
        {
            _modbusTcp = new ModbusTcpNet()
            {
                IpAddress = info.IP,
                Port = info.Port,
                ConnectTimeOut = 3000,
                ReceiveTimeOut = 1000
            };
            _modbusTcp.DataFormat = HslCommunication.Core.DataFormat.CDAB;
        }

        public override event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public override bool Connect()
        {
            OperateResult operateResult = _modbusTcp.ConnectServer();
            if (operateResult.IsSuccess)
            {
                _isConnected = true;
            }
            else
            {
                _isConnected = false;
            }
            ConnectStateChangedEvent?.Invoke(Info, _isConnected, operateResult.Message);
            return _isConnected;
        }

        public override void DisConnect()
        {
            if (_isConnected)
            {
                _modbusTcp.ConnectClose();
                _isConnected = false;
            }
        }

        public override bool GetConnected()
        {
            return _isConnected;
        }

        protected override void HeartBeat(string address, bool val)
        {
            base.HeartBeat(address, val);
            ReadBool(address);
            if (errorCode != 0)
                _isConnected = false;
            else
                _isConnected = true;
        }

        protected override bool ReadBool(string address)
        {
            //if (!address.Contains("x="))
            //{
            //    address = "x=2;" + address;
            //}
            OperateResult<bool> operateResult = _modbusTcp.ReadBool(address);
            if (operateResult.IsSuccess)
            {
                errorCode = operateResult.ErrorCode;
                return operateResult.Content;
            }
            else
            {
                errorCode = operateResult.ErrorCode;
            }
            return false;
        }

        protected override double ReadDouble(string address)
        {
            OperateResult<double> operateResult = _modbusTcp.ReadDouble(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0;
        }

        protected override float ReadFloat(string address)
        {
            OperateResult<float> operateResult = _modbusTcp.ReadFloat(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0f;
        }

        protected override int ReadInt(string address)
        {
            OperateResult<int> operateResult = _modbusTcp.ReadInt32(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0;
        }

        protected override string ReadString(string address, int length)
        {
            OperateResult<string> operateResult = _modbusTcp.ReadString(address, (ushort)length);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content.TrimEnd('\0');
            }
            return string.Empty;
        }

        protected override void WriteBool(string address, bool val)
        {
            _modbusTcp.Write(address, val);
        }

        protected override void WriteDouble(string address, double val)
        {
            _modbusTcp.Write(address, val);
        }

        protected override void WriteFloat(string address, float val)
        {
            _modbusTcp.Write(address, val);
        }

        protected override void WriteInt(string address, int val)
        {
            _modbusTcp.Write(address, val);
        }

        protected override void WriteString(string address, string val, int length)
        {
            _modbusTcp.Write(address, val);
        }
    }
}
