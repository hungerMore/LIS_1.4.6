using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.MCControl
{
    public abstract class AbstractMCControl
    {
        public abstract event Action<bool, int, int, float, float, float> DaoWeiEvent;
        public abstract event Action<int, bool> EnableGunEvent;
        public abstract event Action<bool> OffSetEvent;
        public abstract event Action TightenFinishEvent;
        public abstract event Action<string> IDChangedEvent;
        public abstract event Action<UpdateInfo> OKResultEvent;
        public abstract event Action<UpdateInfo> NGResultEvent;

        private MainControl _mainControl;
        public MainControl MainControl
        {
            get => _mainControl;
        }

        public AbstractMCControl(MainControl mc)
        {
            _mainControl = mc;
        }

        public abstract void Initial();

        public abstract void UnInitial();

        /// <summary>
        /// 加载工程
        /// </summary>
        /// <param name="projectName"></param>
        /// <returns></returns>
        public abstract bool LoadProject(string projectName);

        /// <summary>
        /// 切换产品ID
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public abstract bool ChangeProductID(string productID);

        /// <summary>
        /// 触发来料偏差
        /// </summary>
        /// <returns></returns>
        public abstract bool DoOffset();

        /// <summary>
        /// 拧紧OK
        /// </summary>
        /// <param name="gunId"></param>
        /// <param name="torque"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public abstract bool TightenOK(int gunId, float torque, float angle);


        /// <summary>
        /// 拧紧NG
        /// </summary>
        /// <param name="gunId"></param>
        /// <param name="torque"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public abstract bool TightenNG(int gunId, float torque, float angle);

        /// <summary>
        /// 切换拧紧序号
        /// </summary>
        /// <param name="num"></param>
        /// <param name="gunId"></param>
        /// <returns></returns>
        public abstract bool ChangeTightenID(int num, int gunId);

        /// <summary>
        /// 停止拧紧
        /// </summary>
        /// <returns></returns>
        public abstract bool StopTighten();


        /// <summary>
        /// 获取流程状态
        /// </summary>
        /// <returns></returns>
        public abstract ProState GetState();

        /// <summary>
        /// 切换到下一个螺栓点
        /// </summary>
        /// <returns></returns>
        public abstract bool SkipCurScrew();
    }
}
