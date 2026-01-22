using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using ParamLib; //调用ParamLib库
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using TsLib; //调用TsLib库

namespace IndustrialLocationSystem
{
    public partial class TechParamsViewModel : TraceNullObservableObject
    {
        #region GunID

        public ObservableCollection<string>? GunIndexList { get; set; }

        private string? selectedGunIndex;
        public string? SelectedGunIndex
        {
            get => selectedGunIndex;
            set => SetPropertyIgnoreNull(ref selectedGunIndex, value);
        }

        private string? gunIdLabel;
        public string? GunIdLabel
        {
            get => gunIdLabel;
            set => SetPropertyIgnoreNull(ref gunIdLabel, value);
        }

        private bool? isGunIndexEnable;
        public bool? IsGunIndexEnable
        {
            get => isGunIndexEnable;
            set => SetPropertyIgnoreNull(ref isGunIndexEnable, value);
        }

        #endregion

        #region CamID
        public ObservableCollection<string>? CamIDList { get; set; }

        private string? selectedCamID;
        public string? SelectedCamID
        {
            get => selectedCamID;
            set => SetPropertyIgnoreNull(ref selectedCamID, value);
        }

        #endregion

        #region CurrentPost

        /// <summary>
        /// 起始位置
        /// </summary>
        private string? startPost;
        public string? StartPost
        {
            get => startPost;
            set => SetPropertyIgnoreNull(ref startPost, value);
        }

        /// <summary>
        /// 终止位置
        /// </summary>
        private string? endPost;
        public string? EndPost
        {
            get => endPost;
            set => SetPropertyIgnoreNull(ref endPost, value);
        }

        private string? curPost;
        public string? CurPost
        {
            get => curPost;
            set
            {
                if (SetPropertyIgnoreNull(ref curPost, value))
                {
                    Param.CurrentPost = value;
                    StartPost = value;
                }
            }
        }

        private string? startLabel;
        public string? StartLabel
        {
            get => startLabel;
            set => SetPropertyIgnoreNull(ref startLabel, value);
        }

        #endregion

        #region Model

        private ObservableCollection<string> modelList;
        public ObservableCollection<string> ModelList
        {
            get => modelList;
            set => SetPropertyIgnoreNull(ref modelList, value);
        }

        private string? selectedModel;
        public string? SelectedModel
        {
            get => selectedModel;
            set => SetPropertyIgnoreNull(ref selectedModel, value);
        }

        private string? modelLabel;
        public string? ModelLabel
        {
            get => modelLabel;
            set => SetPropertyIgnoreNull(ref modelLabel, value);
        }

        #endregion

        public ObservableCollection<string>? WorkList { get; set; }
        public ObservableCollection<Screw>? TypeList { get; set; }
        public ObservableCollection<string>? CalibIDList { get; set; }
        public ObservableCollection<string>? PoseIDList { get; set; }

        private string? workLabel;
        public string? WorkLabel
        {
            get => workLabel;
            set => SetPropertyIgnoreNull(ref workLabel, value);
        }

        private string? selectedWork;
        public string? SelectedWork
        {
            get => selectedWork;
            set => SetPropertyIgnoreNull(ref selectedWork, value);
        }

        private Screw? selectedType;
        public Screw? SelectedType
        {
            get => selectedType;
            set => SetPropertyIgnoreNull(ref selectedType, value);
        }

        private string? typeLabel;
        public string? TypeLabel
        {
            get => typeLabel;
            set => SetPropertyIgnoreNull(ref typeLabel, value);
        }

        private bool? isCalibIDEnable;
        public bool? IsCalibIDEnable
        {
            get => isCalibIDEnable;
            set => SetPropertyIgnoreNull(ref isCalibIDEnable, value);
        }

        private bool? isPoseIDEnable;
        public bool? IsPoseIDEnable
        {
            get => isPoseIDEnable;
            set => SetPropertyIgnoreNull(ref isPoseIDEnable, value);
        }

        private string? selectedCalibID;
        public string? SelectedCalibID
        {
            get => selectedCalibID;
            set => SetPropertyIgnoreNull(ref selectedCalibID, (value==""||value==null)?value:(Convert.ToInt32(value)+1).ToString());
        }

        private string? selectedPoseID;
        public string? SelectedPoseID
        {
            get => selectedPoseID;
            set => SetPropertyIgnoreNull(ref selectedPoseID, (value == "" || value == null) ? value : (Convert.ToInt32(value) + 1).ToString());
        }

        private string? calibIDLabel;
        public string? CalibIDLabel
        {
            get => calibIDLabel;
            set => SetPropertyIgnoreNull(ref calibIDLabel, value);
        }

        private string? poseIDLabel;
        public string? PoseIDLabel
        {
            get => poseIDLabel;
            set => SetPropertyIgnoreNull(ref poseIDLabel, value);
        }

        private string? sumLabel;
        public string? SumLabel
        {
            get => sumLabel;
            set => SetPropertyIgnoreNull(ref sumLabel, value);
        }

        private string? sum;
        public string? Sum
        {
            get => sum;
            set
            {
                if (SetPropertyIgnoreNull(ref sum, value))
                {
                    Param.TechSum = value;
                    EndPost = value;
                }
            }
        }

        private string? radius;
        public string? Radius
        {
            get => radius;
            set => SetPropertyIgnoreNull(ref radius, value);
        }

        private string? radiusLabel;
        public string? RadiusLabel
        {
            get => radiusLabel;
            set => SetPropertyIgnoreNull(ref radiusLabel, value);
        }

        private string? state;
        public string? State
        {
            get => state;
            set
            {
                StateBackground = value switch
                {
                    "OK" => new SolidColorBrush(Colors.Green),
                    "NG" => new SolidColorBrush(Colors.Red),
                    _ => new SolidColorBrush(Colors.Transparent)
                };
                SetPropertyIgnoreNull(ref state, value);
            }
        }

        private SolidColorBrush stateBackground;
        public SolidColorBrush StateBackground
        {
            get => stateBackground;
            set => SetPropertyIgnoreNull(ref stateBackground, value);
        }

        private string? stateLabel;
        public string? StateLabel
        {
            get => stateLabel;
            set => SetPropertyIgnoreNull(ref stateLabel, value);
        }

        private string? offset;
        public string? Offset
        {
            get => offset;
            set => SetPropertyIgnoreNull(ref offset, value);
        }

        private string? offsetLabel;
        public string? OffsetLabel
        {
            get => offsetLabel;
            set => SetPropertyIgnoreNull(ref offsetLabel, value);
        }

        private string? angel;
        public string? Angel
        {
            get => angel;
            set => SetPropertyIgnoreNull(ref angel, value);
        }

        private string? angelLabel;
        public string? AngelLabel
        {
            get => angelLabel;
            set => SetPropertyIgnoreNull(ref angelLabel, value);
        }

        private string? minToruqe;
        public string? MinToruqe
        {
            get => minToruqe;
            set => SetPropertyIgnoreNull(ref minToruqe, value);
        }

        private string? minToruqeLabel;
        public string? MinToruqeLabel
        {
            get => minToruqeLabel;
            set => SetPropertyIgnoreNull(ref minToruqeLabel, value);
        }

        private string? maxToruqe;
        public string? MaxToruqe
        {
            get => maxToruqe;
            set => SetPropertyIgnoreNull(ref maxToruqe, value);
        }

        private string? maxToruqeLabel;
        public string? MaxToruqeLabel
        {
            get => maxToruqeLabel;
            set => SetPropertyIgnoreNull(ref maxToruqeLabel, value);
        }

        private string? minAngle;
        public string? MinAngle
        {
            get => minAngle;
            set => SetPropertyIgnoreNull(ref minAngle, value);
        }

        private string? minAngleLabel;
        public string? MinAngleLabel
        {
            get => minAngleLabel;
            set => SetPropertyIgnoreNull(ref minAngleLabel, value);
        }

        private string? maxAngle;
        public string? MaxAngle
        {
            get => maxAngle;
            set => SetPropertyIgnoreNull(ref maxAngle, value);
        }

        private string? maxAngleLabel;
        public string? MaxAngleLabel
        {
            get => maxAngleLabel;
            set => SetPropertyIgnoreNull(ref maxAngleLabel, value);
        }

        private bool hasModifyBtnClick;
        public bool HasModifyBtnClick
        {
            get => hasModifyBtnClick;
            set => SetPropertyIgnoreNull(ref hasModifyBtnClick, value);
        }

        private string? modifyBtnText;
        public string? ModifyBtnText
        {
            get => modifyBtnText;
            set => SetPropertyIgnoreNull(ref modifyBtnText, value);
        }

        public MainControl? Control { get; set; } //调用TsLib库

        public TechParamsViewModel()
        {
            GunIdLabel = ILSTheme.GetString("label_gunId");
            StartLabel = ILSTheme.GetString("label_dqwz");
            SumLabel = ILSTheme.GetString("label_lszs");
            WorkLabel = ILSTheme.GetString("label_gzzt");
            ModelLabel = ILSTheme.GetString("label_model");
            StateLabel = ILSTheme.GetString("label_sjzt");
            TypeLabel = ILSTheme.GetString("label_lsgg");
            CalibIDLabel = ILSTheme.GetString("label_calibID");
            PoseIDLabel = ILSTheme.GetString("label_poseID");
            RadiusLabel = ILSTheme.GetString("label_hybj");
            OffsetLabel = ILSTheme.GetString("label_yxpc");
            AngelLabel = ILSTheme.GetString("label_jdpc");
            MinToruqeLabel = ILSTheme.GetString("label_zxnj");
            MaxToruqeLabel = ILSTheme.GetString("label_zdnj");
            MinAngleLabel = ILSTheme.GetString("label_zxjd");
            MaxAngleLabel = ILSTheme.GetString("label_zdjd");
            ModifyBtnText = ILSTheme.GetString("btn_modify");
            IsGunIndexEnable = true;
            IsCalibIDEnable = true;
            IsPoseIDEnable = true;

            GunIndexList = new();
            CamIDList = new();
            CalibIDList = new();
            PoseIDList = new();
            WorkList = new();
            ModelList = new();
            TypeList = new();

            foreach (var model in Param.WorkTypeList) //调用ParamLib库
            {
                WorkList.Add(model);
            }
            foreach (var model in Param.ScrewTypeList) //调用ParamLib库
            {
                TypeList.Add(model);
            }
        }

        public void InitCallback()
        {
            if (Control != null) //调用TsLib库
            {
                if (Control.OnCurrentPostTextChangedCallback == null) //调用TsLib库
                {
                    Control.OnCurrentPostTextChangedCallback = (
                        (
                            b_Create,
                            maxAngel,
                            minAngel,
                            minToruqe,
                            maxToruqe,
                            angel,
                            offset,
                            radius,
                            model,
                            type,
                            calibId,
                            poseId
                        ) =>
                        {
                            if (b_Create)
                            {
                                if (ModelList?.Count > 0)
                                {
                                    SelectedModel = ModelList?.FirstOrDefault();
                                }

                                if (WorkList?.Count > 0)
                                {
                                    SelectedWork = WorkList?.FirstOrDefault();
                                }

                                if (TypeList?.Count > 0)
                                {
                                    SelectedType = TypeList?.FirstOrDefault();
                                }

                                if (CalibIDList?.Count > 0)
                                {
                                    if (string.IsNullOrEmpty(SelectedCalibID))
                                    {
                                        //SelectedCalibID = CalibIDList?.FirstOrDefault();
                                        SelectedCalibID = "0";
                                    }
                                }
                                else
                                {
                                    LogHelper.Event_LogShow("注意：电枪未设置对应的标定板信息，请先进行设置后再操作");
                                }

                                if (PoseIDList?.Count > 0)
                                {
                                    if (string.IsNullOrEmpty(SelectedPoseID))
                                    {
                                        //SelectedPoseID = PoseIDList?.FirstOrDefault();
                                        SelectedPoseID = "0";
                                    }
                                }
                                else
                                {
                                    LogHelper.Event_LogShow("注意：电枪未设置对应的标定编号信息，请先进行设置后再操作");
                                }
                            }
                            else
                            {
                                if (!String.IsNullOrEmpty(model))
                                {
                                    var items = ModelList?.Where(x => String.Equals(x, model));
                                    if (items != null)
                                    {
                                        var item = items.FirstOrDefault();
                                        SelectedModel = item;
                                    }
                                }

                                if (!String.IsNullOrEmpty(type))
                                {
                                    var items = TypeList?.Where(x => String.Equals(x, type));
                                    if (items != null)
                                    {
                                        var item = items.FirstOrDefault();
                                        SelectedType = item;
                                    }
                                }

                                if (!String.IsNullOrEmpty(calibId))
                                {
                                    var items = CalibIDList?.Where(x => String.Equals(x, calibId));
                                    if (items != null)
                                    {
                                        var item = items.FirstOrDefault();
                                        SelectedCalibID = item;
                                    }
                                }

                                if (!String.IsNullOrEmpty(poseId))
                                {
                                    var items = PoseIDList?.Where(x => String.Equals(x, poseId));
                                    if (items != null)
                                    {
                                        //var item = items.FirstOrDefault();
                                        //SelectedPoseID = item;
                                        SelectedPoseID = "0";
                                    }
                                }

                                if (WorkList?.Count > 0)
                                {
                                    SelectedWork = WorkList?.FirstOrDefault();
                                }
                            }

                            MaxAngle = maxAngel;
                            MinAngle = minAngel;
                            MinToruqe = minToruqe;
                            MaxToruqe = maxToruqe;
                            Angel = angel;
                            Offset = offset;
                            Radius = radius;

                            if(calibId!=null)
                            SelectedCalibID = calibId;
                            if (poseId != null)
                                SelectedPoseID = poseId;
                        }
                    );
                }
            }
        }

        public void LoadParam(bool b_xml)
        {
            if (Control == null) //调用TsLib库
                return;

            State = String.Empty;
            if (Param.CamList.Count > 0) //调用ParamLib库
            {
                if (CamIDList == null)
                {
                    CamIDList = new();
                }
                else
                {
                    CamIDList?.Clear();
                }

                SelectedCamID = null;

                foreach (var item in Param.CamList) //调用ParamLib库
                {
                    CamIDList?.Add(item.CamSn.ToString());
                }

                SelectedCamID = CamIDList?.FirstOrDefault();
            }

            if (b_xml)
            {
                if (Param.GunList.Count > 0) //调用ParamLib库
                {
                    if (GunIndexList == null)
                    {
                        GunIndexList = new();
                    }
                    else
                    {
                        GunIndexList.Clear();
                        SelectedGunIndex = String.Empty;
                    }

                    foreach (var item in Param.GunList) //调用ParamLib库
                    {
                        GunIndexList.Add(item.GunID.ToString());
                    }
                }

                if (Control.List_TechXMLInfo.Count > 0) //调用TsLib库
                {
                    if (Control.List_TechXMLInfo[0].Info_Work.Count > 0 && GunIndexList != null)
                    {
                        for (int i = 0; i < GunIndexList.Count; i++)
                        {
                            if (
                                Control.List_TechXMLInfo[0].GunID.ToString()
                                == GunIndexList[i].ToString()
                            )
                            {
                                SelectedGunIndex = Control.List_TechXMLInfo[0].GunID.ToString(); //写的不对，这是之前示教的数据

                                SelectedCalibID = Control
                                    .List_TechXMLInfo[0]
                                    .Info_Work[0]
                                    .Calib_ID.ToString();
                            }
                        }
                    }
                    else
                    {
                        if (GunIndexList != null && GunIndexList.Count > 0)
                        {
                            SelectedGunIndex = GunIndexList.FirstOrDefault();
                        }
                        else
                        {
                            MessageBox.Show("没有设置任何电枪信息，请设置后再操作！！", "注意");
                        }
                    }
                }
                else
                {
                    if (GunIndexList != null && GunIndexList.Count > 0)
                    {
                        string index = GunIndexList.FirstOrDefault();
                        SelectedGunIndex = index;
                        SelectedCalibID = Param
                            .CalibList[Convert.ToInt32(index)]
                            .Calib_ID.ToString(); //调用ParamLib库
                    }
                    else
                    {
                        MessageBox.Show("没有设置任何电枪信息，请设置后再操作！！", "注意");
                    }
                }
            }
        }

        public void OnRelease()
        {
            if (Control != null) //调用TsLib库
                Control.OnCurrentPostTextChangedCallback = null;
            Control = null;
        }
    }
}
