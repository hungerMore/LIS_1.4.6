using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.MCControl;
using TsLib.ProcessControl.Setting;

namespace TsLib.ProcessControl.Process
{
    public class StandardProcess : IProcess
    {
        public CommManager CommManager { get; set; }

        public AbstractMCControl MCControl { get; set; }

        public List<CommInfoConfig> CommInfoConfigList { get; set; }

        private InputProcessor _processor;

        private string _projectName;

        private string _productID;

        private float[] _torque = new float[4];

        private float[] _angle = new float[4];

        private int[] _tightenNum = new int[4];

        public void Initial(CommManager commManager, AbstractMCControl mcControl, List<CommInfoConfig> commInfoConfigs)
        {
            CommManager = commManager;
            MCControl = mcControl;
            CommInfoConfigList = commInfoConfigs;

            _processor = new InputProcessor(commManager, mcControl, commInfoConfigs);

            

            MCControl.DaoWeiEvent += MCControl_DaoWeiEvent;
            MCControl.EnableGunEvent += MCControl_EnableGunEvent;
            MCControl.OffSetEvent += MCControl_OffSetEvent;
            MCControl.TightenFinishEvent += MCControl_TightenFinishEvent;
            MCControl.OKResultEvent += MCControl_OKResultEvent;
            MCControl.NGResultEvent += MCControl_NGResultEvent;
        }

        private void MCControl_NGResultEvent(ParamLib.UpdateInfo obj)
        {
            CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.单颗螺丝拧紧NG, true);
        }

        private void MCControl_OKResultEvent(ParamLib.UpdateInfo obj)
        {
            CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.单颗螺丝拧紧OK, true);
        }

        private void MCControl_TightenFinishEvent()
        {
            CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.所有螺丝拧紧完成, true);
            //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.停止拧紧完成, false);
            //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.触发流程完成, false);
            //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.加载工程完成, false);
            //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.设置产品ID完成, false);
        }

        private void MCControl_OffSetEvent(bool success)
        {
            //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.所有螺丝拧紧完成, false);
            CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.触发流程完成, success);
            //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.停止拧紧完成, false);
        }

        private void MCControl_EnableGunEvent(int gunId, bool enable)
        {
            if (gunId == 0)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1使能, enable);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1不使能, !enable);
            }
            else if (gunId == 1)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2使能, enable);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2不使能, !enable);
            }
            else if (gunId == 2)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3使能, enable);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3不使能, !enable);
            }
            else if (gunId == 3)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4使能, enable);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4不使能, !enable);
            }
        }

        private void MCControl_DaoWeiEvent(bool state, int gunId, int num, float x, float y, float z)
        {
            if (gunId == 0)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1到位信号, state);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1拧紧序号, num);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1坐标X, x);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1坐标Y, y);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1坐标Z, z);
            }
            else if (gunId == 1)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2到位信号, state);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2拧紧序号, num);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2坐标X, x);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2坐标Y, y);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2坐标Z, z);
            }
            else if (gunId == 2)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3到位信号, state);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3拧紧序号, num);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3坐标X, x);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3坐标Y, y);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3坐标Z, z);
            }
            else if (gunId == 3)
            {
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4到位信号, state);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4拧紧序号, num);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4坐标X, x);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4坐标Y, y);
                CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4坐标Z, z);
            }
        }

        public void Process(CommInfo commInfo, CommData commData)
        {
            _processor.ProcessMessage(commInfo, commData);
        }

        public void UnInitial()
        {
            MCControl.DaoWeiEvent -= MCControl_DaoWeiEvent;
            MCControl.EnableGunEvent -= MCControl_EnableGunEvent;
            MCControl.OffSetEvent -= MCControl_OffSetEvent;
            MCControl.TightenFinishEvent -= MCControl_TightenFinishEvent;
            MCControl.OKResultEvent -= MCControl_OKResultEvent;
            MCControl.NGResultEvent -= MCControl_NGResultEvent;
        }
    }
}