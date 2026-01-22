using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication.Protocol;

namespace TsLib.ProcessControl.Communication
{
    /// <summary>
    /// 通讯工厂类,用于生产所需要的通讯类实例和通讯数据类实例
    /// </summary>
    public static class CommFactory
    {
        public static AbstractComm CreateComm(CommInfo commInfo)
        {
            switch (commInfo.CommType)
            {
                //case CommProtocolType.ModbusTcpClient:
                //    return new ModbusTcpClientComm(commInfo);
                case CommProtocolType.TcpClient:
                    return new TcpClientComm(commInfo);
                case CommProtocolType.TcpServer:
                    return new TcpServerComm(commInfo);
                case CommProtocolType.SiemensS7Client:
                    return new SiemensS7ClientComm(commInfo);
                //case CommProtocolType.MelsecMCClient:
                //    return new MelsecMCClientComm(commInfo);
                case CommProtocolType.ModbusRtu:
                    return new ModbusRtuComm(commInfo);
                case CommProtocolType.ModbusTcpClient:
                    return new ModbusTcpClientComm(commInfo);
                case CommProtocolType.MelsecMCClient:
                    return new MelsecMCClientComm(commInfo);
                default:
                    return null;
            }
        }

        public static CommData CreateCommData(CommDataType commDataType)
        {
            switch (commDataType)
            {
                case CommDataType.CommBool:
                    return new CommBool();
                case CommDataType.CommInt:
                    return new CommInt();
                case CommDataType.CommFloat:
                    return new CommFloat();
                case CommDataType.CommDouble:
                    return new CommDouble();
                case CommDataType.CommString:
                    return new CommString();
                default:
                    return null;
            }
        }

        public static CommData CreateCommData(string address, CommDataType commDataType,object value,int length)
        {
            try
            {
                switch (commDataType)
                {
                    case CommDataType.CommBool:
                        return new CommBool(0, address, (bool)value);
                    case CommDataType.CommInt:
                        return new CommInt(0,address,(int)value);
                    case CommDataType.CommFloat:
                        return new CommFloat(0,address,(float)value);
                    case CommDataType.CommDouble:
                        return new CommDouble(0,address,(double)value);
                    case CommDataType.CommString:
                        return new CommString(0,address,length,value.ToString());
                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow($"值类型转换出错：{ex.ToString()}", true, LogLevel.Error);
                return null;
            }
            
        }
    }
}
