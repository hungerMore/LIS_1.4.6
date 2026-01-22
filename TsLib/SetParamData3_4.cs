using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.DataTemplates.Attach.Validation;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using TsLib.DataTemplates.Attach.Attributes;

namespace TsLib
{
    public partial class LocateParamData3_4 : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        [ObservableProperty]
        [Range(-1, 255)]
        private int gainValue;
        [ObservableProperty]
        [Range(70, 1088)]
        private int exposure;
        [ObservableProperty]
        [Range(-1, 3)]
        private int alogGain;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOnlineCalEnable))]
        private bool isOnlineEnable;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOnlineCalEnable))]
        private bool isNormalEnable;
        [ObservableProperty]
        private int selectedID = 0;
        [ObservableProperty]
        [Range(1, 10000)]
        private int markBoardHeight;
        [ObservableProperty]
        [Range(200, 500)]
        private int markBoardDepthField;
        public bool IsOnlineCalEnable
        {
            get { return isOnlineEnable && isNormalEnable; }
            set { }
        }



        private List<string> camIDList;

        public List<string> CamIDList
        {
            get
            {
                if (camIDList == null)
                    camIDList = new List<string>();
                camIDList.Clear();
                foreach (var item in Param.CamList)
                {
                    camIDList?.Add(item.CamSn.ToString());
                }
                return camIDList;
            }
        }

        partial void OnSelectedIDChanged(int value)
        {
            Exposure = Param.CamList[value].Exposure;

            AlogGain = Param.CamList[value].AlogGain;

            GainValue = Param.CamList[value].GainValue;
        }

        public LocateParamData3_4()
        {
            OnSelectedIDChanged(0);
            markBoardHeight = Param.markBoardHeight;
            markBoardDepthField = Param.markBoardDepthField;
            LostFocusCommand = new RelayCommand<object>(OnLostFocus);
        }
        public ICommand LostFocusCommand { get;  }
        
        public Action<object> OnLostFocusAction { get; set; }
        private void OnLostFocus(object t)
        {
            OnLostFocusAction?.Invoke(t);
        }
    }
}
