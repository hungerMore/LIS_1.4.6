using TsLib.DataTemplates.Attach.Attributes;
using NPOI.HSSF.Record.CF;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using TsLib.Mvvm;

namespace TsLib.DataTemplates.ViewModels
{
    //定位识别参数
    public class TemplateCalibPramViewModel : ObservableObject
    {
        public static string GetPath()
        {
            return Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Templates\\CalibParam\\";
        }

        public static void Save(TemplateCalibPramViewModel model)
        {
            Param.calib_Pram.ThreshValue_H_MIN = model.threshValue_H_MIN;

            Param.ModifyListAdd("CalibPram", "threshValue_H_MIN", model.threshValue_H_MIN.ToString());

            Param.calib_Pram.ThreshValue_H = model.ThreshValue_H;

            Param.ModifyListAdd("CalibPram", "threshValue_H", model.ThreshValue_H.ToString());

            Param.calib_Pram.ThreshValue_L = model.ThreshValue_L;

            Param.ModifyListAdd("CalibPram", "threshValue_L", model.ThreshValue_L.ToString());

            Param.calib_Pram.Radius = model.Radius;

            Param.ModifyListAdd("CalibPram", "Radius", model.Radius.ToString());

            Param.calib_Pram.Find = model.Find;

            Param.ModifyListAdd("CalibPram", "Find", model.Find.ToString());

            Param.calib_Pram.Area = model.Area;

            Param.ModifyListAdd("CalibPram", "Area", model.Area.ToString());

            Param.calib_Pram.Round = model.Round;

            Param.ModifyListAdd("CalibPram", "Round", model.Round.ToString());

            Param.calib_Pram.Delta = model.Delta;

            Param.ModifyListAdd("CalibPram", "Delta", model.Delta.ToString());

            Param.calib_Pram.Value = model.Value;

            Param.ModifyListAdd("CalibPram", "Value", model.Value.ToString());

            Param.calib_Pram.CornerYDis = model.CornerYDis;

            Param.ModifyListAdd("CalibPram", "cornerYDis", model.CornerYDis.ToString());

            Param.calib_Pram.FilterFarthest3DPointDis = model.FilterFarthest3DPointDis;

            Param.ModifyListAdd("CalibPram", "filterFarthest3DPointDis", model.FilterFarthest3DPointDis.ToString());

            Param.calib_Pram.FilterClosest3DPointDis = model.FilterClosest3DPointDis;

            Param.ModifyListAdd("CalibPram", "filterClosest3DPointDis", model.FilterClosest3DPointDis.ToString());

            Param.calib_Pram.Cluster3DPointDis = model.Cluster3DPointDis;

            Param.ModifyListAdd("CalibPram", "cluster3DPointDis", model.Cluster3DPointDis.ToString());

            Param.calib_Pram.ThetaMin = model.thetaMin;

            Param.ModifyListAdd("CalibPram", "thetaMin", model.thetaMin.ToString());

            Param.calib_Pram.ThetaMax = model.ThetaMax;

            Param.ModifyListAdd("CalibPram", "thetaMax", model.ThetaMax.ToString());

            Param.calib_Pram.Filter3DCulsterDis = model.Filter3DCulsterDis;

            Param.ModifyListAdd("CalibPram", "filter3DCulsterDis", model.Filter3DCulsterDis.ToString());
        }

        private int threshValue_H_MIN;

        [Range(0, 255)]
        public int ThreshValue_H_MIN //最小轮廓阈值
        {
            get { return threshValue_H_MIN; }
            set
            {
                threshValue_H_MIN = value;
                OnPropertyChanged();
            }
        }

        private float threshValue_H;

        [Range(0, 1)]
        public float ThreshValue_H //轮廓阈值系数
        {
            get { return threshValue_H; }
            set
            {
                threshValue_H = value;
                OnPropertyChanged();
            }
        }

        private int threshValue_L;

        [Range(0, 255)]
        public int ThreshValue_L //低阈值
        {
            get { return threshValue_L; }
            set
            {
                threshValue_L = value;
                OnPropertyChanged();
            }
        }

        private float round;

        [Range(0, 1)]
        public float Round //圆度
        {
            get { return round; }
            set
            {
                round = value;
                OnPropertyChanged();
            }
        }

        private int area;

        [Range(1, 1000)]
        public int Area //轮廓面积
        {
            get { return area; }
            set
            {
                area = value;
                OnPropertyChanged();
            }
        }

        private float radius;

        [Range(1, 10)]
        public float Radius //拟合误差
        {
            get { return radius; }
            set
            {
                radius = value;
                OnPropertyChanged();
            }
        }

        private int delta;

        [Range(1, 200)]
        public int Delta //灰度差值
        {
            get { return delta; }
            set
            {
                delta = value;
                OnPropertyChanged();
            }
        }

        private int val;

        [Range(1, 10)]
        public int Value //查询范围
        {
            get { return val; }
            set
            {
                val = value;
                OnPropertyChanged();
            }
        }

        private int find;

        [Range(1, 10)]
        public int Find //查询误差
        {
            get { return find; }
            set
            {
                find = value;
                OnPropertyChanged();
            }
        }

        private float cornerYDis;

        [Range(0, 5)]
        public float CornerYDis
        {
            get { return cornerYDis; }
            set
            {
                cornerYDis = value;
                OnPropertyChanged();
            }
        }

        private int filterFarthest3DPointDis;

        [Range(100, 200)]
        public int FilterFarthest3DPointDis
        {
            get { return filterFarthest3DPointDis; }
            set
            {
                filterFarthest3DPointDis = value;
                OnPropertyChanged();
            }
        }

        private int filterClosest3DPointDis;

        [Range(30, 40)]
        public int FilterClosest3DPointDis
        {
            get { return filterClosest3DPointDis; }
            set
            {
                filterClosest3DPointDis = value;
                OnPropertyChanged();
            }
        }

        private int cluster3DPointDis;

        [Range(100, 150)]
        public int Cluster3DPointDis
        {
            get { return cluster3DPointDis; }
            set
            {
                cluster3DPointDis = value;
                OnPropertyChanged();
            }
        }

        private int thetaMin;

        [Range(80, 90)]
        public int ThetaMin
        {
            get { return thetaMin; }
            set
            {
                thetaMin = value;
                OnPropertyChanged();
            }
        }

        private int thetaMax;

        [Range(90, 100)]
        public int ThetaMax
        {
            get { return thetaMax; }
            set
            {
                thetaMax = value;
                OnPropertyChanged();
            }
        }

        private float filter3DCulsterDis;

        [Range(0, 5)]
        public float Filter3DCulsterDis
        {
            get { return filter3DCulsterDis; }
            set
            {
                filter3DCulsterDis = value;
                OnPropertyChanged();
            }
        }


        private int gainValue;
        [Range(-1, 255)]
        public int GainValue
        {
            get { return gainValue; }
            set { gainValue = value;
                OnPropertyChanged();
            }
        }

        private int exposure;
        [Range(70, 1088)]
        public int Exposure
        {
            get { return exposure; }
            set { exposure = value;
                OnPropertyChanged();
            }
        }

        private int alogGain;
        [Range(-1, 3)]
        public int AlogGain
        {
            get { return alogGain; }
            set { alogGain = value;
                OnPropertyChanged();
            }
        }

        private bool isNormalEnable;
        [XmlIgnore]
        public bool IsNormalEnable
        {
            get { return isNormalEnable; }
            set
            {
                isNormalEnable = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsOnlineCalEnable));
            }
        }

        public static int _selectedCameraID;
        public static int selectedCameraID
        {
            get { return _selectedCameraID; }
            set
            {
                _selectedCameraID = value;
            }
        }

        public  int selectedID
        {
            get { return selectedCameraID; }
            set
            {
                selectedCameraID = value;
                OnPropertyChanged();
            }
        }

        private List<string> camIDList;

        public List<string> CamIDList
        {
            get {
                if(camIDList==null)
                    camIDList = new List<string>();
                camIDList.Clear();
                foreach (var item in Param.CamList)
                {
                    camIDList?.Add(item.CamSn.ToString());
                }
                return camIDList; }
            set { camIDList = value;
                OnPropertyChanged();
            }
        }

        private bool isOnlineEnable;
        [XmlIgnore]
        public bool IsOnlineEnable
        {
            get { 
                return isOnlineEnable; }
            set
            {
                isOnlineEnable = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsOnlineCalEnable));
            }
        }

        private bool isOfflineEnable;
        [XmlIgnore]
        public bool IsOfflineEnable
        {
            get { 
                return isOfflineEnable; }
            set
            {
                isOfflineEnable = value;
                OnPropertyChanged();
            }
        }

        [XmlIgnore]
        public bool IsOnlineCalEnable
        {
            get { return isOnlineEnable && isNormalEnable; }
            set { }
        }


    }
}
