using Mihmerk.XmlConfig;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;

namespace TsLib.ProcessControl.Setting
{
    [Serializable]
    public class TaskConfig : IEquatable<TaskConfig>
    {
        public int ID { get; set; }
        public int CommTagID { get; set; }

        public int CommDataTagID { get; set; }

        public CommDataIOType CommDataIOType { get; set; }

        public string TaskName { get; set; }

        public object TargetValue { get; set; }

        public bool Equals(TaskConfig? other)
        {
            if (other == null)
                return false;
            return ID==other.ID&& CommTagID == other.CommTagID && CommDataTagID == other.CommDataTagID
                && TaskName == other.TaskName && CommDataIOType == other.CommDataIOType;
        }
    }

    public class TaskSettings : Settings
    {
        [SettingItem("TaskConfigList")]
        public List<TaskConfig> TaskConfigs
        {
            get
            {
                var info = (List<TaskConfig>)this["TaskConfigList"];
                if (info == null)
                {
                    info = new List<TaskConfig>();
                    this["TaskConfigList"] = info;
                }
                return info;
            }
            set
            {
                this["TaskConfigList"] = value;
            }
        }
    }
}
