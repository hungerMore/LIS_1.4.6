using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.DataTemplates.Attach.Validation;
using IndustrialLocationSystem.Theme;
using Newtonsoft.Json;
using ParamLib;
using SqlSugar;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Serialization;
using TsLib;
using TsLib.DataTemplates.Attach.Attributes;
using TsLib.DataTemplates.ViewModels;
using ComboBox = System.Windows.Controls.ComboBox;
using LogLevel = TsLib.LogLevel;
using MessageBox = System.Windows.Forms.MessageBox;
using TabControl = System.Windows.Controls.TabControl;
using TextBox = System.Windows.Controls.TextBox;

namespace IndustrialLocationSystem.DataTemplates.ViewModels
{
    // 这个类暂不继承工具包的 ObservableObject，因为 Xml 反序列化会失败
    [XmlRoot]
    public partial class TemplateViewModel : TsLib.Mvvm.ObservableObject
    {
        [XmlIgnore]
        [JsonIgnore]
        public ICommand? LostFocusCommand { get; set; }

        [XmlIgnore]
        [JsonIgnore]
        public ICommand? CameraIDChangedCommand { get; set; }

        [XmlIgnore]
        [JsonIgnore]
        public Type OperateType { get; set; }

        [XmlIgnore]
        [JsonIgnore]
        public static bool inSetParam { get; set; }


        public TemplateViewModel()
        {
            LostFocusCommand = new RelayCommand<object>(LostFocus);

            CameraIDChangedCommand = new RelayCommand<object>(SelectedCameraIDChanged);

            CalibParam = new TemplateCalibPramViewModel();

            Deviation = new TemplateDeviationViewModel();
        }

        private PropertyInfo GetPropertyInfo(object tag, out string title, out object source)
        {
            if (tag.ToString().IndexOf('.') != -1)
            {
                var arr = tag.ToString().Split('.');
                var className = arr[0];
                var propertyName = arr[1];
                title = ILSTheme.GetString(arr[2]).Replace(":", "");

                if (className == "CalibParam")
                {
                    Type type = typeof(TemplateCalibPramViewModel);

                    source = this.CalibParam;

                    return type.GetProperty(propertyName);
                }
                else if (className == "Deviation")
                {
                    Type type = typeof(TemplateDeviationViewModel);

                    source = this.Deviation;

                    return type.GetProperty(propertyName);
                }
            }

            title = string.Empty;

            source = null;

            return null;
        }

        private void LostFocus(object arg)
        {
            try
            {
                Grid setParamDevaGrid = null;
                TemplateManagerViewModel templateManager = null;
                TextBox textBox = arg as TextBox;
                if (textBox != null)
                {
                    if (!inSetParam)
                    {
                        // 找到父容器 TabControl
                        TabControl tabControl = FindControlFromChild<TabControl>(textBox);
                        if (tabControl != null)
                        {
                            templateManager = tabControl.DataContext as TemplateManagerViewModel;
                        }
                    }
                    else
                    {
                        setParamDevaGrid = FindControlFromChild<Grid>(textBox);
                        if (setParamDevaGrid != null)
                        {
                            templateManager = setParamDevaGrid.Tag as TemplateManagerViewModel;
                        }
                    }
                }
                if (templateManager == null)
                {
                    return;
                }

                string title = string.Empty;

                object source = null;

                PropertyInfo propertyInfo = GetPropertyInfo(textBox.Tag, out title, out source);

                (bool IsVaild, string Message) result = (true, string.Empty);

                object finalVal = null;

                if (propertyInfo != null)
                {
                    switch (propertyInfo.PropertyType.Name)
                    {
                        case "Int32":

                            var range = propertyInfo.GetCustomAttribute(typeof(RangeAttribute));

                            if (range != null)
                            {
                                var min = (range as RangeAttribute).Min;

                                var max = (range as RangeAttribute).Max;

                                result = IntegerValidation.Validate(textBox.Text, title, min, max);

                                if (result.IsVaild)
                                {
                                    finalVal = int.Parse(textBox.Text);
                                }
                            }

                            break;

                        case "Single":
                        case "Double":
                            range = propertyInfo.GetCustomAttribute(typeof(RangeAttribute));

                            if (range != null)
                            {
                                var min = (range as RangeAttribute).Min;

                                var max = (range as RangeAttribute).Max;

                                result = FloatValidation.Validate(textBox.Text, title, min, max);

                                if (result.IsVaild)
                                {
                                    if (propertyInfo.Name == "MinHeight")
                                    {
                                        var val = float.Parse(textBox.Text);

                                        if (val > Deviation.MaxHeight)
                                        {
                                            var msg = "最小值(" + val + ")大于或等于最大值(" + Deviation.MaxHeight + ")," + "请重新输入";

                                            result.IsVaild = false;

                                            result.Message = msg;
                                        }
                                    }
                                    if (propertyInfo.Name == "MaxHeight")
                                    {
                                        var val = float.Parse(textBox.Text);

                                        if (Deviation.MinHeight > val)
                                        {
                                            var msg = "最小值(" + Deviation.MinHeight + ")大于或等于最大值(" + val + ")," + "请重新输入";

                                            result.IsVaild = false;

                                            result.Message = msg;
                                        }
                                    }

                                    if (result.IsVaild)
                                    {
                                        if (propertyInfo.PropertyType.Name == "Single")
                                        {
                                            finalVal = Convert.ToSingle(textBox.Text);
                                        }
                                        else
                                        {
                                            finalVal = Convert.ToDouble(textBox.Text);
                                        }

                                    }
                                }
                            }

                            break;
                    }

                    if (!result.IsVaild)
                    {
                        if (!string.IsNullOrEmpty(result.Message))
                        {
                            MessageBox.Show(result.Message);
                        }

                        finalVal = propertyInfo.GetValue(source);
                        propertyInfo.SetValue(source, finalVal);
                        if (source is TemplateDeviationViewModel)
                        {
                            //int a=templateManager.DeviationTemplateIndex;
                            templateManager.DeviationTemplateIndex = templateManager.DeviationTemplateIndex + 1;
                            templateManager.DeviationTemplateIndex = templateManager.DeviationTemplateIndex - 1;
                            if (inSetParam && setParamDevaGrid != null)
                            {
                                setParamDevaGrid.DataContext = null;
                                setParamDevaGrid.DataContext = templateManager.setParamTemplateViewModel;
                            }
                        }
                        if (source is TemplateCalibPramViewModel)
                        {
                            //int a = templateManager.TemplateIndex;
                            templateManager.TemplateIndex = templateManager.TemplateIndex + 1;
                            templateManager.TemplateIndex = templateManager.TemplateIndex - 1;
                            if (inSetParam && setParamDevaGrid != null)
                            {
                                setParamDevaGrid.DataContext = null;
                                setParamDevaGrid.DataContext = templateManager.setParamTemplateViewModel;
                            }
                        }
                    }
                    else
                    {
                        propertyInfo.SetValue(source, finalVal);
                    }

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        private void SelectedCameraIDChanged(object arg)
        {
            try
            {
                ComboBox comboBox = arg as ComboBox;
                if (comboBox != null && comboBox.SelectedIndex! > -1)
                {
                    TemplateCalibPramViewModel.selectedCameraID = comboBox.SelectedIndex;
                    CalibParam.Exposure = Param.CamList[TemplateCalibPramViewModel.selectedCameraID].Exposure;

                    CalibParam.AlogGain = Param.CamList[TemplateCalibPramViewModel.selectedCameraID].AlogGain;

                    CalibParam.GainValue = Param.CamList[TemplateCalibPramViewModel.selectedCameraID].GainValue;

                    Grid setParamDevaGrid = FindControlFromChild<Grid>(comboBox);
                    if (setParamDevaGrid != null)
                    {
                        var templateManager = setParamDevaGrid.Tag as TemplateManagerViewModel;
                        setParamDevaGrid.DataContext = null;
                        setParamDevaGrid.DataContext = templateManager.setParamTemplateViewModel;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        public static T FindControlFromChild<T>(DependencyObject childControl) where T : DependencyObject
        {
            DependencyObject parent = VisualTreeHelper.GetParent(childControl);
            while (parent != null)
            {
                var tabControl = parent as T;
                if (tabControl != null)
                {
                    return tabControl;
                }
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        public static void CheckOrCreateParamTemplate()
        {
            try
            {
                string DesPath = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Templates";

                if (!Directory.Exists(DesPath))
                {
                    Directory.CreateDirectory(DesPath);
                    Directory.CreateDirectory(DesPath + "\\CalibParam\\");
                    Directory.CreateDirectory(DesPath + "\\DeviationParam\\");
                }

                var files = Directory.GetFiles(DesPath + "\\CalibParam\\");

                if (files.Length == 0)
                {
                    CreateCalibParamDefaultData();
                }

                files = Directory.GetFiles(DesPath + "\\DeviationParam\\");

                if (files.Length == 0)
                {
                    CreateDevationParamDefaultData();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        public static TemplateViewModel GetNewTemplate()
        {
            try
            {
                TemplateViewModel template = new TemplateViewModel()
                {
                    Name = "",
                    CanDelete = true,
                    CanEdit = true,
                    CalibParam = new TemplateCalibPramViewModel()
                    {
                        ThreshValue_H_MIN = Param.calib_Pram.ThreshValue_H_MIN,

                        ThreshValue_H = Param.calib_Pram.ThreshValue_H,

                        ThreshValue_L = Param.calib_Pram.ThreshValue_L,

                        Round = Param.calib_Pram.Round,

                        Area = Param.calib_Pram.Area,

                        Find = Param.calib_Pram.Find,

                        Radius = Param.calib_Pram.Radius,

                        Delta = Param.calib_Pram.Delta,

                        Value = Param.calib_Pram.Value,

                        CornerYDis = Param.calib_Pram.CornerYDis,

                        FilterFarthest3DPointDis = Param.calib_Pram.FilterFarthest3DPointDis,

                        FilterClosest3DPointDis = Param.calib_Pram.FilterClosest3DPointDis,

                        Cluster3DPointDis = Param.calib_Pram.Cluster3DPointDis,

                        ThetaMin = Param.calib_Pram.ThetaMin,

                        ThetaMax = Param.calib_Pram.ThetaMax,

                        Filter3DCulsterDis = Param.calib_Pram.Filter3DCulsterDis,

                        Exposure = Param.CamList[TemplateCalibPramViewModel.selectedCameraID].Exposure,

                        AlogGain = Param.CamList[TemplateCalibPramViewModel.selectedCameraID].AlogGain,

                        GainValue = Param.CamList[TemplateCalibPramViewModel.selectedCameraID].GainValue,

                        IsNormalEnable = true,

                    },
                    Deviation = new TemplateDeviationViewModel()
                    {
                        DeviationSet = Param.deviation.DeviationSet,

                        RemoveNum = Param.deviation.RemoveNum,

                        FirstMethod = Param.deviation.FirstMethod,

                        ICPDistFirst = Param.deviation.ICPDistFirst,

                        ICPDistSecond = Param.deviation.ICPDistSecond,

                        ICPEstimation = Param.deviation.ICPEstimation,

                        ICPFitness = Param.deviation.ICPFitness,

                        ICPRmse = Param.deviation.ICPRmse,

                        ICPMaxIter = Param.deviation.ICPMaxIter,

                        ICPNumber = Param.deviation.ICPNumber,

                        IsPointCloud = Param.deviation.IsPointCloud,

                        MaxHeight = Param.deviation.MaxHeight,

                        MinHeight = Param.deviation.MinHeight,

                        DeviationMode = Param.deviation.DeviationMode,

                        DeviationCamID = Param.deviation.DeviationCamID,

                        IsDownSampleShow = Param.deviation.IsDownSampleShow,

                        IsCluster = Param.deviation.IsCluster,

                        Epsilon = Param.deviation.Epsilon,

                        Minpts = Param.deviation.Minpts,

                        IsModeEnable = true,

                        IsDeviation = true,

                        Depth_Exp = Param.CamList[Param.deviation.DeviationCamID].Depth_Exp,

                        Depth_AlogGain = Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain,

                        Depth_Gain = Param.CamList[Param.deviation.DeviationCamID].Depth_Gain,
                    }
                };

                return template;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                return null;
            }
        }

        public static void SaveTemplateXML(string path, TemplateViewModel template)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                FileStream fileStream = File.OpenWrite(path);
                using (TextWriter write = new StreamWriter(fileStream))
                {
                    XmlSerializer serializers = new XmlSerializer(typeof(TemplateViewModel));
                    serializers.Serialize(write, template);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("启动异常：" + ex, LogLevel.Error); //调用TsLib库
            }
        }

        private static void CreateCalibParamDefaultData()
        {
            try
            {
                var config = App.Current.Configuration;

                var templates = config.GetSection("CalibParamTemplate").GetChildren().ToList();

                foreach (var t in templates)
                {
                    var path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Templates\\CalibParam\\" + t.GetSection("Name").Value + ".xml";

                    TemplateViewModel templateViewModel = new TemplateViewModel();
                    templateViewModel.Name = t.GetSection("Name").Value;
                    templateViewModel.CanDelete = false;
                    templateViewModel.CalibParam = new TemplateCalibPramViewModel()
                    {
                        ThreshValue_H_MIN = int.Parse(t.GetSection("CalibParam:ThreshValue_H_MIN").Value),
                        ThreshValue_H = float.Parse(t.GetSection("CalibParam:ThreshValue_H").Value),
                        ThreshValue_L = int.Parse(t.GetSection("CalibParam:ThreshValue_L").Value),
                        Round = float.Parse(t.GetSection("CalibParam:Round").Value),
                        Area = int.Parse(t.GetSection("CalibParam:Area").Value),
                        Radius = float.Parse(t.GetSection("CalibParam:Radius").Value),
                        Delta = int.Parse(t.GetSection("CalibParam:Delta").Value),
                        Value = int.Parse(t.GetSection("CalibParam:Value").Value),
                        Find = int.Parse(t.GetSection("CalibParam:Find").Value),
                        CornerYDis = float.Parse(t.GetSection("CalibParam:CornerYDis").Value),
                        FilterFarthest3DPointDis = int.Parse(t.GetSection("CalibParam:FilterFarthest3DPointDis").Value),
                        FilterClosest3DPointDis = int.Parse(t.GetSection("CalibParam:FilterClosest3DPointDis").Value),
                        Cluster3DPointDis = int.Parse(t.GetSection("CalibParam:Cluster3DPointDis").Value),
                        ThetaMin = int.Parse(t.GetSection("CalibParam:ThetaMin").Value),
                        ThetaMax = int.Parse(t.GetSection("CalibParam:ThetaMax").Value),
                        Filter3DCulsterDis = float.Parse(t.GetSection("CalibParam:Filter3DCulsterDis").Value)
                    };

                    FileStream fileStream = File.OpenWrite(path);
                    using (TextWriter write = new StreamWriter(fileStream))
                    {
                        XmlSerializer serializers = new XmlSerializer(typeof(TemplateViewModel));
                        serializers.Serialize(write, templateViewModel);
                    }
                }


            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("启动异常：" + ex, LogLevel.Error); //调用TsLib库
            }
        }

        private static void CreateDevationParamDefaultData()
        {
            try
            {
                var config = App.Current.Configuration;

                var templates = config.GetSection("DeviationParamTemplate").GetChildren().ToList();

                foreach (var t in templates)
                {
                    var path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Templates\\DeviationParam\\" + t.GetSection("Name").Value + ".xml";

                    TemplateViewModel templateViewModel = new TemplateViewModel();
                    templateViewModel.Name = t.GetSection("Name").Value;
                    templateViewModel.CanDelete = false;
                    templateViewModel.Deviation = new TemplateDeviationViewModel()
                    {
                        IsDeviation = bool.Parse(t.GetSection("Deviation:IsDeviation").Value),
                        DeviationSet = int.Parse(t.GetSection("Deviation:DeviationSet").Value),
                        RemoveNum = int.Parse(t.GetSection("Deviation:RemoveNum").Value),
                        FirstMethod = int.Parse(t.GetSection("Deviation:FirstMethod").Value),
                        ICPDistFirst = int.Parse(t.GetSection("Deviation:ICPDistFirst").Value),
                        ICPDistSecond = int.Parse(t.GetSection("Deviation:ICPDistSecond").Value),
                        ICPEstimation = int.Parse(t.GetSection("Deviation:ICPEstimation").Value),
                        ICPFitness = double.Parse(t.GetSection("Deviation:ICPFitness").Value),
                        ICPRmse = double.Parse(t.GetSection("Deviation:ICPRmse").Value),
                        ICPMaxIter = int.Parse(t.GetSection("Deviation:ICPMaxIter").Value),
                        ICPNumber = int.Parse(t.GetSection("Deviation:ICPNumber").Value),
                        IsPointCloud = bool.Parse(t.GetSection("Deviation:IsPointCloud").Value),
                        MaxHeight = float.Parse(t.GetSection("Deviation:MaxHeight").Value),
                        MinHeight = float.Parse(t.GetSection("Deviation:MinHeight").Value),
                        DeviationMode = int.Parse(t.GetSection("Deviation:DeviationMode").Value),
                        DeviationCamID = int.Parse(t.GetSection("Deviation:DeviationCamID").Value),
                        IsDownSampleShow = bool.Parse(t.GetSection("Deviation:IsDownSampleShow").Value),
                        IsCluster = bool.Parse(t.GetSection("Deviation:IsCluster").Value),
                        Epsilon = int.Parse(t.GetSection("Deviation:Epsilon").Value),
                        Minpts = int.Parse(t.GetSection("Deviation:Minpts").Value),
                        IsEpsilonEnable = bool.Parse(t.GetSection("Deviation:IsEpsilonEnable").Value),
                        IsMinptEnable = bool.Parse(t.GetSection("Deviation:IsMinptEnable").Value),
                        IsModeEnable = bool.Parse(t.GetSection("Deviation:IsModeEnable").Value),
                        IsNormalEnable = bool.Parse(t.GetSection("Deviation:IsNormalEnable").Value),
                    };

                    FileStream fileStream = File.OpenWrite(path);
                    using (TextWriter write = new StreamWriter(fileStream))
                    {
                        XmlSerializer serializers = new XmlSerializer(typeof(TemplateViewModel));
                        serializers.Serialize(write, templateViewModel);
                    }
                }


            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("启动异常：" + ex, LogLevel.Error); //调用TsLib库
            }
        }

        public void Save()
        {
            var path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Templates\\" + Name + ".xml";

            if (File.Exists(path))
            {
                FileStream fileStream = File.OpenWrite(path);
                using (TextWriter write = new StreamWriter(fileStream))
                {
                    XmlSerializer serializers = new XmlSerializer(typeof(TemplateViewModel));
                    serializers.Serialize(write, this);
                }
            }
        }

        private string name;

        [XmlElement]
        public string Name
        {
            get => name;
            set
            {
                // 这里不使用 SetProperty 是因为打开设置界面时，因为字段值没有发生变化，所以 SetProperty 不会触发 OnPropertyChanged
                // 导致设置界面上的 TabItem 标题无法正确显示
                name = value;
                OnPropertyChanged();
            }
        }

        [XmlElement]
        [JsonIgnore]
        public bool CanDelete { get; set; }

        [XmlElement]
        [JsonIgnore]
        public bool CanEdit { get; set; }

        [XmlElement]
        [JsonIgnore]
        public bool IsDefault => !CanDelete;

        [XmlElement]
        public TemplateCalibPramViewModel CalibParam { get; set; }

        [XmlElement]
        public TemplateDeviationViewModel Deviation { get; set; }
    }
}
