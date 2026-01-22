using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.MCControl;
using TsLib.ProcessControl.Setting;
using System.Text.Json;
using John;

namespace TsLib.ProcessControl.Process
{
    /// <summary>
    /// 自定义流程脚本模板
    /// </summary>
    public class CustomProcess : IProcess
    {
        //通信管理，主要用于获取通信列表
        public CommManager CommManager { get; set; }
        //用于调用主流程的方法
        public AbstractMCControl MCControl { get; set; }
        //通信配置信息
        public List<CommInfoConfig> CommInfoConfigList { get; set; }


        public void Initial(CommManager commManager, AbstractMCControl mcControl, List<CommInfoConfig> commInfoConfigs)
        {
            CommManager = commManager;
            MCControl = mcControl;
            CommInfoConfigList = commInfoConfigs;
            //********************在此处注册输出事件********************//
            //MCControl.DaoWeiEvent += MCControl_DaoWeiEvent;
            //MCControl.EnableGunEvent += MCControl_EnableGunEvent;
            //MCControl.OffSetEvent += MCControl_OffSetEvent;
            //MCControl.TightenFinishEvent += MCControl_TightenFinishEvent;
            MCControl.IDChangedEvent += MCControl_IDChangedEvent;
            //MCControl.OKResultEvent += MainControl_OKResultEvent;
            //MCControl.NGResultEvent += MainControl_NGResultEvent;
        }

        private void MCControl_IDChangedEvent(string text)
        {
            LogHelper.Event_LogShow("IDChangedEvent触发", LogLevel.Info);

            if (!text.Equals(Param.productID))
            {
                if (MCControl.GetState() == ProState.Offset)
                {
                    bool ret = MCControl.LoadProject(text);
                    if (!ret)
                    {
                        LogHelper.Event_LogShow("切换工程失败", true, LogLevel.Error);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("切换工程" + text + "成功", LogLevel.Info);

                        MCControl.DoOffset();
                    }
                }
                else 
                {
                    LogHelper.Event_LogShow("流程正在运行中，不能切换工程", true, LogLevel.Info);
                }
            }
            else
            {
                LogHelper.Event_LogShow("产品型号不匹配", LogLevel.Info);
            }
        }

        private void MainControl_OKResultEvent(UpdataInfo updatedata)
        {
           
        }

        private void MainControl_NGResultEvent(UpdataInfo updatedata)
        {
           
        }
        private void MCControl_TightenFinishEvent()
        {
         
        }

        private void MCControl_OffSetEvent(bool success)
        {
            
        }

        private void MCControl_EnableGunEvent(int gunId, bool enable)
        {
            

        }

        private void MCControl_DaoWeiEvent(bool state, int gunId, int num, float x, float y, float z)
        {
            
        }
        //********************输入事件触发函数********************//
        public void Process(CommInfo commInfo, CommData commData)
        {         
            try
            {
               
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        
        }
        
        public void UnInitial()
        {
            //********************在此处卸载输出事件********************//
            //MCControl.DaoWeiEvent -= MCControl_DaoWeiEvent;
            //MCControl.EnableGunEvent -= MCControl_EnableGunEvent;
            //MCControl.OffSetEvent -= MCControl_OffSetEvent;
            //MCControl.TightenFinishEvent -= MCControl_TightenFinishEvent;
            //MCControl.IDChangedEvent -= MCControl_IDChangedEvent;
            //MCControl.OKResultEvent -= MainControl_OKResultEvent;
            //MCControl.NGResultEvent -= MainControl_NGResultEvent;
        }
    }
}

