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
            MCControl.DaoWeiEvent += MCControl_DaoWeiEvent;
            //MCControl.EnableGunEvent += MCControl_EnableGunEvent;
            //MCControl.OffSetEvent += MCControl_OffSetEvent;
            MCControl.TightenFinishEvent += MCControl_TightenFinishEvent;
            //MCControl.IDChangedEvent += MCControl_IDChangedEvent;
            //MCControl.OKResultEvent += MainControl_OKResultEvent;
            //MCControl.NGResultEvent += MainControl_NGResultEvent;
        }

        private void MCControl_IDChangedEvent(string text)
        {

        }
        private void MainControl_OKResultEvent(UpdataInfo updatedata)
        {

        }

        private void MainControl_NGResultEvent(UpdataInfo updatedata)
        {

        }
        private void MCControl_TightenFinishEvent()
        {
            try
            {
                LogHelper.Event_LogShow("Enter MCControl_TightenFinishEvent", true);

                AbstractComm comm = CommManager.GetCommByID(0);

                CommString replyStr = new CommString();

                replyStr.Value = "#FIN$";

                if (comm.IsConnected)
                {
                    comm?.WriteValue(replyStr);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void MCControl_OffSetEvent(bool success)
        {

        }

        private void MCControl_EnableGunEvent(int gunId, bool enable)
        {


        }

        private void MCControl_DaoWeiEvent(bool state, int gunId, int num, float x, float y, float z)
        {
            try
            {
                LogHelper.Event_LogShow("Enter MCControl_DaoWeiEvent", true);
                AbstractComm comm = CommManager.GetCommByID(0);

                CommString replyStr = new CommString();

                if (state)
                {
                    LogHelper.Event_LogShow("Daowei OK", true);

                    replyStr.Value = "#OK$";
                }
                else
                {
                    LogHelper.Event_LogShow("Daowei NG", true);

                    replyStr.Value = "#NG$";
                }

                if (comm.IsConnected)
                {
                    comm?.WriteValue(replyStr);
                }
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
                LogHelper.Event_LogShow("Enter Process", true);

                AbstractComm comm = CommManager.GetCommByID(0);

                CommString commString = commData as CommString;

                if (commString.Value.Length == 0)
                {
                    return;
                }

                LogHelper.Event_LogShow("收到: " + commString.Value.ToString(), true);

                if (commString.Value.ToString().Substring(0, 2) == "##")
                {
                    CommString replyStr = new CommString();
                    string[] splitStr = commString.Value.ToString().Split("$");
                    string projectID = splitStr[0].Substring(2);

                    if (MCControl.GetState() == ProState.Offset)
                    {
                        bool ret = MCControl.LoadProject(projectID);
                        if (ret)
                        {
                            LogHelper.Event_LogShow("切换工程" + projectID + "成功", true);

                            replyStr.Value = "#TYPE$";
                        }
                        else
                        {
                            LogHelper.Event_LogShow("切换工程" + projectID + "失败", true);

                            replyStr.Value = "#NOTYPE$";
                        }

                    }
                    else
                    {
                        LogHelper.Event_LogShow("流程进行中，不能切换工程", true);

                        replyStr.Value = "#NOTYPE$";
                    }

                    if (comm.IsConnected)
                    {
                        comm?.WriteValue(replyStr);
                    }
                }

                if (commString.Value.ToString() == "#TRG$")
                {
                    CommString replyStr = new CommString();


                    if (MCControl.GetState() == ProState.Offset)
                    {
                        MCControl.DoOffset();

                        if (MCControl.GetState() == ProState.Run)
                        {
                            replyStr.Value = "#TRG$";

                            if (comm.IsConnected)
                            {
                                comm?.WriteValue(replyStr);
                            }
                        }
                    }
                    else
                    {
                        LogHelper.Event_LogShow("流程进行中, 不能触发", true);
                    }
                }

                if (commString.Value.ToString() == "#OK$")
                {
                    if (MCControl.GetState() == ProState.Run)
                    {
                        MCControl.SkipCurScrew();
                    }
                    else
                    {
                        LogHelper.Event_LogShow("流程还未开始，不能切换螺栓", true, LogLevel.Info, true);
                    }
                }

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

