using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.Utils;
using Microsoft.CodeAnalysis;
using ParamLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using TsLib.Uitils;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// TrackingBoardTypeSittingWindow.xaml 的交互逻辑
    /// </summary>
    public partial class TrackingBoardTypeSittingWindow : Window
    {
        TrackingBoardTypeSittingWindowViewModel trackViewModel;
        List<string> trackingBoardTypeListOld;
        List<string> trackingBoardTypeList;
        public TrackingBoardTypeSittingWindow()
        {
            InitializeComponent();
            trackViewModel=new TrackingBoardTypeSittingWindowViewModel();
            this.DataContext = trackViewModel;
            trackViewModel.NumList = new ObservableCollection<int> {1, 2, 3 };
            trackViewModel.TrackingBoardTypes = new ObservableCollection<TrackingBoardTypeModel>();
            for (int i = 0; i < trackViewModel.NumList.ToList().Max(); i++)
            {
                trackViewModel.TrackingBoardTypes.Add(new TrackingBoardTypeModel() { Name = Theme.ILSTheme.GetString("trackingBoardType")+ (i+1).ToString(), IsVisbility=false });
            }
            string dstProject = Param.projectConfigPath + "\\" + Param.project + "\\";
            trackingBoardTypeListOld = GeneralStaticMethod.ReadTxtLine(dstProject + "Depth.txt");
            if(trackingBoardTypeListOld != null)
            trackViewModel.BoardNum = trackingBoardTypeListOld.Count;
            else
                trackViewModel.BoardNum = 0;
            for (int i = 0; i < trackViewModel.BoardNum; i++)
            {
                int index= Param.CalibBoardType_3_4_List.IndexOf(Enum.Parse<CalibBoardType_3_4>(Enum.GetName(typeof(CalibBoardType_3_4), Convert.ToInt32(trackingBoardTypeListOld[i]))));
                trackViewModel.TrackingBoardTypes[i].SelectedIndex = index;
            }
            trackViewModel.SureCommand = new RelayCommand(Button_Click);
        }

        private void Button_Click()
        {
            trackingBoardTypeList = new List<string>();
            List<int> list = trackViewModel.TrackingBoardTypes.Where(t => t.isVisbility == true).Select(x => (int)(Param.CalibBoardType_3_4_List[x.SelectedIndex])).ToList();
            trackingBoardTypeList = list.Select(x => x.ToString()).ToList();
            var repeat = trackingBoardTypeList.GroupBy(x => x)
               .Where(g => g.Count() > 1).Select(g => g.Key);
            if (repeat.Count() > 0)
            {
                MessageBox.Show("请选择不重复的随动板类型！");
                return;
            }
            var commonElements = Param.CalibList.Select(x => x.color).ToList().Intersect(list);
            if (commonElements.Any())
            {
                MessageBox.Show("请选择不同于标记板颜色的类型！");
                return;
            }
            else
            {
                bool areEqual = true;
                if (trackingBoardTypeListOld == null)
                {
                    areEqual = false;
                }
                else
                {
                    areEqual = new HashSet<string>(trackingBoardTypeListOld).SetEquals(trackingBoardTypeList);
                }

                if (!areEqual)
                {
                    bool isModify = MessageBox.Show("[如果已经保存随动模板图，将会删除随动模板图，需要重新保存] 是否确认修改？", "提示", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
                    if (isModify)
                    {
                        File.Delete(Param.projectConfigPath + "\\" + Param.project + "\\left.jpg");
                        File.Delete(Param.projectConfigPath + "\\" + Param.project + "\\right.jpg");

                        using (StreamWriter writer = new StreamWriter(Param.projectConfigPath + "\\" + Param.project + "\\Depth.txt"))
                        {
                            foreach (int t in list)
                            {
                                writer.WriteLine(t);
                            }
                        }
                    }
                    else
                    {
                        return;
                    }
                }
                this.Close();
            }
        }

    }

    public partial class TrackingBoardTypeSittingWindowViewModel:ObservableObject
    {
        public ObservableCollection<TrackingBoardTypeModel> TrackingBoardTypes { get; set; }
        public ObservableCollection<int> NumList { get; set; }

        [ObservableProperty]
        private int boardNum;

        partial void OnBoardNumChanged(int value)
        {
            for (int i=0; i< TrackingBoardTypes.Count; i++)
            {
                if(i<value)
                    TrackingBoardTypes[i].IsVisbility = true;
                else
                    TrackingBoardTypes[i].IsVisbility = false;
            }

        }
        public IRelayCommand SureCommand { get; set; }

    }
    public partial  class TrackingBoardTypeModel:ObservableObject
    {
        [ObservableProperty]
        public string name;
        [ObservableProperty]
        public int selectedIndex;
        [ObservableProperty]
        public bool isVisbility;
    }

}
