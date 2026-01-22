using Dm.Config;
using TsLib.DataTemplates.Attach.Attributes;
using Newtonsoft.Json;
using ParamLib;
using SqlSugar.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using TsLib.Mvvm;

namespace TsLib.DataTemplates.ViewModels
{
    //来料偏差参数
    public class TemplateDeviationViewModel : ObservableObject
    {
        public static string GetPath()
        {
            return Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Templates\\DeviationParam\\";
        }

        public static void Save(TemplateDeviationViewModel model)
        {
            Param.ModifyListAdd("Config", "boffset", model.IsDeviation.ToString());

            Param.deviation.IsPointCloud = model.IsPointCloud;

            Param.ModifyListAdd("Limit", "ShowImg", model.IsPointCloud.ToString());

            Param.DeviationCamID = model.DeviationCamID.ToString();

            Param.ModifyListAdd("Limit", "cameraID", Param.DeviationCamID);

            int deviationMode = model.DeviationMode; //使用字典绑定的源，不需要再做映射

            string deviationModeStr = Param.DeviationModeList[deviationMode].ToString();

            Param.ModifyListAdd("Limit", "Mode", deviationModeStr);

            Param.deviation.MinHeight = model.MinHeight;

            Param.ModifyListAdd("Limit", "Height_L", model.MinHeight.ToString());

            Param.deviation.MaxHeight = model.MaxHeight;

            Param.ModifyListAdd("Limit", "Height_H", model.MaxHeight.ToString());

            Param.deviation.ICPDistFirst = model.iCPDistFirst;
            Param.ModifyListAdd("Limit", "ICPDistFirst", model.iCPDistFirst.ToString());

            Param.deviation.ICPDistSecond = model.ICPDistSecond;
            Param.ModifyListAdd("Limit", "ICPDistSecond", model.ICPDistSecond.ToString());

            Param.deviation.ICPEstimation = model.ICPEstimation;

            string icpEstimationMethodStr = Param.EstimationMethodList[model.ICPEstimation].ToString();

            Param.EstimationMethod = icpEstimationMethodStr;

            Param.ModifyListAdd("Limit", "EstimationMethod", icpEstimationMethodStr);

            Param.deviation.ICPFitness = model.ICPFitness;
            Param.ModifyListAdd("Limit", "ICPFitness", model.ICPFitness.ToString());

            Param.deviation.ICPRmse = model.ICPRmse;
            Param.ModifyListAdd("Limit", "ICPRmse", model.ICPRmse.ToString());

            Param.deviation.ICPMaxIter = model.ICPMaxIter;
            Param.ModifyListAdd("Limit", "ICPMaxIter", model.ICPMaxIter.ToString());

            int icpNum = model.ICPNumber;
            string icpNumStr = icpNum.ToString();

            Param.deviation.ICPNumber = icpNum;

            Param.ModifyListAdd("Limit", "ICPnumber", icpNumStr);

            Param.deviation.RemoveNum = model.RemoveNum;
            Param.ModifyListAdd("Limit", "RemoveNum", model.RemoveNum.ToString());

            Param.deviation.FirstMethod = model.FirstMethod;

            string firstMethodStr = Param.FirstMethodList[model.FirstMethod].ToString(); //调用ParamLib库

            Param.FirstMethod = firstMethodStr;

            Param.ModifyListAdd("Limit", "FirstMethod", firstMethodStr);

            Param.deviation.DeviationSet = model.DeviationSet;

            Param.ModifyListAdd("Limit", "voxel_size", model.DeviationSet.ToString());

            Param.deviation.IsCluster = model.IsCluster;

            Param.ModifyListAdd("Limit", "IsCluster", model.IsCluster.ToString());

            Param.deviation.Epsilon = model.Epsilon;
            Param.ModifyListAdd("Limit", "Epsilon", model.Epsilon.ToString());

            Param.deviation.Minpts = model.Minpts;
            Param.ModifyListAdd("Limit", "Minpts", model.Minpts.ToString());


            Param.deviation.IsDownSampleShow = model.IsDownSampleShow;

            Param.ModifyListAdd("Limit", "IsDownSampleShow", model.IsDownSampleShow.ToString());
        }

        public TemplateDeviationViewModel()
        {
            Init();
        }

        public void Init()
        {
            OnOffDic = new Dictionary<int, string>()
            {
                { 1, "打开" },
                { 0, "关闭" }
            };

            CamNumDic = new Dictionary<int, int>();

            for (int j = 0; j < Param.CamNum; j++)
            {
                CamNumDic.Add(j, j);
            }

            DeviationModeList = new Dictionary<int, string>();

            foreach (var item in Enum.GetValues(typeof(DeviationMode)))
            {
                if (item.ObjToInt() != 1 && item.ObjToInt() != 2)
                {
                    DeviationModeList.Add(item.ObjToInt(), Enum.GetName(typeof(DeviationMode), item));
                }
            }

            EstimationMethodList = new Dictionary<int, string>();

            foreach (var item in Enum.GetValues(typeof(EstimationMethod)))
            {
                EstimationMethodList.Add(item.ObjToInt(), Enum.GetName(typeof(EstimationMethod), item));
            }

            IcpNumberDic = new Dictionary<int, int>()
            {
                { 1, 1 },
                { 2, 2 }
            };

            FirstMethodList = new Dictionary<int, string>();


            foreach (var item in Enum.GetValues(typeof(FirstMethod)))
            {
                FirstMethodList.Add(item.ObjToInt(), Enum.GetName(typeof(FirstMethod), item));
            }

            CkllpcParamList = new Dictionary<int, string>()
            {
                { 1, "处理后图" },
                { 0, "原始图" }
            };
        }

        private Dictionary<int, string> onOffDic;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, string> OnOffDic
        {
            get { return onOffDic; }
            set
            {
                onOffDic = value;
                OnPropertyChanged();
            }
        }

        private Dictionary<int, int> camNumDic;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, int> CamNumDic
        {
            get { return camNumDic; }
            set
            {
                camNumDic = value;
                OnPropertyChanged();
            }
        }

        private Dictionary<int, string> deviationModeList;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, string> DeviationModeList
        {
            get { return deviationModeList; }
            set
            {
                deviationModeList = value;
                OnPropertyChanged();
            }
        }

        private Dictionary<int, string> estimationMethodList;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, string> EstimationMethodList
        {
            get { return estimationMethodList; }
            set
            {
                estimationMethodList = value;
                OnPropertyChanged();
            }
        }

        private Dictionary<int, int> icpNumberDic;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, int> IcpNumberDic
        {
            get { return icpNumberDic; }
            set
            {
                icpNumberDic = value;
                OnPropertyChanged();
            }
        }

        private Dictionary<int, string> firstMethodList;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, string> FirstMethodList
        {
            get { return firstMethodList; }
            set
            {
                firstMethodList = value;
                OnPropertyChanged();
            }
        }

        private Dictionary<int, string> ckllpcParamList;
        [XmlIgnore]
        [JsonIgnore]
        public Dictionary<int, string> CkllpcParamList
        {
            get { return ckllpcParamList; }
            set
            {
                ckllpcParamList = value;
                OnPropertyChanged();
            }
        }

        private bool isDeviation = true;

        public bool IsDeviation
        {
            get { return isDeviation; }
            set
            {
                isDeviation = value;

                IsModeEnable = value;

                IsNormalEnable = value;

                if (value == false)
                {
                    IsMinptEnable = value;

                    IsEpsilonEnable = value;
                }
                else
                {
                    IsNormalEnable = DeviationMode == 0 ? true : false;

                    IsMinptEnable = IsCluster;

                    IsEpsilonEnable = IsCluster;
                }
                
                OnPropertyChanged();
            }
        }

        private int deviationSet;

        [Range(1, 100)]
        public int DeviationSet
        {
            get { return deviationSet; }
            set
            {
                deviationSet = value;
                OnPropertyChanged();
            }
        }

        private int removeNum;

        [Range(1, 1000000)]
        public int RemoveNum
        {
            get { return removeNum; }
            set
            {
                removeNum = value;
                OnPropertyChanged();
            }
        }

        private int firstMethod;
        public int FirstMethod
        {
            get { return firstMethod; }
            set
            {
                firstMethod = value;
                OnPropertyChanged();
            }
        }

        private int iCPDistFirst;

        [Range(1, 1000000)]
        public int ICPDistFirst
        {
            get { return iCPDistFirst; }
            set
            {
                iCPDistFirst = value;
                OnPropertyChanged();
            }
        }

        private int iCPDistSecond;

        [Range(1, 1000000)]
        public int ICPDistSecond
        {
            get { return iCPDistSecond; }
            set
            {
                iCPDistSecond = value;
                OnPropertyChanged();
            }
        }

        private int iCPEstimation;
        public int ICPEstimation
        {
            get { return iCPEstimation; }
            set
            {
                iCPEstimation = value;
                OnPropertyChanged();
            }
        }

        private double iCPFitness;

        [Range(0, 1)]
        public double ICPFitness
        {
            get { return iCPFitness; }
            set
            {
                iCPFitness = value;
                OnPropertyChanged();
            }
        }

        private double iCPRmse;

        [Range(0, 1)]
        public double ICPRmse
        {
            get { return iCPRmse; }
            set
            {
                iCPRmse = value;
                OnPropertyChanged();
            }
        }

        private int iCPMaxIter;

        [Range(1, 1000000)]
        public int ICPMaxIter
        {
            get { return iCPMaxIter; }
            set
            {
                iCPMaxIter = value;
                OnPropertyChanged();
            }
        }

        private int iCPNumber;
        public int ICPNumber
        {
            get { return iCPNumber; }
            set
            {
                iCPNumber = value;
                OnPropertyChanged();
            }
        }

        private bool isPointCloud;
        public bool IsPointCloud
        {
            get { return isPointCloud; }
            set
            {
                isPointCloud = value;
                OnPropertyChanged();
            }
        }

        private float maxHeight;

        [Range(1, 4)]
        public float MaxHeight
        {
            get { return maxHeight; }
            set
            {
                maxHeight = value;
                OnPropertyChanged();
            }
        }

        private float minHeight;

        [Range(0, 3)]
        public float MinHeight
        {
            get { return minHeight; }
            set
            {
                minHeight = value;
                OnPropertyChanged();
            }
        }

        private int deviationMode;
        public int DeviationMode
        {
            get { return deviationMode; }
            set
            {
                deviationMode = value;

                if(value != 0)
                {
                    IsNormalEnable = false;

                    IsEpsilonEnable = false;

                    IsMinptEnable = false;
                }
                else
                {
                    IsNormalEnable = true;

                    IsEpsilonEnable = IsCluster;

                    IsMinptEnable = IsCluster;
                }

                OnPropertyChanged();
            }
        }

        private int deviationCamID;
        public int DeviationCamID
        {
            get { return deviationCamID; }
            set
            {
                deviationCamID = value;
                OnPropertyChanged();
            }
        }

        private bool isDownSampleShow;
        public bool IsDownSampleShow
        {
            get { return isDownSampleShow; }
            set
            {
                isDownSampleShow = value;
                OnPropertyChanged();
            }
        }

        private bool isCluster;
        public bool IsCluster
        {
            get { return isCluster; }
            set
            {
                isCluster = value;

                IsMinptEnable = value;

                IsEpsilonEnable = value;

                OnPropertyChanged();
            }
        }

        private int epsilon;

        [Range(1, 1000000)]
        public int Epsilon
        {
            get { return epsilon; }
            set
            {
                epsilon = value;
                OnPropertyChanged();
            }
        }

        private int minpts;

        [Range(1, 1000000)]
        public int Minpts
        {
            get { return minpts; }
            set
            {
                minpts = value;
                OnPropertyChanged();
            }
        }

        private int depth_Exp;
        [XmlIgnore]
        [JsonIgnore]
        [Range(70, 1088)]
        public int Depth_Exp
        {
            get { return depth_Exp; }
            set
            {
                depth_Exp = value;
                OnPropertyChanged();
            }
        }

        private int depth_Gain;
        [XmlIgnore]
        [JsonIgnore]
        [Range(-1, 255)]
        public int Depth_Gain
        {
            get { return depth_Gain; }
            set
            {
                depth_Gain = value;
                OnPropertyChanged();
            }
        }

        private int depth_AlogGain;
        [XmlIgnore]
        [JsonIgnore]
        [Range(-1, 3)]
        public int Depth_AlogGain
        {
            get { return depth_AlogGain; }
            set
            {
                depth_AlogGain = value;
                OnPropertyChanged();
            }
        }

        private bool isEpsilonEnable;
        public bool IsEpsilonEnable
        {
            get { return isEpsilonEnable; }
            set
            {
                isEpsilonEnable = value;
                OnPropertyChanged();
            }
        }

        private bool isMinptEnable;
        public bool IsMinptEnable
        {
            get { return isMinptEnable; }
            set
            {
                isMinptEnable = value;
                OnPropertyChanged();
            }
        }

        private bool isModeEnable;
        public bool IsModeEnable
        {
            get { return isModeEnable; }
            set
            {
                isModeEnable = value;
                OnPropertyChanged();
            }
        }

        private bool isNormalEnable;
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

        private bool isOnlineEnable;
        [XmlIgnore]
        [JsonIgnore]
        public bool IsOnlineEnable
        {
            get { return isOnlineEnable; }
            set
            {
                isOnlineEnable = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsOnlineCalEnable));
            }
        }

        private bool isOfflineEnable;
        [XmlIgnore]
        [JsonIgnore]
        public bool IsOfflineEnable
        {
            get { return isOfflineEnable; }
            set
            {
                isOfflineEnable = value;
                OnPropertyChanged();
            }
        }

        [XmlIgnore]
        [JsonIgnore]
        public bool IsOnlineCalEnable
        {
            get { return isOnlineEnable && isNormalEnable; }
            set { }
        }
    }
}
