using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Threetone.Common.Models模型
{
    public class BaseDto : INotifyPropertyChanged   // 通知客户端属性值已更改。
    {
        public event PropertyChangedEventHandler PropertyChanged;


        /// <summary>
        /// 实现通知更新
        /// </summary>
        /// <param name="propertyName"></param>
        public void OnPropertyChanged通知绑定([CallerMemberName] string propertyName = "")    // CallerMemberName：自动获取
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
