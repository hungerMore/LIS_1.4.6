using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib
{
    /// <summary>
    /// 电枪测试
    /// </summary>
    public class GunTest
    {
        public Gun_Info Gun_Commu;

        public GunTest()
        {
            Gun_Commu = new Gun_Info();
        }

        /// <summary>
        /// 电枪信息初始化
        /// </summary>
        public void Init()
        {
            try
            {

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
          
        }

       


    }
}
