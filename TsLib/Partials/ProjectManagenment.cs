using ParamLib;

namespace TsLib;

public partial class MainControl
{
    #region project management

    public List<string> GetProjectList()
    {
        List<string> list = new List<string>();

        string DesPath = Param.configPath + "\\Vision_Configs\\";

        DirectoryInfo DesFolder = new DirectoryInfo(DesPath);
        foreach (DirectoryInfo NextFolder in DesFolder.GetDirectories())
        {
            list.Add(NextFolder.Name);
        }

        return list;
    }

    public bool LoadProject(string name)
    {
        List<string> listProject = GetProjectList();
        bool bExit = false;
        for (int i = 0; i < listProject.Count; i++)
        {
            if (listProject[i] == name)
            {
                bExit = true;
                break;
            }
        }
        if (bExit == false)
            return false;

        Param.Project = name;
        GlobalData.publicData.b_Set = true;
        Param.Str_Path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\";

        if (i_FunctionIndex == FunctionIndex.MainPage)
        {
            if (GlobalData.publicData.b_Start)
            {
                DoStop();
            }
        }

        OnGunStateCallBack?.Invoke("remove", 0, null);
        AddGradientBackground?.Invoke(false, 1, 0, 1);

        b_Create = false;
        bool ret = LoadData();
        if (ret)
        {
            if (i_FunctionIndex == FunctionIndex.MainPage)
            {
                //if (!GlobalData.publicData.b_Start)
                //{
                //    DoStart();
                //}
            }
            else if (i_FunctionIndex == FunctionIndex.TeachingPage)
            {
                //InitTeaching();
            }

            LogHelper.Event_LogShow("已加载项目：" + name, true);
        }

        UpdateLabelContentAction?.Invoke("", null);

        return ret;
    }

    public bool CreateProject(string name)
    {
        GlobalData.publicData.b_Set = true;

        Param.Str_Path = Param.configPath + "\\Vision_Configs\\" + name + "\\";
        if (!Directory.Exists(Param.Str_Path))
        {
            Directory.CreateDirectory(Param.Str_Path);
        }
        else
        {
            LogHelper.Event_LogShow("创建工程失败！", true, LogLevel.Error);

            return false;
        }

        string xmlPath = Param.Str_Path + name + ".xml";

        XMLProcess XMLhelp = new XMLProcess(xmlPath);
        XMLhelp.CreateXmlDocument(xmlPath, "Project");

        GlobalData.publicData.b_Set = true;

        Param.Project = name;

        OnCreateProjectCallBack?.Invoke(name);

        string Str_Path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\";

        string tagetPath = Str_Path + "Setup.ini";
        if (!File.Exists(tagetPath))
        {
            File.Copy(Param.iniFileSrc, tagetPath);
            IniSysToolWrapper initarget = new IniSysToolWrapper(tagetPath);
            initarget.IniWriteValue("Config", "project", Param.Project);
            //initarget.IniWriteValue("Login", "logName", Param.LogName);
            File.Copy(tagetPath, Param.configPath + "\\Setup.ini", true);
            File.Copy(tagetPath, Param.iniFileBackup, true);
        }
        Param.IsChangeProject = true;
        Param.ReNew();
        UpdateAllCameraParam();
        UpdateLocateParam();
        if (Param.IsNeedReConnectCamera)
        {
            Param.IsNeedReConnectCamera = false;
            updatecameraParam();
        }
        b_Create = true;
        Readini_Excel();
        LoadData();
        /*SelectTechTab()*/
        OnGunStateCallBack?.Invoke("remove", 0, null);
        AddGradientBackground?.Invoke(false, 1, 0, 1);

        return true;
    }

    public bool DeleteProject(string name)
    {
        //if (string.IsNullOrWhiteSpace(name))
        //{
        //    LogHelper.Event_LogShow("工程名不能为空!", true, LogLevel.Warn);
        //    Param.OnShowMessageBoxCallBack?.Invoke("工程名不能为空!");
        //    return false;
        //}

        GlobalData.publicData.b_Set = false;

        string DestPath = Param.configPath + "\\Vision_Configs\\" + name;
        if (Directory.Exists(DestPath))
        {
            DeleteDirectory(DestPath);
            GlobalData.publicData.b_Set = true;
            Param.OnShowMessageBoxCallBack?.Invoke("已经删除!");
        }
        //else
        //{
        //    Param.OnShowMessageBoxCallBack?.Invoke("所选工程不存在!");
        //    LogHelper.Event_LogShow("所选工程不存在！", true, LogLevel.Error);
        //    return false;
        //}

        GlobalData.publicData.b_Set = true;
        return true;
    }

    #endregion
}
