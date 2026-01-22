using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.MCControl;
using TsLib.ProcessControl.Setting;

namespace TsLib.ProcessControl.Process
{
    public interface IProcess
    {
        public CommManager CommManager { get; }
        public AbstractMCControl MCControl { get; }
        public List<CommInfoConfig> CommInfoConfigList { get; }

        public void Initial(CommManager commManager, AbstractMCControl mcControl, List<CommInfoConfig> commInfoConfigs);
        public void Process(CommInfo commInfo, CommData commData);

        public void UnInitial();
    }
}
