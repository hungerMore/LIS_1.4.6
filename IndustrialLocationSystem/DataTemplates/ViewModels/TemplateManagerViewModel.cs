using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Serialization;
using TsLib;
using TsLib.DataTemplates.ViewModels;

namespace IndustrialLocationSystem.DataTemplates.ViewModels
{
    public partial class TemplateManagerViewModel : ObservableObject
    {

        [ObservableProperty]
        private ObservableCollection<TemplateViewModel> templateList;

        public TabControl CalibParamTabControl { get; set; }

        [ObservableProperty]
        private int templateIndex;

        [ObservableProperty]
        private ObservableCollection<TemplateViewModel> deviationTemplateList;

        public TemplateViewModel setParamTemplateViewModel { get; set; }

        public TabControl DeviationParamTabControl { get; set; }

        [ObservableProperty]
        private int deviationTemplateIndex;

        public TemplateManagerViewModel()
        {
        }


        public static TemplateManagerViewModel GetCalibTemplateViewModel()
        {
            TemplateManagerViewModel viewModel = new TemplateManagerViewModel();

            viewModel.TemplateList = new ObservableCollection<TemplateViewModel>();

            //viewModel.TemplateIndex = int.Parse(App.Current.Configuration.GetSection("CalibParamIndex").Value);

            try
            {
                string DesPath = TemplateCalibPramViewModel.GetPath();

                if (Directory.Exists(DesPath))
                {
                    var files = Directory.GetFiles(DesPath);

                    foreach (var file in files)
                    {
                        using (var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            var serializers = new XmlSerializer(typeof(TemplateViewModel));
                            TemplateViewModel templateInfo = serializers.Deserialize(stream) as TemplateViewModel;

                            templateInfo.OperateType = typeof(TemplateCalibPramViewModel);

                            viewModel.TemplateList.Add(templateInfo);
                        }
                    }
                }


                //这里绑的选项卡默认最后一项添加功能
                viewModel.TemplateList.Add(new TemplateViewModel()
                { Name = "+", OperateType = typeof(TemplateCalibPramViewModel) });

                return viewModel;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                return null;
            }
        }

        public static TemplateManagerViewModel GetDevationTemplateViewModel()
        {
            TemplateManagerViewModel viewModel = new TemplateManagerViewModel();

            viewModel.DeviationTemplateList = new ObservableCollection<TemplateViewModel>();

            //viewModel.DeviationTemplateIndex = int.Parse(App.Current.Configuration.GetSection("DeviationParamIndex").Value);

            try
            {
                string DesPath = TemplateDeviationViewModel.GetPath();

                if (Directory.Exists(DesPath))
                {
                    var files = Directory.GetFiles(DesPath);

                    foreach (var file in files)
                    {
                        using (var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            var serializers = new XmlSerializer(typeof(TemplateViewModel));
                            TemplateViewModel templateInfo = serializers.Deserialize(stream) as TemplateViewModel;

                            templateInfo.OperateType = typeof(TemplateDeviationViewModel);
                            templateInfo.Deviation.Depth_Exp = Param.CamList[Convert.ToInt32(Param.deviation.DeviationCamID)].Depth_Exp;
                            templateInfo.Deviation.Depth_Gain = Param.CamList[Convert.ToInt32(Param.deviation.DeviationCamID)].Depth_Gain;
                            templateInfo.Deviation.Depth_AlogGain = Param.CamList[Convert.ToInt32(Param.deviation.DeviationCamID)].Depth_AlogGain;

                            viewModel.DeviationTemplateList.Add(templateInfo);
                        }
                    }
                }


                //这里绑的选项卡默认最后一项添加功能
                viewModel.DeviationTemplateList.Add(new TemplateViewModel()
                { Name = "+", OperateType = typeof(TemplateDeviationViewModel) });

                return viewModel;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                return null;
            }
        }

        [RelayCommand]
        private void Add(object arg)
        {
            if (arg is TemplateViewModel viewModel)
            {
                if (viewModel.OperateType == typeof(TemplateCalibPramViewModel))
                {
                    AddCalibParam(arg);
                }
                else if (viewModel.OperateType == typeof(TemplateDeviationViewModel))
                {
                    AddDevationParam(arg);
                }
            }
        }

        private void AddCalibParam(object arg)
        {
            if (TemplateList.Count > 6)
            {
                MessageBox.Show("已超出最大模板数");
                return;
            }

            try
            {
                var newTemplate = TemplateViewModel.GetNewTemplate();
                newTemplate.CanDelete = true;
                HashSet<string>? possibleNames = new HashSet<string>();
                for (int i = 3; i < 7; i++)
                {
                    possibleNames.Add($"自建模板-{i}");
                }
                var existingNames = new HashSet<string>(TemplateList
                    .Where(obj => obj.Name.Contains("自建模板"))
                    .Select(obj => obj.Name)
                    );

                var missingNames = possibleNames.Except(existingNames);
                newTemplate.Name = missingNames.OrderBy(str => str).FirstOrDefault();
                //newTemplate.Name = $"自建模板-{TemplateList.Count}";
                newTemplate.OperateType = typeof(TemplateCalibPramViewModel);

                var path = TemplateCalibPramViewModel.GetPath() + newTemplate.Name + ".xml";

                //TemplateViewModel.SaveTemplateXML(path, newTemplate);

                TemplateList.Insert(TemplateList.Count - 1, newTemplate);


                CalibParamTabControl.ItemsSource = null;

                CalibParamTabControl.ItemsSource = TemplateList;

                TemplateIndex = TemplateList.Count - 2;


            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void AddDevationParam(object arg)
        {
            if (DeviationTemplateList.Count > 6)
            {
                MessageBox.Show("已超出最大模板数");
                return;
            }

            try
            {
                var newTemplate = TemplateViewModel.GetNewTemplate();
                newTemplate.CanDelete = true;
                // 定义可能的 name 值的范围
                HashSet<string>? possibleNames = new HashSet<string>();
                for (int i = 3; i < 7; i++)
                {
                    possibleNames.Add($"自建模板-{i}");
                }
                var existingNames = new HashSet<string>(DeviationTemplateList
                    .Where(obj => obj.Name.Contains("自建模板"))
                    .Select(obj => obj.Name)
                    );

                var missingNames = possibleNames.Except(existingNames);
                newTemplate.Name = missingNames.OrderBy(str => str).FirstOrDefault();

                //newTemplate.Name = $"自建模板-{DeviationTemplateList.Count}";
                newTemplate.OperateType = typeof(TemplateDeviationViewModel);

                var path = TemplateDeviationViewModel.GetPath() + newTemplate.Name + ".xml";

                //TemplateViewModel.SaveTemplateXML(path, newTemplate);

                DeviationTemplateList.Insert(DeviationTemplateList.Count - 1, newTemplate);

                DeviationParamTabControl.ItemsSource = null;

                DeviationParamTabControl.ItemsSource = DeviationTemplateList;

                DeviationTemplateIndex = DeviationTemplateList.Count - 2;


            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        [RelayCommand]
        private void Delete(object arg)
        {
            if (arg is TemplateViewModel viewModel)
            {
                if (viewModel.OperateType == typeof(TemplateCalibPramViewModel))
                {
                    DeleteCalibTemplate(arg);
                }
                else if (viewModel.OperateType == typeof(TemplateDeviationViewModel))
                {
                    DeleteDeviationTemplate(arg);
                }
            }
        }

        private void DeleteCalibTemplate(object arg)
        {
            var item = arg as TemplateViewModel;

            if (MessageBox.Show($"确认要删除[{item.Name}]吗？", "删除", MessageBoxButton.YesNo) == System.Windows.MessageBoxResult.Yes)
            {
                try
                {
                    TemplateList.Remove(TemplateList.Where(obj => obj.Name == item.Name).FirstOrDefault());

                    var path = TemplateCalibPramViewModel.GetPath() + item.Name + ".xml";

                    //if (File.Exists(path))
                    //    File.Delete(path);
                    for (int i = 2; i < TemplateList.Count - 1; i++)
                    {
                        TemplateList[i].Name = $"自建模板-{i + 1}";
                    }

                    CalibParamTabControl.ItemsSource = null;

                    CalibParamTabControl.ItemsSource = TemplateList;

                    TemplateIndex = TemplateList.Count - 2;
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                }
            }
        }

        private void DeleteDeviationTemplate(object arg)
        {
            var item = arg as TemplateViewModel;

            if (MessageBox.Show($"确认要删除[{item.Name}]吗？", "删除", MessageBoxButton.YesNo) == System.Windows.MessageBoxResult.Yes)
            {
                try
                {

                    DeviationTemplateList.Remove(DeviationTemplateList.Where(obj => obj.Name == item.Name).FirstOrDefault());

                    var path = TemplateDeviationViewModel.GetPath() + item.Name + ".xml";

                    //if (File.Exists(path))
                    //    File.Delete(path);

                    for (int i = 2; i < DeviationTemplateList.Count - 1; i++)
                    {
                        DeviationTemplateList[i].Name = $"自建模板-{i + 1}";
                    }

                    DeviationParamTabControl.ItemsSource = null;

                    DeviationParamTabControl.ItemsSource = DeviationTemplateList;

                    DeviationTemplateIndex = DeviationTemplateList.Count - 2;
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                }
            }
        }


    }
}
