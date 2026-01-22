using Mihmerk.XmlConfig;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;

namespace TsLib.ProcessControl.Setting
{
    public class SettingsHelper
    {
        static string commSettingsFilePath = Param.scriptPath + "\\CommSettings.xml";

        //static string taskSettingsFilePath = Param.scriptPath + "\\TaskSettings.xml";
        public static List<CommInfoConfig> GetCommSettings()
        {
            commSettingsFilePath = Param.scriptPath + "\\CommSettings.xml";
            //taskSettingsFilePath = Param.scriptPath + "\\TaskSettings.xml";
            SettingsManager.SetCurrentSettings<CommSettings>(commSettingsFilePath, null);

            if (File.Exists(commSettingsFilePath))
            {
                try
                {
                    SettingsManager.Load();
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow($"加载通讯xml配置文件失败：{ex.ToString()}", true, LogLevel.Error);
                    File.Delete(commSettingsFilePath);
                    SettingsManager.GetSettings<CommSettings>().CommInfoConfigs = new List<CommInfoConfig>();
                    SettingsManager.Save();
                }
            }
            else
            {
                SettingsManager.GetSettings<CommSettings>().CommInfoConfigs = new List<CommInfoConfig>();
                SettingsManager.Save();
            }
            return SettingsManager.GetSettings<CommSettings>().CommInfoConfigs;
        }

        public static List<CommInfoConfig> GetCommSettings(string path)
        {
            if(path=="")
            {
                path= Param.scriptPath + "\\CommSettings.xml";
            }
            //taskSettingsFilePath = Param.scriptPath + "\\TaskSettings.xml";
            SettingsManager.SetCurrentSettings<CommSettings>(path, null);

            if (File.Exists(path))
            {
                try
                {
                    SettingsManager.Load();
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow($"加载通讯xml配置文件失败：{ex.ToString()}", true, LogLevel.Error);
                    File.Delete(path);
                    SettingsManager.GetSettings<CommSettings>().CommInfoConfigs = new List<CommInfoConfig>();
                    SettingsManager.Save();
                }
            }
            else
            {
                SettingsManager.GetSettings<CommSettings>().CommInfoConfigs = new List<CommInfoConfig>();
                SettingsManager.Save();
            }
            return SettingsManager.GetSettings<CommSettings>().CommInfoConfigs;
        }

        //public static void SetCommSettings(List<CommInfoConfig> commInfoConfigs)
        //{
        //    SettingsManager.SetCurrentSettings<CommSettings>(commSettingsFilePath, null);
        //    if (File.Exists(commSettingsFilePath))
        //    {
        //        File.Delete(commSettingsFilePath);
        //    }
        //    SettingsManager.GetSettings<CommSettings>().CommInfoConfigs = commInfoConfigs;
        //    SettingsManager.Save();
        //}

        public static void SetCommSettings(List<CommInfoConfig> commInfoConfigs,string path)
        {
            if (path == "")
                path = commSettingsFilePath;
            SettingsManager.SetCurrentSettings<CommSettings>(path, null);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            SettingsManager.GetSettings<CommSettings>().CommInfoConfigs = commInfoConfigs;
            SettingsManager.Save();
        }
        //public static List<TaskConfig> GetTaskSettings()
        //{           
        //    SettingsManager.SetCurrentSettings<TaskSettings>(taskSettingsFilePath, null);
        //    if (File.Exists(taskSettingsFilePath))
        //    {
        //        try
        //        {
        //            SettingsManager.Load();
        //        }
        //        catch (Exception ex)
        //        {
        //            LogHelper.Event_LogShow($"加载任务xml配置文件失败：{ex.ToString()}", true, LogLevel.Error);
        //            File.Delete(taskSettingsFilePath);
        //            SettingsManager.GetSettings<TaskSettings>().TaskConfigs = new List<TaskConfig>();
        //            SettingsManager.Save();
        //        }
        //    }
        //    else
        //    {
        //        SettingsManager.GetSettings<TaskSettings>().TaskConfigs = new List<TaskConfig>();               
        //        SettingsManager.Save();
        //    }


        //    return SettingsManager.GetSettings<TaskSettings>().TaskConfigs;
        //}

        //public static void SetTaskSettings(List<TaskConfig> taskConfigs)
        //{
        //    SettingsManager.SetCurrentSettings<TaskSettings>(taskSettingsFilePath, null);
        //    if (File.Exists(taskSettingsFilePath))
        //    {
        //        File.Delete(taskSettingsFilePath);
        //    }
        //    SettingsManager.GetSettings<TaskSettings>().TaskConfigs = taskConfigs;
        //    SettingsManager.Save();
        //}

    }
}
