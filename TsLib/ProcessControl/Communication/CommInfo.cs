using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication
{
    [AttributeUsage(AttributeTargets.Field)]
    public class EnumTypeAttribute : Attribute
    {
        public string Type { get; }

        public EnumTypeAttribute(string type)
        {
            Type = type;
        }
    }

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class IsLenthEditableAttribute : Attribute
    {
        public string Key { get; }
        public bool Type { get; }

        public IsLenthEditableAttribute(string key, bool type)
        {
            Key = key;
            Type = type;
        }
    }

    //public enum CommProtocolType
    //{
    //    TcpServer,
    //    TcpClient,
    //    ModbusTcpClient,
    //    ModbusRtu,
    //    SiemensS7Client,
    //    MelsecMCClient
    //}

    public enum CommProtocolType
    {
        TcpServer,
        TcpClient,
        SiemensS7Client,
        ModbusRtu,
        ModbusTcpClient,
        MelsecMCClient
    }

    public enum CommDataType
    {
        CommBool,
        CommInt,
        CommFloat,
        CommDouble,
        CommString
    }

    public enum CommDataIOType
    {
        Input,
        Output
    }

    public enum InputTaskType
    {
        [EnumType("CommBool")]
        触发流程,
        [IsLenthEditableAttribute("SiemensS7Client", true)]
        [EnumType("CommString")]
        输入工程名,
        [IsLenthEditableAttribute("SiemensS7Client", true)]
        [EnumType("CommString")]
        输入产品ID,
        [EnumType("CommBool")]
        加载工程,
        [EnumType("CommBool")]
        设置产品ID,
        [EnumType("CommBool")]
        停止拧紧,

        [EnumType("CommBool")]
        电枪1拧紧OK,
        [EnumType("CommBool")]
        电枪1拧紧NG,
        [EnumType("CommInt")]
        电枪1拧紧序号,
        [EnumType("CommBool")]
        电枪1切换拧紧序号,
        [EnumType("CommFloat")]
        电枪1扭矩,
        [EnumType("CommFloat")]
        电枪1角度,

        [EnumType("CommBool")]
        电枪2拧紧OK,
        [EnumType("CommBool")]
        电枪2拧紧NG,
        [EnumType("CommInt")]
        电枪2拧紧序号,
        [EnumType("CommBool")]
        电枪2切换拧紧序号,
        [EnumType("CommFloat")]
        电枪2扭矩,
        [EnumType("CommFloat")]
        电枪2角度,

        [EnumType("CommBool")]
        电枪3拧紧OK,
        [EnumType("CommBool")]
        电枪3拧紧NG,
        [EnumType("CommInt")]
        电枪3拧紧序号,
        [EnumType("CommBool")]
        电枪3切换拧紧序号,
        [EnumType("CommFloat")]
        电枪3扭矩,
        [EnumType("CommFloat")]
        电枪3角度,

        [EnumType("CommBool")]
        电枪4拧紧OK,
        [EnumType("CommBool")]
        电枪4拧紧NG,
        [EnumType("CommInt")]
        电枪4拧紧序号,
        [EnumType("CommBool")]
        电枪4切换拧紧序号,
        [EnumType("CommFloat")]
        电枪4扭矩,
        [EnumType("CommFloat")]
        电枪4角度,
    }

    public enum OutputTaskType
    {
        [EnumType("CommBool")]
        触发流程完成,
        [IsLenthEditableAttribute("SiemensS7Client", false)]
        [EnumType("CommString")]
        工程名,
        [IsLenthEditableAttribute("SiemensS7Client", false)]
        [EnumType("CommString")]
        产品ID,
        [EnumType("CommBool")]
        加载工程完成,
        [EnumType("CommBool")]
        设置产品ID完成,
        [EnumType("CommBool")]
        停止拧紧完成,
        [EnumType("CommBool")]
        所有螺丝拧紧完成,
        [EnumType("CommBool")]
        单颗螺丝拧紧OK,
        [EnumType("CommBool")]
        单颗螺丝拧紧NG,

        [EnumType("CommBool")]
        电枪1到位信号,
        [EnumType("CommInt")]
        电枪1拧紧序号,
        [EnumType("CommBool")]
        电枪1切换拧紧序号完成,
        [EnumType("CommFloat")]
        电枪1坐标X,
        [EnumType("CommFloat")]
        电枪1坐标Y,
        [EnumType("CommFloat")]
        电枪1坐标Z,
        [EnumType("CommBool")]
        电枪1使能,
        [EnumType("CommBool")]
        电枪1不使能,
        //[EnumType("CommString")]
        //电枪1Pset,
        //[EnumType("CommBool")]
        //切换电枪1Pset,

        [EnumType("CommBool")]
        电枪2到位信号,
        [EnumType("CommInt")]
        电枪2拧紧序号,
        [EnumType("CommBool")]
        电枪2切换拧紧序号完成,
        [EnumType("CommFloat")]
        电枪2坐标X,
        [EnumType("CommFloat")]
        电枪2坐标Y,
        [EnumType("CommFloat")]
        电枪2坐标Z,
        [EnumType("CommBool")]
        电枪2使能,
        [EnumType("CommBool")]
        电枪2不使能,
        //[EnumType("CommString")]
        //电枪2Pset,
        //[EnumType("CommBool")]
        //切换电枪2Pset,

        [EnumType("CommBool")]
        电枪3到位信号,
        [EnumType("CommInt")]
        电枪3拧紧序号,
        [EnumType("CommBool")]
        电枪3切换拧紧序号完成,
        [EnumType("CommFloat")]
        电枪3坐标X,
        [EnumType("CommFloat")]
        电枪3坐标Y,
        [EnumType("CommFloat")]
        电枪3坐标Z,
        [EnumType("CommBool")]
        电枪3使能,
        [EnumType("CommBool")]
        电枪3不使能,
        //[EnumType("CommString")]
        //电枪3Pset,
        //[EnumType("CommBool")]
        //切换电枪3Pset,

        [EnumType("CommBool")]
        电枪4到位信号,
        [EnumType("CommInt")]
        电枪4拧紧序号,
        [EnumType("CommBool")]
        电枪4切换拧紧序号完成,
        [EnumType("CommFloat")]
        电枪4坐标X,
        [EnumType("CommFloat")]
        电枪4坐标Y,
        [EnumType("CommFloat")]
        电枪4坐标Z,
        [EnumType("CommBool")]
        电枪4使能,
        [EnumType("CommBool")]
        电枪4不使能,
        //[EnumType("CommString")]
        //电枪4Pset,
        //[EnumType("CommBool")]
        //切换电枪4Pset
    }

    public class CommInfo
    {
        public int ID { get; set; }

        public string IP { get; set; }

        public int Port { get; set; }

        public CommProtocolType CommType { get; set; }

        public CommInfo() { }

        public CommInfo(int id, string ip, int port, CommProtocolType commType)
        {
            ID = id;
            IP = ip;
            Port = port;
            CommType = commType;
        }
    }
}
