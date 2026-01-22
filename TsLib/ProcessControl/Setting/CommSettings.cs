using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using Mihmerk.XmlConfig;
using TsLib.ProcessControl.Communication;


namespace TsLib.ProcessControl.Setting
{
    [Serializable]
    public class CommInfoConfig : IEquatable<CommInfoConfig>
    {
        public int TagID { get; set; }

        public CommProtocolType CommType { get; set; }

        public string IP { get; set; }

        public int Port { get; set; }

        public bool IsHeartBeatOpen { get; set; }

        public string HeartBeatAddress { get; set; }

        public List<CommDataConfig> CommDatas { get; set; } = new List<CommDataConfig>();

        public List<CommTaskConfig> CommTasks { get; set; } = new List<CommTaskConfig>();

        public CommInfoConfig()
        {
        }

        public CommInfoConfig(int tagID, CommProtocolType commType, string ip, int port, bool isHeartBeatOpen, string heartBeatAddress, List<CommDataConfig> commDatas)
        {
            TagID = tagID;
            CommType = commType;
            IP = ip;
            Port = port;
            IsHeartBeatOpen = isHeartBeatOpen;
            HeartBeatAddress = heartBeatAddress;
            CommDatas = commDatas;
        }

        public bool Equals(CommInfoConfig? other)
        {
            if (other == null)
                return false;

            return TagID == other.TagID && CommType == other.CommType && IP == other.IP &&
                   Port == other.Port;
        }
    }

    [Serializable]
    public class CommDataConfig : IEquatable<CommDataConfig>
    {
        public int TagID { get; set; }

        public CommDataType CommDataType { get; set; }

        public CommDataIOType CommDataIOType { get; set; }

        public string Address { get; set; }

        public int Length { get; set; }

        public string Remark { get; set; }

        public CommDataConfig() { }

        public CommDataConfig(int tagID, CommDataType commDataType, CommDataIOType commDataIOType, string address, int length, string remark)
        {
            TagID = tagID;
            CommDataType = commDataType;
            CommDataIOType = commDataIOType;
            Address = address;
            Length = length;
            Remark = remark;
        }

        public bool Equals(CommDataConfig? other)
        {
            if (other == null)
                return false;

            return CommDataType == other.CommDataType &&
                   Address == other.Address && Length == other.Length;
        }
    }

    [Serializable]
    public class CommTaskConfig : IEquatable<CommTaskConfig>
    {
        public int ID { get; set; }
        public int CommTagID { get; set; }

        public int CommDataTagID { get; set; }

        public CommDataIOType CommDataIOType { get; set; }

        public string TaskName { get; set; }

        public object TargetValue { get; set; }
        [XmlIgnore]
        public bool B_SetTargetValue { get; set; }

        public bool Equals(CommTaskConfig? other)
        {
            if (other == null)
                return false;
            return ID == other.ID && CommTagID == other.CommTagID && CommDataTagID == other.CommDataTagID
                && TaskName == other.TaskName && CommDataIOType == other.CommDataIOType;
        }
    }

    public class CommSettings : Settings
    {
        [SettingItem("CommInfoConfigList")]
        public List<CommInfoConfig> CommInfoConfigs
        {
            get
            {
                var info = (List<CommInfoConfig>)this["CommInfoConfigList"];
                if (info == null)
                {
                    info = new List<CommInfoConfig>();
                    this["CommInfoConfigList"] = info;
                }
                return info;
            }
            set
            {
                this["CommInfoConfigList"] = value;
            }
        }
    }
}
