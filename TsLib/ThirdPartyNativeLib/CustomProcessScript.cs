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
            //debug模式配合vs进行断点调试
            //#if DEBUG    
            //if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
            //#endif

            CommManager = commManager;
            MCControl = mcControl;
            CommInfoConfigList = commInfoConfigs;
            //********************在此处注册输出事件********************//
            MCControl.IDChangedEvent += MCControl_IDChangedEvent; //联机模式，扫码枪开关打开时，默认绑定的扫码输入处理事件
            //MCControl.DaoWeiEvent += MCControl_DaoWeiEvent;
            //MCControl.EnableGunEvent += MCControl_EnableGunEvent;
            //MCControl.OffSetEvent += MCControl_OffSetEvent;
            //MCControl.TightenFinishEvent += MCControl_TightenFinishEvent;
            //MCControl.OKResultEvent += MainControl_OKResultEvent;
            //MCControl.NGResultEvent += MainControl_NGResultEvent;
        }

        private void MCControl_IDChangedEvent(string text)
        {
            try
            {
                if (MCControl.GetState() == ProState.Offset)
                {
                    MCControl.ChangeProductID(text);//修改id
                    //MCControl.DoOffset();         //来料偏差
                }
                else
                {
                    LogHelper.Event_LogShow("流程正在运行中，不能扫码！", true, LogLevel.Info);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MainControl_OKResultEvent(UpdateInfo updatedata)
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MainControl_NGResultEvent(UpdateInfo updatedata)
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MCControl_TightenFinishEvent()
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MCControl_OffSetEvent(bool success)
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MCControl_EnableGunEvent(int gunId, bool enable)
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MCControl_DaoWeiEvent(bool state, int gunId, int num, float x, float y, float z)
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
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
            if (MCControl != null)
            {
                MCControl.IDChangedEvent -= MCControl_IDChangedEvent;
                //MCControl.DaoWeiEvent -= MCControl_DaoWeiEvent;
                //MCControl.EnableGunEvent -= MCControl_EnableGunEvent;
                //MCControl.OffSetEvent -= MCControl_OffSetEvent;
                //MCControl.TightenFinishEvent -= MCControl_TightenFinishEvent;
                //MCControl.OKResultEvent -= MainControl_OKResultEvent;
                //MCControl.NGResultEvent -= MainControl_NGResultEvent;
            }
        }
    }
}

