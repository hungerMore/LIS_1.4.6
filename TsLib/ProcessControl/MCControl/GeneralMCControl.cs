using John;
using NPOI.SS.Formula.Functions;
using ParamLib;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.MCControl
{
    public class GeneralMCControl : AbstractMCControl
    {
        public override event Action<bool, int, int, float, float, float> DaoWeiEvent;
        public override event Action<int, bool> EnableGunEvent;
        public override event Action<bool> OffSetEvent;
        public override event Action TightenFinishEvent;
        public override event Action<string> IDChangedEvent;
        public override event Action<UpdateInfo> OKResultEvent;
        public override event Action<UpdateInfo> NGResultEvent;

        public GeneralMCControl(MainControl mc) : base(mc) {}

        private void MainControl_OKResultEvent(UpdateInfo updatedata)
        {
            OKResultEvent?.Invoke(updatedata);
        }

        private void MainControl_NGResultEvent(UpdateInfo updatedata)
        {
            NGResultEvent?.Invoke(updatedata);
        }

        private void MainControl_IDChangedEvent(string id) 
        {
            IDChangedEvent?.Invoke(id);
        }

        private void MainControl_TightenFinishEvent()
        {
            TightenFinishEvent?.Invoke();
        }

        private void MainControl_EnableGunEvent(int gunId, bool enable)
        {
            EnableGunEvent?.Invoke(gunId, enable);
        }

        private void MainControl_DaoWeiEvent(bool state, int gunId, int num, float x, float y, float z)
        {
            DaoWeiEvent?.Invoke(state, gunId, num, x, y, z);
        }

        private void MainControl_OffSetCompletedEvent(bool success)
        {
            OffSetEvent?.Invoke(success);
        }

        public override bool ChangeProductID(string productID)
        {
            MainControl.OnUpdateProductIDCallBack?.Invoke(productID);
            return true;
        }

        public override bool ChangeTightenID(int num, int gunId)
        {
            if (!GlobalData.publicData.b_Depth&& MainControl.prostate==ProState.Run)
            {
                if(num<= 0|| num > MainControl.SumNum[gunId])
                {
                    LogHelper.Event_LogShow("发送的拧紧序号错误，无法完成拧紧序号切换！",true,LogLevel.Error);
                    return false;
                }
                bool ret = MainControl.SwitchCurScrew(num, gunId);

                return ret;
            }

            return false;
        }

        public override bool DoOffset()
        {
            //if (GlobalData.publicData.b_Depth)
            //{
                if (MainControl.prostate == ProState.Offset)
                {
                    bool ret = MainControl.DoOffset();
                    return ret;
                }
            //}
            return false;
        }

        public override bool LoadProject(string projectName)
        {
            List<string> listProject = MainControl.GetProjectList();//获取工程列表
            if (listProject.Contains(projectName))//判断该工程是否存在
            {
                MainControl.Clearjiexu();
                Param.CopyIniToProject();
                bool ret = MainControl.LoadProject(projectName);
                if (!ret)
                {
                    LogHelper.Event_LogShow("加载工程，读取示教数据失败！", true);
                    //return false;
                }

                MainControl.OnLoadProjectCallBack?.Invoke(projectName);//更新产品型号栏

                Param.IsChangeProject = true;
                string Str_Path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\";
                if (!Directory.Exists(Str_Path))
                {
                    Directory.CreateDirectory(Str_Path);
                }
                string tagetPath = Str_Path + "Setup.ini";
                if (!File.Exists(tagetPath))
                {
                    File.Copy(Param.iniFileSrc, tagetPath);
                    IniSysToolWrapper initarget = new IniSysToolWrapper(tagetPath);
                    initarget.IniWriteValue("Config", "project", Param.Project);
                    File.Copy(tagetPath, Param.configPath + "\\Setup.ini", true);
                    File.Copy(tagetPath, Param.iniFileBackup, true);
                }
                else
                {
                    File.Copy(tagetPath, Param.configPath + "\\Setup.ini", true);
                    File.Copy(tagetPath, Param.iniFileBackup, true);
                }
                if (Param.IsChangeProject)
                {
                    Param.ReNew();
                    MainControl.UpdateMainPageControlNum?.Invoke();
                    MainControl.LoadData();
                    if (Param.IsNeedReConnectCamera)
                    {
                        Param.IsNeedReConnectCamera = false;
                        MainControl.updatecameraParam();
                    }
                    else
                    {
                        MainControl?.DoStop();
                        MainControl.prostate = ProState.Offset;
                        MainControl.b_Clear = true;
                        GlobalData.publicData.b_Depth = true;
                        MainControl.DoStart();
                    }
                    MainControl.UpdateAllCameraParam();
                    MainControl.UpdateLocateParam();
                }
                return ret;
            }

            return false;

        }

        public override bool StopTighten()
        {
            if (!GlobalData.publicData.b_Depth)
            {
                MainControl.DoStop();
                MainControl.prostate = ProState.Offset;
                MainControl.b_Clear = true;
                GlobalData.publicData.b_Depth = true;
                MainControl.OnOffSetCallback?.Invoke(false, true);//来料偏差按钮可用

                if (Param.IsBarcodeGun)
                {
                    MainControl.b_RevMsg = true;
                }

                for (int i = 0; i < MainControl.List_xiaBiao.Count; i++)
                {
                    Xiabiao xia = new Xiabiao();
                    xia.b_Change = true;
                    xia.b_Type = MainControl.List_xiaBiao[i].b_Type;
                    xia.Gun_ID = MainControl.List_xiaBiao[i].Gun_ID;
                    xia.index = 1;  //lwb bug 不能是0，是从1开始的；0改为1
                    MainControl.List_xiaBiao[i] = xia;
                    MainControl.UpdateGunState(i); //将枪拧紧状态图标更新到wait
                    MainControl.UpdateGunPositionState(i); //将枪到位图像更新为wait
                }

                MainControl.DoStart();

                return true;
            }

            return false;
        }

        public override bool TightenNG(int gunId, float torque, float angle)
        {
            if (!GlobalData.publicData.b_Depth)
            {
                GlobalData.publicData.list_GunResult[gunId].b_Result = true;
                GlobalData.publicData.list_GunResult[gunId].str_Result = "NG";
                GlobalData.publicData.list_GunResult[gunId].d_toruqe = torque;
                GlobalData.publicData.list_GunResult[gunId].d_angle = angle;
                return true;

            }

            return false;
        }

        public override bool TightenOK(int gunId, float torque, float angle)
        {
            if (!GlobalData.publicData.b_Depth)
            {
                GlobalData.publicData.list_GunResult[gunId].b_Result = true;
                GlobalData.publicData.list_GunResult[gunId].str_Result = "OK";
                GlobalData.publicData.list_GunResult[gunId].d_toruqe = torque;
                GlobalData.publicData.list_GunResult[gunId].d_angle = angle;

                return true;
            }

            return false;
        }

        public override ProState GetState()
        {
            return MainControl.prostate;
        }

        public override bool SkipCurScrew()
        {
            bool ret = true;

            if (!GlobalData.publicData.b_Depth)
            {
                ret = MainControl.SkipCurScrew();
            }

            return ret;
        }

        public override void Initial()
        {
            MainControl.DaoWeiEvent += MainControl_DaoWeiEvent;
            MainControl.EnableGunEvent += MainControl_EnableGunEvent;
            MainControl.OffSetEvent += MainControl_OffSetCompletedEvent;
            MainControl.TightenFinishEvent += MainControl_TightenFinishEvent;
            MainControl.IDChangedEvent += MainControl_IDChangedEvent;
            MainControl.OKResultEvent += MainControl_OKResultEvent;
            MainControl.NGResultEvent += MainControl_NGResultEvent;
        }

        public override void UnInitial()
        {
            MainControl.DaoWeiEvent -= MainControl_DaoWeiEvent;
            MainControl.EnableGunEvent -= MainControl_EnableGunEvent;
            MainControl.OffSetEvent -= MainControl_OffSetCompletedEvent;
            MainControl.TightenFinishEvent -= MainControl_TightenFinishEvent;
            MainControl.IDChangedEvent -= MainControl_IDChangedEvent;
            MainControl.OKResultEvent -= MainControl_OKResultEvent;
            MainControl.NGResultEvent -= MainControl_NGResultEvent;
        }
    }
}
