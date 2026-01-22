using HslCommunication;
using HslCommunication.Profinet.Melsec;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication.Protocol
{
    public class MelsecMCClientComm : AbstractComm
    {
        private MelsecMcNet _melsecMc = null;

        private bool _isConnected = false;

        public MelsecMCClientComm(CommInfo info) : base(info)
        {
            _melsecMc = new MelsecMcNet()
            {
                IpAddress = info.IP,
                Port = info.Port,
                ConnectTimeOut = 3000,
                ReceiveTimeOut = 1000
            };
        }

        public override event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public override bool Connect()
        {
            OperateResult operateResult = _melsecMc.ConnectServer();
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
                _melsecMc.ConnectClose();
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
            OperateResult<bool> operateResult = _melsecMc.ReadBool(address);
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
            OperateResult<double> operateResult = _melsecMc.ReadDouble(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0;
        }

        protected override float ReadFloat(string address)
        {
            OperateResult<float> operateResult = _melsecMc.ReadFloat(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0f;
        }

        protected override int ReadInt(string address)
        {
            OperateResult<int> operateResult = _melsecMc.ReadInt32(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0;
        }

        protected override string ReadString(string address, int length)
        {
            OperateResult<string> operateResult = _melsecMc.ReadString(address, (ushort)length);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content.TrimEnd('\0');
            }
            return string.Empty;
        }

        protected override void WriteBool(string address, bool val)
        {
            _melsecMc.Write(address, val);
        }

        protected override void WriteDouble(string address, double val)
        {
            _melsecMc.Write(address, val);
        }

        protected override void WriteFloat(string address, float val)
        {
            _melsecMc.Write(address, val);
        }

        protected override void WriteInt(string address, int val)
        {
            _melsecMc.Write(address, val);
        }

        protected override void WriteString(string address, string val, int length)
        {
            _melsecMc.Write(address, val);
        }
    }
}
