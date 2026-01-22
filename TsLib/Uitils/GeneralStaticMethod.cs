using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.Uitils
{
    public class GeneralStaticMethod
    {
        public static List<string> ReadTxtLine(string filePath)
        {
            try
            {
                List<string> list = new List<string>();
                using (StreamReader sr = new StreamReader(filePath))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        list.Add(line);
                    }
                }
                return list;
            }
            catch (Exception ex)
            {
                return null;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
    }

    public static class AutoResetEventClass
    {
        public static AutoResetEvent monitorEvent = new AutoResetEvent(false);
        public static bool isEventSet = false;  // 全局变量用于跟踪状态

        // 设置事件并更新状态
        public static void SetEvent()
        {
            monitorEvent.Set();
            isEventSet = true;  
        }

        // 重置事件并更新状态
        public static void ResetEvent()
        {
            monitorEvent.Reset();
            isEventSet = false;  
        }

        // 等待事件并更新状态
        public static void WaitForEvent()
        {
            monitorEvent.WaitOne();
            isEventSet = false;  
        }

    }

}
