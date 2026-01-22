using HslCommunication.ModBus;
using HslCommunication;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NPOI.SS.Formula.Functions;

namespace TsLib.ProcessControl.Communication.Protocol
{
    public class ModbusRtuComm : AbstractComm
    {

        private ModbusRtu _modbusRtu = null;

        private bool _isConnected = false;

        public ModbusRtuComm(CommInfo info) : base(info)
        {
            _modbusRtu = new ModbusRtu();
            _modbusRtu.SerialPortInni(sp =>
            {
                sp.PortName = info.IP;
                sp.BaudRate = info.Port;
                sp.DataBits = 8;
                sp.StopBits = System.IO.Ports.StopBits.One;
                sp.Parity = System.IO.Ports.Parity.None;
            });
            _modbusRtu.DataFormat= HslCommunication.Core.DataFormat.CDAB;
            _modbusRtu.ReceiveTimeout = 1000;
        }

        public override event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public override bool Connect()
        {
            try
            {
                _modbusRtu.Open();
                if (_modbusRtu.IsOpen())
                {
                    _isConnected = true;
                }
                else
                {
                    _isConnected = false;
                }
            }
            catch (Exception)
            {
                _isConnected = false;
            }
            
            ConnectStateChangedEvent?.Invoke(Info, _isConnected, "");
            return _isConnected;
        }

        public override void DisConnect()
        {
            if (_isConnected)
            {
                _modbusRtu.Close();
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
            //if(!address.Contains("x="))
            //{
            //    address = "x=2;" + address;
            //}
            OperateResult<bool> operateResult = _modbusRtu.ReadBool(address);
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
            return 0.0;
        }

        protected override float ReadFloat(string address)
        {
            OperateResult<float> operateResult = _modbusRtu.ReadFloat(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0f;
        }

        protected override int ReadInt(string address)
        {
            OperateResult<int> operateResult = _modbusRtu.ReadInt32(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0;
        }

        protected override string ReadString(string address, int length)
        {
            OperateResult<string> operateResult=  _modbusRtu.ReadString(address,(ushort)length);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content.TrimEnd('\0');
            }
            return string.Empty;
        }

        protected override void WriteBool(string address, bool val)
        {
            _modbusRtu.Write(address, val);
        }

        protected override void WriteDouble(string address, double val)
        {
        
        }

        protected override void WriteFloat(string address, float val)
        {
            _modbusRtu.Write(address, val);
        }

        protected override void WriteInt(string address, int val)
        {
            OperateResult res= _modbusRtu.Write(address, (short)val);
            if (res.IsSuccess)
            {
            }
        }

        protected override void WriteString(string address, string val, int length)
        {
            OperateResult res = _modbusRtu.Write(address, val);
            if (res.IsSuccess)
            {
            }
        }
    }
}
