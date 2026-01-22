using Microsoft.Extensions.Configuration;
using System.Linq.Expressions;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using TsLib;

namespace ParamLib
{
    public static partial class Param
    {
        //切换工程
        public static bool IsNeedReConnectCamera = false;
        public static bool IsChangeProject = false;
        public static List<CamInfo> OldCamList = new(); //切换工程时比较相机
        public static event Action ChangeCameraAction;
        public static event Action ChangeCameraParamAction;
        public static event Action UpdateTopMenuAction;
        public static event Action UpdateIModeAction;
        public static Action<int>? OnCamNumChanged;

        public static event Action UpdateGunInfo;

        public static IConfigurationRoot Configuration;
        //ini配置文件初始化
        //public static StaSysTool ini = new StaSysTool(System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + "\\TightSystem" + "\\Setup.ini");
        public static IniSysToolWrapper ini;

        public static string configPath = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + "\\TightSystem";
        public static string projectConfigPath = configPath + "\\Vision_Configs";

        public static string scriptPath = configPath + "\\CustomProcess";

        public static string iniFileSrc = System.Environment.CurrentDirectory + "\\Setup.ini";
        public static string scriptFileSrc = System.Environment.CurrentDirectory + "\\CustomProcessScript.cs";

        public static string iniFile = configPath + "\\Setup.ini";
        public static string iniFileBackup = configPath + "\\Setup_Backup.ini";
        public static string scriptFile = scriptPath + "\\CustomProcessScript.cs";

        public static string logPath = "" + "D:\\Log_File";
        public static string LicenseFileName = "license";
        public static string LicenseFilePath = configPath + "\\" + LicenseFileName;
        public const string ThisProduct = "ILS";

        //数据库连接串
        public static string connString = "server=.;database=Test;uid=sa;pwd=tyzw081;connect timeout=5";

        public static string Str_Path;
        public static List<Gun_Info> GunList = new();//电枪列表
        public static List<GunInstance> GunCommList = new List<GunInstance>();
        public static List<CamInfo> CamList = new();//相机列表
        public static int CamID;//相机ID
        public static List<Calib_Info> CalibList = new();//标记板列表
        public static BarcodeGunCommuMethod barcodeGunCommuMethod = new BarcodeGunCommuMethod();
        public static GunSerial gunSerial = new();//扫码枪串口
        public static Deviation deviation = new();    //来料偏差
        public static ServiceParam serviceParam = new();//服务器参数
        public static Calib_Pram calib_Pram = new();//定位识别参数
        public static int markBoardHeight;  //3x4标记板定位识别参数
        public static int markBoardDepthField;  //3x4标记板定位识别参数
        public static int gunStateListFontSize;//电枪状态列表字体
        public static string gunStateColor;//电枪状态颜色
        public static bool IsFreeLayout;//是否自由布局

        public static bool IsDeviation;//来料偏差
        public static string DeviationMode; //来料偏差模式
        public static string FirstMethod; //点云第一次匹配方式
        public static string EstimationMethod; //点云匹配评估方式
        public static string DeviationCamID;//计算来料偏差所用的CamID

        public static bool IsSaveLog;         //是否保存日志
        public static string LogLevel;        //日志等级
        public static string LockMode;        //锁枪模式
        public static int LockModeThreshold;  //锁枪模式2 距离阈值
        public static bool TiltDetect;        // 歪斜检测
        public static int TiltThreshold;      // 歪斜角度阈值
        public static bool IsProjector;       //是否投影仪
        public static string triggerMode;     //触发模式
        public static string boardType;       //标记板类型
        public static string csvPath = "D:\\csvPath";
        public static bool CsvSave;
        public static bool interruptContinue = true; //异常退出后，是否重启中断的流程
        public static string deviationCompleted = "1"; //接续模式记录
        public static bool mainContinue = false;   //其他模式任意跳转时控制不使用主程序的接续//暂时没使用
        public static int[] preNum = new int[4]; //四把枪的位置记录，用于主程序接续时的跳转
        public static int i_Mode;
        //public static bool b_sever;
        public static bool IsBarcodeGun;//是否打开扫码枪
        public static bool bSQL;

        public static bool IsFloodlight;//是否开启泛光
        public static int fps;//开启泛光的相机运行模式的帧率
        public static int durationtime;//泛光点亮的持续时间

        public static int GunNum;//电枪总数
        private static int camNum;
        /// <summary>
        /// 相机数量
        /// </summary>
        public static int CamNum
        {
            get => camNum;
            set
            {
                if (camNum != value)
                {
                    camNum = value;
                    OnCamNumChanged?.Invoke(camNum);
                }
            }
        }
        public static int CalibNum;//标记版数量
        public static string Station;//站点名称

        public static int calibType;    //标定类型
        public static int calibBoardType;    //标定板的类型
        public static int headType;
        public static List<float[]> headData;

        public static bool locationMedianFilter = false;

        public static string project; //工程名称 对应一种工件
        //private static string logname;

        public static long LogMaxSize;
        public static float rectifyCoef;

        public static bool teachEdit;

        public static int markBoardType;

        public static int imageType;
        public static bool OutPostionSelectInfo;
        public static bool CheckNextOffsetValueIsZero;
        public static bool NeedDisable;

        public static int GunOKStateHoldTime;
        public static int GunNGStateHoldTime;

        public static bool ProcessSwitch = false; //自定义流程界面开关
        public static bool CommTemplateSwitch = false;
        public static bool ScriptInputSwitch = false;
        public static event Action ChangeAdvanceMode;
        public static event Action<string> GlobalParamChanged;
        public static bool ShowNGList;

        public static int MainPageColorAngle;

        public static bool UseLocateParamTemplate;
        public static bool UseDeviationParamTemplate;
        public static int CalibParamIndex;
        public static int DeviationParamIndex;

        public static bool ShowMinimizeBtn;
        public static bool isOnPositonGradient;

        public static bool IsDisorderMode; //无序模式
        public static bool IsMultiGunLockMode; //多枪互锁模式
        public static bool IsPreWorkModeActive; //预拧模式是否开启
        public static bool IsDeviationDebugActive; // 来料偏差调试功能是否开启

        public static bool IsGunDoOffset;

        public static bool IsSaveTighteningImage;
        public static SaveTighteningImage SaveTighteningImage = new();

        public static bool IsImagePositionBox;

        public static bool IsShowCameraStatus;

        public static bool BoolTime;
        public static int IntTime;

        #region for_tech
        public static bool TechDoubleCheck;
        #endregion for_tech

        #region for_debug
        public static bool NoGunMode;
        public static bool SaveImageInCalib;
        public static bool DebugItem;
        public static bool NoControlGun;
        public static bool OutputGunLog;
        public static bool AutoTeachMode = true;
        public static bool AutoSaveMark;
        public static bool OutputGunControlLog;
        #endregion

        #region
        public static bool advancedConfig = false;
        #endregion

        public static string Project
        {
            get { return project; }
            set
            {
                project = value;
                ini.IniWriteValue("Config", "project", value);
            }
        }

        public static string ProjectXmlFilePath => Path.Combine(Str_Path, Project + ".xml");

        public static string productID;//产品ID 对应一个工件
        public static PublicData publicData = GlobalData.publicData;

        public static bool b_Write = false;//可写状态
        public static bool b_Erase = false;//可删除状态

        public static List<ModifyInfo> ModifyList = new();//修改列表
        public static List<ModifyInfo> GlobalVariableModifyList = new();//全局变量修改列表 to json
        public static string? CurrentPost;
        public static string? TechSum;
        public static string? UserName;//当前操作员
        public static string? UserRole;//当前操作员权限

        public static bool b_savemsg = true;
        public static List<MenuInfo> MainPageMenuList = new();
        public static List<GunStateShow> GunStateShowList = new();
        public static int GunStateShowNum;

        public static string IniMinVersion = "1.3.11";
        public static string IniVersion = "1.3.22";
        public static string Version = "1.4.6";

        #region Callback
        public static Action<string>? OnShowMessageBoxCallBack { get; set; }
        #endregion

        static Param()
        {
            InitIni();
            Param.Configuration = SettingsWriter.GetConfiguration();

            Log.Log.SetLogLevel("Fatal");
            ini ??= new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TightSystem", "Setup.ini"));

            b_Write = true;
            b_Erase = true;
        }

        public static bool CheckSameSN()
        {
            for (int i = 0; i < Param.CamList.Count; i++)
                for (int j = 0; j < Param.CamList.Count; j++)
                {
                    if ((i != j) && (Param.CamList[i].CamSn == Param.CamList[j].CamSn))
                    {
                        //ret = "相机[" + i.ToString() + "]与相机[" + j.ToString() + "]的SN相同，请重新配置！";
                        return false;
                    }
                }

            return true;
        }

        public static void ResetCalib()
        {
            clearCalibInfo();
            if (Param.CalibList.Count > 0)
            {
                for (int i = 0; i < Param.CalibList.Count; i++)
                {
                    double[] CalibData = new double[8 + Param.CalibList[i].led.List_Space.Count + (Param.CalibList[i].poseInfo.poseNum - 1) * 3 + 1];
                    CalibData[0] = Param.CalibList[i].Calib_ID;
                    CalibData[1] = Param.CalibList[i].GunID;
                    CalibData[2] = (int)Param.CalibList[i].color;
                    CalibData[3] = (int)Param.CalibList[i].limit;

                    CalibData[4] = Param.CalibList[i].poseInfo.poseNum;
                    for (int n = 0; n < Param.CalibList[i].poseInfo.poseNum; n++)
                    {
                        CalibData[4 + n * 3 + 1] = Param.CalibList[i].poseInfo.poseDatas[n].x;
                        CalibData[4 + n * 3 + 2] = Param.CalibList[i].poseInfo.poseDatas[n].y;
                        CalibData[4 + n * 3 + 3] = Param.CalibList[i].poseInfo.poseDatas[n].z;
                    }

                    int ledInfoOffset = 4 + Param.CalibList[i].poseInfo.poseNum * 3 + 1;
                    CalibData[ledInfoOffset] = Param.CalibList[i].led.LedNum;

                    for (int n = 0; n < Param.CalibList[i].led.List_Space.Count; n++)
                    {
                        CalibData[ledInfoOffset + 1 + n] = Param.CalibList[i].led.List_Space[n];
                    }

                    initCalibInfo(CalibData, CalibData.Length);
                }
            }
        }

        private static void ResetGunControlFlag()
        {
            for (int i = 0; i < Param.GunList.Count; i++)
            {
                Param.GunCommList[i].SetControlFlag(!Param.NoControlGun);
            }
        }

        private static void ResetBoardType()
        {
            IsFloodlight = boardType.Equals(Param.BoardTypeList[1].ToString()) ? true : false;
            setFloodlightFlag(Param.IsFloodlight);
            setFloodlightCoef(Param.fps, Param.durationtime);
        }

        private static void ResetPoseCoef()
        {
            setPosePlaneCoef(Param.calib_Pram.ThreshValue_H_MIN, Param.calib_Pram.ThreshValue_H, Param.calib_Pram.ThreshValue_L, Param.calib_Pram.Round, Param.calib_Pram.Area, Param.calib_Pram.Radius, Param.calib_Pram.Find, Param.calib_Pram.Delta, Param.calib_Pram.Value);

            setLocationCoef(Param.markBoardHeight);

            setDepthField(Param.markBoardDepthField);

            setLocationMedianFilter(Param.locationMedianFilter);
        }

        private static void ReSetPosePlaneCoefAdvanced()
        {
            setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis,
              Param.calib_Pram.FilterClosest3DPointDis, Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin,
              Param.calib_Pram.ThetaMax, Param.calib_Pram.Filter3DCulsterDis);
        }

        private static void ResetMarkBoardType()
        {
            setMarkBoardType(Param.markBoardType);
        }

        public static bool ReNew()
        {
            ModifyList.Clear();
            GlobalVariableModifyList.Clear();
            var res = Readini();

            //scriptPath = projectConfigPath + "\\" + project + "\\CustomProcess";
            scriptFile = scriptPath + "\\CustomProcessScript.cs";

            return res;
        }

        public static void ReLoadGunList(int GunNum)
        {
            try
            {
                GunList.Clear();
                //加载电枪列表
                for (int m = 0; m < GunNum; m++)
                {
                    Gun_Info GunTemp = new Gun_Info();
                    string param = "Gun" + m.ToString();
                    GunTemp.GunID = m;
                    GunTemp.Type = ini.IniReadValue(param, "Gun");
                    GunTemp.P_Set = Convert.ToInt32(ini.IniReadValue(param, "P_Set "));
                    GunTemp.Mode = ini.IniReadValue(param, "Mode");
                    GunTemp.Str_Com = ini.IniReadValue(param, "Com");
                    GunTemp.Str_Baud = ini.IniReadValue(param, "Baud");
                    if (GunTemp.Mode == "Net-LAN")
                    {
                        GunTemp.b_Com = false;
                    }
                    else if (GunTemp.Mode == "Com-IO")
                    {
                        GunTemp.b_Com = true;
                    }
                    GunTemp.Str_IP = ini.IniReadValue(param, "IP");
                    GunTemp.Port = Convert.ToInt32(ini.IniReadValue(param, "Port"));
                    GunTemp.Color_box = ini.IniReadValue(param, "GunColorbox");
                    GunList.Add(GunTemp);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        private static void LoadMainPageMenu()
        {
            try
            {
                MainPageMenuList?.Clear();

                MainPageMenuList ??= new();
                MainPageMenuList.Add(new MenuInfo { Key = "menu_llpc", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu0ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_t_zhi", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu1ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_gbdwms", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu2ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_tgdqd", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu3ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_server_status", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu4ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_ckllpcjg", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu5ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_cxllpc", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu6ShowFlag")) });
                MainPageMenuList.Add(new MenuInfo { Key = "menu_qhgc", isChecked = Convert.ToBoolean(ini.IniReadValue("MainPageMenu", "menu7ShowFlag")) });
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        private static void LoadGunStateShow()
        {
            GunStateShowList.Clear();

            GunStateShowNum = Convert.ToInt32(ini.IniReadValue("Config", "GunStateShowNum"));

            for (int i = 0; i < 4; i++)
            {
                string state = ini.IniReadValue($"GunStateShow", $"state{i}");
                bool isChecked = Convert.ToBoolean(ini.IniReadValue($"GunStateShow", $"state{i}ShowFlag"));
                if (GunStateShowList == null)
                    GunStateShowList = new();
                GunStateShowList.Add(new GunStateShow() { Key = state, isChecked = isChecked });
            }

        }
        public static void LoadContinueParam()
        {
            interruptContinue = Convert.ToBoolean(ini.IniReadValue("continue", "interruptContinue"));
            deviationCompleted = ini.IniReadValue("continue", "deviationCompleted");
            mainContinue = Convert.ToBoolean(ini.IniReadValue("continue", "mainContinue"));
            preNum[0] = Convert.ToInt32(ini.IniReadValue("continue", "preNum1"));
            preNum[1] = Convert.ToInt32(ini.IniReadValue("continue", "preNum2"));
            preNum[2] = Convert.ToInt32(ini.IniReadValue("continue", "preNum3"));
            preNum[3] = Convert.ToInt32(ini.IniReadValue("continue", "preNum4"));
            csvPath = ini.IniReadValue("continue", "csvPath");
            CsvSave = Convert.ToBoolean(ini.IniReadValue("continue", "CsvSave"));
        }

        private static void InitIni()
        {
            try
            {
                if (!Directory.Exists(configPath))
                {
                    Directory.CreateDirectory(configPath);
                }

                if (!File.Exists(iniFileSrc))
                {
                    string exFile = logPath + "\\exLog.txt";
                    DateTime dt = DateTime.Now;

                    StreamWriter sw = File.CreateText(exFile);

                    sw.WriteLine("[" + dt.ToLocalTime().ToString() + "] " + iniFileSrc + " 不存在!");
                    sw.Close();
                }

                if (!File.Exists(iniFile))
                {
                    File.Copy(iniFileSrc, iniFile);
                    File.Copy(iniFileSrc, iniFileBackup);
                }

                ini ??= new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TightSystem", "Setup.ini"));

                project = ini.IniReadValue("Config", "project");//工程名称
                Str_Path = configPath + "\\Vision_Configs\\" + project + "\\";
                if (!Directory.Exists(Str_Path))
                {
                    Directory.CreateDirectory(Str_Path);
                }

                string tagetPath = Str_Path + "Setup.ini";
                if (!File.Exists(tagetPath))
                {
                    File.Copy(iniFileSrc, tagetPath);
                }

                //scriptPath = projectConfigPath + "\\" + project + "\\CustomProcess";
                if (!Directory.Exists(scriptPath))
                {
                    Directory.CreateDirectory(scriptPath);
                }
                scriptFile = scriptPath + "\\CustomProcessScript.cs";
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }
        private static bool Readini()
        {
            try
            {
                InitIni();

                rectifyCoef = -1;
                string rectifyCoef_str = ini.IniReadValue("Config", "RectifyCoef");
                if (rectifyCoef_str != string.Empty)
                {
                    rectifyCoef = Convert.ToSingle(rectifyCoef_str);
                    if (rectifyCoef < 0 && rectifyCoef > 1)
                    {
                        rectifyCoef = -1;
                    }
                }

                BoolTime = bool.Parse(ini.IniReadValue("Config", "boolTime"));//时间跳转启停
                IntTime = int.Parse(ini.IniReadValue("Config", "intTime"));//时间跳转启停
                CamID = 0;//初始化相机ID
                GunNum = Convert.ToInt32(ini.IniReadValue("Config", "GunNum"));//电枪数量
                CamNum = Convert.ToInt32(ini.IniReadValue("Config", "CamNum"));//相机数量 
                CalibNum = Convert.ToInt32(ini.IniReadValue("Config", "CalibNum"));//标记版数量

                Station = ini.IniReadValue("Config", "station");//站点名称
                IsSaveLog = Convert.ToBoolean(ini.IniReadValue("Config", "bSaveMsg"));//是否保存日志

                IsDeviation = Convert.ToBoolean(ini.IniReadValue("Config", "boffset"));//是否来料偏差
                LogLevel = ini.IniReadValue("Config", "LogLevel");//日志等级
                SetLogLevel(LogLevel);//设置日志等级
                LockMode = ini.IniReadValue("Config", "LockMode");//锁枪模式
                LogMaxSize = 10737418240; //10G

                IsProjector = Convert.ToBoolean(ini.IniReadValue("Config", "hasProjector"));//是否投影仪
                //triggerMode = ini.IniReadValue("Config", "bMode");//触发模式
                var jsonParams = Configuration.GetSection("Param").GetChildren().ToList();
                triggerMode = jsonParams.Where(x => x.Path == "Param:Mode").FirstOrDefault().Value.ToString();
                i_Mode = (int)Enum.Parse(typeof(TriggerMode), triggerMode);

                isOnPositonGradient = Convert.ToBoolean(ini.IniReadValue("Config", "bOnPositonGradient"));
                //b_sever = i_Mode <= 1 ? true : false;

                boardType = ini.IniReadValue("Config", "boardType");                                   //标记板类型，根据发光原理
                markBoardType = Convert.ToInt32(ini.IniReadValue("Config", "markBoardType"));         //标记板类型，根据标记点位置

                //泛光参数
                IsFloodlight = Convert.ToBoolean(ini.IniReadValue("Floodlight", "bFloodlight"));
                fps = Convert.ToInt32(ini.IniReadValue("Floodlight", "fps"));
                durationtime = Convert.ToInt32(ini.IniReadValue("Floodlight", "durationtime"));

                IsFloodlight = boardType.Equals(Param.BoardTypeList[1].ToString()) ? true : false;
                IsBarcodeGun = Convert.ToBoolean(ini.IniReadValue("Config", "bComm"));//串口号

                DebugItem = Convert.ToBoolean(ini.IniReadValue("Config", "bDebug"));
                NoControlGun = Convert.ToBoolean(ini.IniReadValue("Config", "bNoControlGun"));
                OutputGunLog = Convert.ToBoolean(ini.IniReadValue("Config", "bOutputGunLog"));
                TechDoubleCheck = Convert.ToBoolean(ini.IniReadValue("Config", "bTechDoubleCheck"));
                AutoTeachMode = Convert.ToBoolean(ini.IniReadValue("Config", "bAutoTeach"));
                AutoSaveMark = Convert.ToBoolean(ini.IniReadValue("Config", "bAutoSaveMark"));
                OutputGunControlLog = Convert.ToBoolean(ini.IniReadValue("Config", "bOutputGunControlLog"));

                LockModeThreshold = Convert.ToInt32(ini.IniReadValue("Config", "LockModeThresh"));
                TiltDetect = Convert.ToBoolean(ini.IniReadValue("Config", "TiltDetect"));
                TiltThreshold = Convert.ToInt32(ini.IniReadValue("Config", "TiltThreshold"));
                IsDeviationDebugActive = Convert.ToBoolean(ini.IniReadValue("Config", "IsDeviationDebugActive"));

                IsShowCameraStatus = Convert.ToBoolean(ini.IniReadValue("Config", "ShowCameraStatus"));

                NoGunMode = Convert.ToBoolean(ini.IniReadValue("Config", "bNoGunMode"));

                //扫码枪参数
                barcodeGunCommuMethod = (BarcodeGunCommuMethod)Enum.Parse(typeof(BarcodeGunCommuMethod), ini.IniReadValue("Config", "BarcodeGunCommuMethod")); //扫码枪通讯方式
                gunSerial.Serial = ini.IniReadValue("Config", "Com");//扫码枪串口
                gunSerial.BaudRate = Convert.ToInt32(ini.IniReadValue("Config", "Baud"));//扫码枪波特率

                //来料偏差参数
                deviation.MaxHeight = Convert.ToSingle(ini.IniReadValue("Limit", "Height_H"));
                deviation.MinHeight = Convert.ToSingle(ini.IniReadValue("Limit", "Height_L "));
                deviation.DeviationSet = Convert.ToInt32(ini.IniReadValue("Limit", "voxel_size"));
                deviation.IsPointCloud = Convert.ToBoolean(ini.IniReadValue("Limit", "ShowImg"));
                deviation.IsDownSampleShow = Convert.ToBoolean(ini.IniReadValue("Limit", "IsDownSampleShow"));
                DeviationCamID = ini.IniReadValue("Limit", "CameraID");
                if (DeviationCamID.Equals(""))
                {
                    LogHelper.Event_LogShow("Read deviation camera id from ini failed");
                }
                else
                {
                    deviation.DeviationCamID = Convert.ToInt32(DeviationCamID);
                }

                DeviationMode = ini.IniReadValue("Limit", "Mode");
                if (DeviationMode.Equals(""))
                {
                    LogHelper.Event_LogShow("Read deviation mode from ini failed");
                }
                else
                {
                    deviation.DeviationMode = (int)Enum.Parse(typeof(DeviationMode), DeviationMode);
                }

                deviation.RemoveNum = Convert.ToInt32(ini.IniReadValue("Limit", "RemoveNum"));

                FirstMethod = ini.IniReadValue("Limit", "FirstMethod");
                if (FirstMethod.Equals(""))
                {
                    LogHelper.Event_LogShow("Read first method from ini failed");
                }
                else
                {
                    deviation.FirstMethod = (int)Enum.Parse(typeof(FirstMethod), FirstMethod);
                }

                deviation.ICPDistFirst = Convert.ToInt32(ini.IniReadValue("Limit", "ICPDistFirst"));

                deviation.ICPDistSecond = Convert.ToInt32(ini.IniReadValue("Limit", "ICPDistSecond"));

                EstimationMethod = ini.IniReadValue("Limit", "EstimationMethod");
                if (FirstMethod.Equals(""))
                {
                    LogHelper.Event_LogShow("Read estimation method from ini failed");
                }
                else
                {
                    deviation.ICPEstimation = (int)Enum.Parse(typeof(EstimationMethod), EstimationMethod);
                }

                deviation.ICPFitness = Convert.ToDouble(ini.IniReadValue("Limit", "ICPFitness"));
                deviation.ICPRmse = Convert.ToDouble(ini.IniReadValue("Limit", "ICPRmse"));
                deviation.ICPMaxIter = Convert.ToInt32(ini.IniReadValue("Limit", "ICPMaxIter"));
                deviation.ICPNumber = Convert.ToInt32(ini.IniReadValue("Limit", "ICPnumber"));
                deviation.IsCluster = Convert.ToBoolean(ini.IniReadValue("Limit", "IsCluster"));
                deviation.Epsilon = Convert.ToInt32(ini.IniReadValue("Limit", "Epsilon"));
                deviation.Minpts = Convert.ToInt32(ini.IniReadValue("Limit", "Minpts"));

                //服务器参数
                serviceParam.IP = ini.IniReadValue("Sever", "IP");
                serviceParam.Port = ini.IniReadValue("Sever", "Port");
                if (UpdateIModeAction != null)
                    UpdateIModeAction();
                //定位识别参数
                calib_Pram.ThreshValue_H_MIN = int.Parse(ini.IniReadValue("CalibPram", "threshValue_H_MIN"));
                calib_Pram.ThreshValue_H = float.Parse(ini.IniReadValue("CalibPram", "threshValue_H"));
                calib_Pram.ThreshValue_L = Convert.ToInt32(ini.IniReadValue("CalibPram", "threshValue_L"));
                calib_Pram.Round = float.Parse(ini.IniReadValue("CalibPram", "Round"));
                calib_Pram.Radius = float.Parse(ini.IniReadValue("CalibPram", "Radius"));
                calib_Pram.Area = Convert.ToInt32(ini.IniReadValue("CalibPram", "Area"));
                calib_Pram.Delta = Convert.ToInt32(ini.IniReadValue("CalibPram", "Delta"));
                calib_Pram.Value = Convert.ToInt32(ini.IniReadValue("CalibPram", "Value"));
                calib_Pram.Find = Convert.ToInt32(ini.IniReadValue("CalibPram", "Find"));

                calib_Pram.CornerYDis = float.Parse(ini.IniReadValue("CalibPram", "cornerYDis"));
                calib_Pram.FilterFarthest3DPointDis = int.Parse(ini.IniReadValue("CalibPram", "filterFarthest3DPointDis"));
                calib_Pram.FilterClosest3DPointDis = int.Parse(ini.IniReadValue("CalibPram", "filterClosest3DPointDis"));
                calib_Pram.Cluster3DPointDis = int.Parse(ini.IniReadValue("CalibPram", "cluster3DPointDis"));
                calib_Pram.ThetaMin = int.Parse(ini.IniReadValue("CalibPram", "thetaMin"));
                calib_Pram.ThetaMax = int.Parse(ini.IniReadValue("CalibPram", "thetaMax"));
                calib_Pram.Filter3DCulsterDis = float.Parse(ini.IniReadValue("CalibPram", "filter3DCulsterDis"));

                markBoardHeight = Convert.ToInt32(ini.IniReadValue("CalibPram", "MarkBoardHeight"));
                markBoardDepthField = Convert.ToInt32(ini.IniReadValue("CalibPram", "MarkBoardDepthField"));
                locationMedianFilter = Convert.ToBoolean(ini.IniReadValue("CalibPram", "MedianFilter"));

                ShowMinimizeBtn = Convert.ToBoolean(ini.IniReadValue("Config", "ShowMinimizeBtn"));
                IsDisorderMode = Convert.ToBoolean(ini.IniReadValue("Config", "IsDisorderMode"));
                IsMultiGunLockMode = Convert.ToBoolean(ini.IniReadValue("Config", "IsMultiGunLockMode"));
                IsPreWorkModeActive = Convert.ToBoolean(ini.IniReadValue("Config", "IsPreWorkModeActive"));
                IsImagePositionBox = Convert.ToBoolean(ini.IniReadValue("Config", "IsImagePositionBox"));

                bSQL = Convert.ToBoolean(ini.IniReadValue("Config", "bSQL"));//是否数据库
                CopyCameraList();
                //加载相机列表
                CamList.Clear();
                LoadCameraList(CamNum);

                GunList.Clear();
                //加载电枪列表
                for (int m = 0; m < GunNum; m++)
                {
                    Gun_Info GunTemp = new Gun_Info();
                    string param = "Gun" + m.ToString();
                    GunTemp.GunID = m;
                    GunTemp.Type = ini.IniReadValue(param, "Gun");
                    string psetStr = ini.IniReadValue(param, "P_Set ");
                    GunTemp.P_Set = string.IsNullOrEmpty(psetStr) ? 1 : Convert.ToInt32(psetStr);
                    GunTemp.Mode = ini.IniReadValue(param, "Mode");
                    GunTemp.Str_Com = ini.IniReadValue(param, "Com");
                    GunTemp.Str_Baud = ini.IniReadValue(param, "Baud");
                    if (GunTemp.Mode == "Net-LAN")
                    {
                        GunTemp.b_Com = false;
                    }
                    else if (GunTemp.Mode == "Com-IO")
                    {
                        GunTemp.b_Com = true;
                    }
                    GunTemp.Str_IP = ini.IniReadValue(param, "IP");
                    string PortStr = ini.IniReadValue(param, "Port");
                    GunTemp.Port = string.IsNullOrEmpty(PortStr) ? 0 : Convert.ToInt32(PortStr);
                    GunTemp.Color_box = ini.IniReadValue(param, "GunColorbox");
                    GunList.Add(GunTemp);
                }

                for (int i = 0; i < Param.GunCommList.Count; i++)
                {
                    Param.GunCommList[i].Close();
                }

                Param.GunCommList.Clear();
                for (int i = 0; i < Param.GunList.Count; i++)
                {
                    Gun_Result gunResult = new Gun_Result();
                    gunResult.Gun_ID = i;
                    gunResult.b_Result = false;
                    gunResult.b_Rev = false;
                    gunResult.b_StartWork = false;
                    gunResult.d_angle = 0;
                    gunResult.d_toruqe = 0;
                    gunResult.P_set = 0;
                    gunResult.str_Result = null;
                    GlobalData.publicData.list_GunResult.Add(gunResult);
                    //CurrPost[i] = -1;
                    //SumNum[i] = 0;
                    //gunNotinPlaceCount[i] = 0;

                    Param.GunCommList.Add(new GunInstance(Param.GunList[i]));
                }

                ResetGunControlFlag();
                //加载标记板列表
                CalibList.Clear();
                LoadCalibList(CalibNum);
                MainPageMenuList?.Clear();
                LoadMainPageMenu();
                UpdateTopMenuAction?.Invoke();
                LoadGunStateShow();

                gunStateListFontSize = Convert.ToInt32(ini.IniReadValue("Config", "GunStateListFontSize"));
                IsFreeLayout = Convert.ToBoolean(ini.IniReadValue("Config", "bFreeLayout"));

                GunOKStateHoldTime = Convert.ToInt32(ini.IniReadValue("Config", "GunOKStateHoldTime"));
                GunNGStateHoldTime = Convert.ToInt32(ini.IniReadValue("Config", "GunNGStateHoldTime"));

                publicData.i_enable = Convert.ToInt32(ini.IniReadValue("IO", "enable"));
                publicData.b_enable = Convert.ToBoolean(ini.IniReadValue("IO", "enableValue"));
                publicData.i_unable = Convert.ToInt32(ini.IniReadValue("IO", "unable"));
                publicData.b_unable = Convert.ToBoolean(ini.IniReadValue("IO", "unableValue"));
                publicData.i_OK = Convert.ToInt32(ini.IniReadValue("IO", "OK"));
                publicData.b_OK = Convert.ToBoolean(ini.IniReadValue("IO", "OKValue"));
                publicData.i_NG = Convert.ToInt32(ini.IniReadValue("IO", "NG"));
                publicData.b_NG = Convert.ToBoolean(ini.IniReadValue("IO", "NGValue"));

                publicData.GunReceiveTimeout = Convert.ToInt32(ini.IniReadValue("Config", "GunReceiveTimeout"));
                publicData.GunSendTimeout = Convert.ToInt32(ini.IniReadValue("Config", "GunSendTimeout"));

                OutPostionSelectInfo = Convert.ToBoolean(ini.IniReadValue("MainControlWork", "OutPostionSelectInfo"));
                GlobalData.publicData.OutPositionReceive = OutPostionSelectInfo;
                CheckNextOffsetValueIsZero = Convert.ToBoolean(ini.IniReadValue("MainControlWork", "CheckNextOffsetValueIsZero"));
                NeedDisable = Convert.ToBoolean(ini.IniReadValue("MainControlWork", "NeedDisable"));

                var value = jsonParams.Where(x => x.Key == "ProcessSwitch").FirstOrDefault().Value;
                ProcessSwitch = Convert.ToBoolean(value);
                value = jsonParams.Where(x => x.Key == "CommTemplateSwitch").FirstOrDefault().Value;
                CommTemplateSwitch = Convert.ToBoolean(value);
                value = jsonParams.Where(x => x.Key == "ScriptInputSwitch").FirstOrDefault().Value;
                ScriptInputSwitch = Convert.ToBoolean(value);

                //存拧紧图相关
                IsSaveTighteningImage = Convert.ToBoolean(ini.IniReadValue("Save", "IsSaveTighteningImage"));
                SaveTighteningImage.SaveDays = Convert.ToInt32(ini.IniReadValue("Save", "SaveDays"));
                SaveTighteningImage.IsAutoSave = Convert.ToBoolean(ini.IniReadValue("Save", "IsAutoSave"));

                IsGunDoOffset = Convert.ToBoolean(ini.IniReadValue("GunInteractive", "GunDoOffset"));
                ShowNGList = Convert.ToBoolean(ini.IniReadValue("Config", "ShowNGList"));

                MainPageColorAngle = Convert.ToInt32(ini.IniReadValue("MainPagePic", "MainPageColorAngle"));

                UseLocateParamTemplate = Convert.ToBoolean(ini.IniReadValue("ParamTemplate", "UseLocateParamTemplate"));
                UseDeviationParamTemplate = Convert.ToBoolean(ini.IniReadValue("ParamTemplate", "UseDeviationParamTemplate"));
                CalibParamIndex = Convert.ToInt32(ini.IniReadValue("ParamTemplate", "CalibParamIndex"));
                DeviationParamIndex = Convert.ToInt32(ini.IniReadValue("ParamTemplate", "DeviationParamIndex"));

                float[] calibBoardData_woshi = new float[3];
                calibBoardData_woshi[0] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "woshi_x"));
                calibBoardData_woshi[1] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "woshi_y"));
                calibBoardData_woshi[2] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "woshi_z"));

                float[] calibBoardData_lishi = new float[3];
                calibBoardData_lishi[0] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "lishi_x"));
                calibBoardData_lishi[1] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "lishi_y"));
                calibBoardData_lishi[2] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "lishi_z"));

                float[] calibBoardData_dz = new float[3];
                calibBoardData_dz[0] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "dz_x"));
                calibBoardData_dz[1] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "dz_y"));
                calibBoardData_dz[2] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "dz_z"));

                float[] calibBoardData_jiada_lishi = new float[3];
                calibBoardData_jiada_lishi[0] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "jiada_lishi_x"));
                calibBoardData_jiada_lishi[1] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "jiada_lishi_y"));
                calibBoardData_jiada_lishi[2] = Convert.ToSingle(ini.IniReadValue("CalibBoardParam", "jiada_lishi_z"));

                headData = new List<float[]>();
                headData.Add(calibBoardData_woshi);
                headData.Add(calibBoardData_lishi);
                headData.Add(calibBoardData_dz);
                headData.Add(calibBoardData_jiada_lishi);

                for (int i = 0; i < headData.Count(); i++)
                {
                    LogHelper.Event_LogShow("headData " + i.ToString() + " : " + headData[i][0].ToString() + ", " + headData[i][1].ToString() + ", " + headData[i][2].ToString());
                }

                //float[] calibData_1 = new float[3]{ 32, -69, (float)-15.3 };
                //float[] calibData_2 = new float[3]{ 32, -94, (float)-10.65 };
                //float[] calibData_3 = new float[3]{ 32, -45, (float)6.3 };
                //headData = new List<float[]>();
                //headData.Add(calibData_1);
                //headData.Add(calibData_2);
                //headData.Add(calibData_3);
                //calibBoardType = 4;

                //设置有误来料偏差时状态信息
                if (IsDeviation)
                {
                    publicData.b_Depth = true;
                }
                else
                {
                    publicData.b_Depth = false;
                }
                LoadContinueParam();
            }
            //catch (DllNotFoundException dllEX)
            //{
            //    LogHelper.Event_LogShow(dllEX.ToString(), TsLib.LogLevel.Error);
            //    OnShowMessageBoxCallBack.Invoke(dllEX.ToString());
            //}
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
                return false;
            }

            return true;
        }

        public static List<string> GetPsetListByID(int id)
        {
            try
            {
                List<string> list = new List<string>();

                if (GunCommList.Count > 0)
                {
                    if (GunCommList[id].GetPsetList().Count > 0)
                    {
                        list = GunCommList[id].GetPsetList();
                    }
                    else if (GlobalData.publicData.list_GunResult[id].P_set > 0)
                    {
                        if (GlobalData.publicData.list_GunResult[id].P_set > 0)
                        {
                            for (int i = 0; i < GlobalData.publicData.list_GunResult[id].P_set; i++)
                            {
                                list.Add((i + 1).ToString());
                            }
                        }
                    }
                    else
                    {
                        if (GunList[id].P_Set > 0)
                        {
                            for (int i = 0; i < GunList[id].P_Set; i++)
                            {
                                list.Add((i + 1).ToString());
                            }
                        }
                    }
                }
                return list;
            }
            catch
            {
                return null;
            }

        }

        public static DateTime? GetDateTimeByTicks(long ticks)
        {
            try
            {
                return new DateTime(new DateTime(1970, 1, 1, 8, 0, 0).Ticks + long.Parse(ticks + "0000000"));

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }

            return null;
        }

        private static void SetLogLevel(string level)
        {
            if (string.IsNullOrEmpty(level))
            {
                return;
            }

            Log.Log.SetUp();
            Log.Log.SetLogLevel(Param.LogLevelList[Convert.ToInt32(level)].ToString());

            setLoglevel(Convert.ToInt32(level));

            if (!Param.IsSaveLog)
            {
                Log.Log.ShutDown();
                setLoglevel(5);
            }
        }

        /// <summary>
        /// 修改标定信息
        /// </summary>
        /// <param name="i"></param>
        /// <param name="calib_Info"></param>
        public static void SaveCalibInfo(int i, Calib_Info calib_Info, int poseIndex)
        {
            try
            {
                IniWrite($"Calib{i}", $"Pose{poseIndex}_X", calib_Info.poseInfo.poseDatas[poseIndex].x.ToString("f3"));
                IniWrite($"Calib{i}", $"Pose{poseIndex}_Y", calib_Info.poseInfo.poseDatas[poseIndex].y.ToString("f3"));
                IniWrite($"Calib{i}", $"Pose{poseIndex}_Z", calib_Info.poseInfo.poseDatas[poseIndex].z.ToString("f3"));
                LogHelper.Event_LogShow("标定信息已修改", true);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow($"修改标定信息出错:{ex.ToString()}", true, TsLib.LogLevel.Error);
            }
        }

        /// <summary>
        /// 获取标记版对应的电枪ID
        /// 如果电枪总数小于配置文件中设置的电枪ID
        /// 对应的标记版的电枪ID自动置为0
        /// </summary>
        /// <returns></returns>
        public static int GetCalibGunNo(int i, int gunid)
        {
            if (GunNum <= gunid)
            {
                //写入配置文件
                IniWrite($"Calib{i}", "GunID", "0");
                gunid = 0;
            }

            return gunid;
        }

        public static void LoadCalibList(int calibNum)
        {
            try
            {
                //加载标记版
                for (int i = 0; i < calibNum; i++)
                {
                    Calib_Info CalibTemp = new Calib_Info();
                    string param = "Calib" + i.ToString();
                    CalibTemp.Calib_ID = i;

                    int gunid = Convert.ToInt32(ini.IniReadValue(param, "GunID"));

                    CalibTemp.GunID = GetCalibGunNo(i, gunid);

                    Led_Info LedTemp = new Led_Info();
                    int ledNum = Convert.ToInt32(ini.IniReadValue(param, "Lednum"));
                    List<int> ledList = new List<int>();

                    for (int n = 0; n < ledNum - 1; n++)
                    {
                        string space = ini.IniReadValue(param, "Space" + n);

                        if (string.IsNullOrEmpty(space))
                        {
                            LogHelper.Event_LogShow($"灯珠间距为空,灯珠数量:{ledNum}", TsLib.LogLevel.Error);
                            break;
                        }

                        ledList.Add(Convert.ToInt32(space));
                    }

                    LedTemp.LedNum = ledNum;
                    LedTemp.List_Space = ledList;
                    CalibTemp.led = LedTemp;
                    if (Param.markBoardType == 0)
                    {
                        CalibTemp.color = Convert.ToInt32(Enum.Parse(typeof(CalibColor), ini.IniReadValue(param, "Color"), true));
                    }
                    else if (Param.markBoardType == 1)
                    {
                        CalibTemp.color = Convert.ToInt32(Enum.Parse(typeof(CalibBoardType_3_4), ini.IniReadValue(param, "Color"), true));
                    }

                    PoseInfo PoseInfoTemp = new PoseInfo();
                    List<PoseData> poseDatas = new List<PoseData>();

                    int poseNum = Convert.ToInt32(ini.IniReadValue(param, "PoseNum"));
                    for (int n = 0; n < poseNum; n++)
                    {
                        PoseData temp = new PoseData();
                        temp.x = Convert.ToSingle(ini.IniReadValue(param, "Pose" + n + "_X"));
                        temp.y = Convert.ToSingle(ini.IniReadValue(param, "Pose" + n + "_Y"));
                        temp.z = Convert.ToSingle(ini.IniReadValue(param, "Pose" + n + "_Z"));

                        poseDatas.Add(temp);

                        //CalibTemp.PoseX = Convert.ToSingle(ini.IniReadValue(param, "Pose_X"));
                        //CalibTemp.PoseY = Convert.ToSingle(ini.IniReadValue(param, "Pose_Y"));
                        //CalibTemp.PoseZ = Convert.ToSingle(ini.IniReadValue(param, "Pose_Z"));
                    }

                    PoseInfoTemp.poseNum = poseNum;
                    PoseInfoTemp.poseDatas = poseDatas;
                    CalibTemp.poseInfo = PoseInfoTemp;

                    string str = ini.IniReadValue(param, "b_Jude");
                    CalibTemp.limit = (Limit)Enum.Parse(typeof(Limit), str, true);

                    CalibList.Add(CalibTemp);
                }

                publicData.i_enable = Convert.ToInt32(ini.IniReadValue("IO", "enable"));
                publicData.b_enable = Convert.ToBoolean(ini.IniReadValue("IO", "enableValue"));
                publicData.i_unable = Convert.ToInt32(ini.IniReadValue("IO", "unable"));
                publicData.b_unable = Convert.ToBoolean(ini.IniReadValue("IO", "unableValue"));
                publicData.i_OK = Convert.ToInt32(ini.IniReadValue("IO", "OK"));
                publicData.b_OK = Convert.ToBoolean(ini.IniReadValue("IO", "OKValue"));
                publicData.i_NG = Convert.ToInt32(ini.IniReadValue("IO", "NG"));
                publicData.b_NG = Convert.ToBoolean(ini.IniReadValue("IO", "NGValue"));

                //设置有误来料偏差时状态信息
                if (IsDeviation)
                {
                    publicData.b_Depth = true;
                }
                else
                {
                    publicData.b_Depth = false;
                }

                LoadMainPageMenu();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }
        public static void CopyCameraList()
        {
            if (IsChangeProject)
            {
                OldCamList.Clear();
                foreach (var caminfo in CamList)
                {
                    CamInfo camInfo1 = new CamInfo();
                    camInfo1.CamSn = caminfo.CamSn;
                    OldCamList.Add(camInfo1);
                }
            }

        }
        public static void LoadCameraList(int CamNum)
        {
            try
            {
                //加载相机列表
                for (int i = 0; i < CamNum; i++)
                {
                    CamInfo camInfo = new CamInfo();
                    camInfo.CamSn = ini.IniReadValue("Cam" + i.ToString(), "camera");
                    if (IsChangeProject && OldCamList.Count != CamNum)
                    {
                        IsChangeProject = false;
                        IsNeedReConnectCamera = true;
                    }
                    else if (IsChangeProject && OldCamList[i].CamSn != camInfo.CamSn)
                    {
                        IsChangeProject = false;
                        IsNeedReConnectCamera = true;
                    }
                    camInfo.GainValue = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "GainValue"));
                    camInfo.Exposure = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Exposure"));
                    camInfo.AlogGain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "AlogGain"));
                    camInfo.Depth_Exp = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Depth_Exp"));
                    camInfo.Depth_Gain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Depth_Gain"));
                    camInfo.Depth_AlogGain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Depth_AlogGain"));
                    camInfo.Color_Auto_Exp = Convert.ToBoolean(ini.IniReadValue("Cam" + i.ToString(), "Color_Auto_Exp"));
                    camInfo.Color_Exp = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Color_Exp"));
                    camInfo.Color_R_Gain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Color_R_Gain"));
                    camInfo.Color_G_Gain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Color_G_Gain"));
                    camInfo.Color_B_Gain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Color_B_Gain"));
                    camInfo.Color_AlogGain = Convert.ToInt32(ini.IniReadValue("Cam" + i.ToString(), "Color_AlogGain"));
                    CamList.Add(camInfo);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        public static void ModifyListAdd(string section, string key, string value)
        {
            try
            {
                int i = ModifyList.Select(s => s.Section == section && s.Key == key).ToList().IndexOf(true);
                if (i >= 0)
                {
                    ModifyInfo mi = ModifyList[i];
                    mi.Value = value;
                    ModifyList[i] = mi;
                }
                else
                {
                    ModifyList.Add(new ModifyInfo() { Section = section, Key = key, Value = value });
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }
        public static void GlobalVariableModifyListAdd(string section, string key, string value)
        {
            try
            {
                int i = GlobalVariableModifyList.Select(s => s.Section == section && s.Key == key).ToList().IndexOf(true);
                if (i >= 0)
                {
                    ModifyInfo mi = GlobalVariableModifyList[i];
                    mi.Value = value;
                    GlobalVariableModifyList[i] = mi;
                }
                else
                {
                    GlobalVariableModifyList.Add(new ModifyInfo() { Section = section, Key = key, Value = value });
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        public static void IniErase(string section)
        {
            try
            {
                if (b_Erase)
                {
                    ini.EraseSection(section);
                }
                else
                {
                    LogHelper.Event_LogShow("删除ini文件内容失败，当前ini文件不可写", TsLib.LogLevel.Error);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        public static void IniWrite(string section, string key, string value)
        {
            try
            {
                if (b_Write)
                {
                    ini.IniWriteValue(section, key, value);
                }
                else
                {
                    LogHelper.Event_LogShow("写入ini文件失败，当前ini文件不可写", TsLib.LogLevel.Error);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        /// <summary>
        /// 验证整数输入
        /// </summary>
        /// <param name="msg">传递错误信息</param>
        /// <param name="str">要验证的输入字符串</param>
        /// <remarks>
        /// 如果输入无法转换为整数，或输入为负数，则添加错误信息并返回 false；
        /// 否则返回 true
        /// </remarks>
        public static bool EstimateInt(ref string msg, string str)
        {
            try
            {
                if (!int.TryParse(str, out int value))
                {
                    msg += ":非法输入，请重新输入";
                    OnShowMessageBoxCallBack?.Invoke(msg);
                    return false;
                }

                if (value < 0)
                {
                    msg += ":必须大于等于0,请重新输入";
                    OnShowMessageBoxCallBack?.Invoke(msg);
                    return false;
                }
            }
            catch (Exception ex)
            {
                msg = "非法输入：" + ex.Message;
                OnShowMessageBoxCallBack?.Invoke(msg);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 验证整数输入是否在指定范围内
        /// </summary>
        /// <param name="type">数值类型，int 或 float</param>
        /// <param name="msg">传递错误信息</param>
        /// <param name="str">要验证的输入字符串</param>
        /// <param name="min">最小值（包含）</param>
        /// <param name="max">最大值（包含）</param>
        /// <remarks>
        /// 对于整数：
        /// 1. 允许正整数和0；
        /// 2. 只有当输入为"-1"且最小值也为-1时才允许；
        /// 3. 整数需要在给定的范围内。
        /// 
        /// 对于浮点数：
        /// 
        /// </remarks>
        public static bool Estimate(string type, ref string msg, string str, int min, int max)
        {
            try
            {
                // 如果是整数，除非用户输入及 min 均为 -1，否则都会判定为非法
                if (type == "int")
                {
                    Regex regex = new Regex(@"^(?!-?\d+$).+");
                    if (regex.IsMatch(str) || String.IsNullOrEmpty(str))
                    {
                        if (str != "-1" || min != -1)
                        {
                            msg += "：非法输入，请输入整数";
                            OnShowMessageBoxCallBack?.Invoke(msg);
                            return false;
                        }
                    }

                    if (!int.TryParse(str, out int value))
                    {
                        msg = $"{msg}：({min},{max})，请重新输入";
                        OnShowMessageBoxCallBack?.Invoke(msg);
                        return false;
                    }

                    if (min <= value && value <= max)
                    {
                        return true;
                    }
                    else
                    {
                        msg = $"{msg}：({min},{max})，请重新输入";
                        OnShowMessageBoxCallBack?.Invoke(msg);
                        return false;
                    }
                }
                else if (type == "float")
                {
                    if (!float.TryParse(str, out float value))
                    {
                        msg = $"{msg}：非法输入，请重新输入";
                        OnShowMessageBoxCallBack?.Invoke(msg);
                        return false;
                    }

                    if ((float)min <= value && value <= (float)max)
                    {
                        return true;
                    }
                    else
                    {
                        msg = $"{msg}：超出阈值范围({min},{max})，请重新输入";
                        OnShowMessageBoxCallBack?.Invoke(msg);
                        return false;
                    }
                }
                else
                {
                    msg = "类型输入错误，请检查代码";
                    OnShowMessageBoxCallBack?.Invoke(msg);
                    return false;
                }

            }
            catch (Exception ex)
            {
                msg = "非法输入：" + ex.Message;
                OnShowMessageBoxCallBack?.Invoke(msg);
                return false;
            }
        }

        //标记版颜色list
        public static List<CalibColor> CalibColorList
        {
            get => Enum.GetValues(typeof(CalibColor)).Cast<CalibColor>().ToList();
        }

        //判定标准--标记版
        public static List<Limit> LimitList
        {
            get => Enum.GetValues(typeof(Limit)).Cast<Limit>().ToList();
        }

        //电枪型号list
        public static List<string> GunTypeList
        {
            get => new List<string> { "Atlas PF4000", "Atlas PF600", "Hantas MDC26", "Desoutter CVI3", "Dummy V1", "Danikor PTC DSH" , "LIYOUTEC" };
        }

        //电枪通讯方式list
        public static List<string> CommuMethodList
        {
            get => new List<string> { "Net-LAN", "Com-IO" };
        }
        //public static List<CommuMethod> CommuMethodList
        //{
        //    get => Enum.GetValues(typeof(CommuMethod)).Cast<CommuMethod>().ToList();
        //}

        //电枪DO值
        public static List<bool> DOValueList
        {
            get => new List<bool>() { true, false };
        }

        //电枪DO
        public static List<string> DOList
        {
            get => new List<string> { "DO1", "DO2", "DO3", "DO4" };
        }

        //电枪IO值
        public static List<bool> IOValueList
        {
            get => new List<bool>() { true, false };
        }

        //电枪IO
        public static List<string> IOList
        {
            get => new List<string> { "IO1", "IO2", "IO3", "IO4" };
        }

        //扫码枪通讯方式
        public static List<BarcodeGunCommuMethod> BarcodeGunCommuMethodList
        {
            get => Enum.GetValues(typeof(BarcodeGunCommuMethod)).Cast<BarcodeGunCommuMethod>().ToList();
        }


        //电枪串口号
        public static List<string> SerialPortList
        {
            //get => Enum.GetValues(typeof(SerialPort)).Cast<SerialPort>().ToList();
            get => new List<string> { "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8" };
        }

        //电枪波特率
        public static List<string> BaudRateList
        {
            get => new List<string> { "9600", "19200", "38400", "115200" };
        }

        //电枪状态列表字体大小
        public static List<string> GunStateListFontSizeList
        {
            get => new List<string> { "8", "9", "10", "11", "12", "14", "16", "18", "20", "22", "24", "26", "28", "32", "36" };
        }


        //电枪状态颜色
        public static List<string> GunStateColorList
        {
            get => new List<string> { "Blue", "Yellow", "Pink", "Black" };
        }

        //点云匹配方式
        public static List<FirstMethod> FirstMethodList
        {
            get => Enum.GetValues(typeof(FirstMethod)).Cast<FirstMethod>().ToList();
        }

        //点云匹配评估方式
        public static List<EstimationMethod> EstimationMethodList
        {
            get => Enum.GetValues(typeof(EstimationMethod)).Cast<EstimationMethod>().ToList();
        }

        //标定板类型
        public static List<CalibColor> CalibBoardTypeList
        {
            get => Enum.GetValues(typeof(CalibColor)).Cast<CalibColor>().ToList();
        }

        //标定板类型
        public static List<CalibBoardType_3_4> CalibBoardType_3_4_List
        {
            get => Enum.GetValues(typeof(CalibBoardType_3_4)).Cast<CalibBoardType_3_4>().ToList();
        }

        //标定类型
        public static List<CalibType> CalibTypeList
        {
            get => Enum.GetValues(typeof(CalibType)).Cast<CalibType>().ToList();
        }

        //批头类型
        public static List<HeadType> HeadTypeList
        {
            get => Enum.GetValues(typeof(HeadType)).Cast<HeadType>().ToList();
        }

        //触发模式
        public static List<TriggerMode> TriggerModeList
        {
            get => Param.ProcessSwitch ? Enum.GetValues(typeof(TriggerMode)).Cast<TriggerMode>().Where(x => x >= TriggerMode.通讯控枪跳点).ToList() : Enum.GetValues(typeof(TriggerMode)).Cast<TriggerMode>().Where(x => x < TriggerMode.扫码枪方式).ToList();
        }

        //标记板类型
        public static List<BoardType> BoardTypeList
        {
            get => Enum.GetValues(typeof(BoardType)).Cast<BoardType>().ToList();
        }

        //来料偏差模式
        public static List<DeviationMode> DeviationModeList
        {
            get => Enum.GetValues(typeof(DeviationMode)).Cast<DeviationMode>().ToList();
        }

        //相机编号列表
        public static List<int> CamreaNumList
        {
            get => new List<int> { 0, 1, 2, 3 };
        }

        //角色列表
        public static List<string> RoleList
        {
            get => new List<string>() { "管理员", "操作员", "维护员" };
        }

        public static List<string> WorkTypeList
        {
            get => new List<string>() { "拧紧", "预拧" };
        }

        //螺丝型号
        public static List<Screw> ScrewTypeList
        {
            get => Enum.GetValues(typeof(Screw)).Cast<Screw>().ToList();
        }

        public static List<LogLevel> LogLevelList
        {
            get => Enum.GetValues(typeof(LogLevel)).Cast<LogLevel>().ToList();
        }

        public static char[] InvaildSymbolList
        {
            get => new char[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        }

        public static bool ContainsInvalidCharacters(string input)
        {
            string pattern = "[^A-Za-z0-9-_]";
            Regex regex = new Regex(pattern);

            return regex.IsMatch(input);
        }

        //保存修改
        public static bool Save()
        {
            bool modifyedcalib = false;
            bool res = true;
            int lastmode = Param.deviation.DeviationMode;
            int lasttriggermode = Param.i_Mode;
            try
            {
                foreach (var v in ModifyList)
                {
                    IniWrite(v.Section, v.Key, v.Value);

                    if (v.Section[..^1].Equals("Cam"))
                    {
                        LoadCameraList(CamNum);
                        ChangeCameraParamAction();
                    }

                    if (v.Key.Equals("camera"))
                    {
                        ChangeCameraAction();
                    }

                    //判断是否修改了相机总数
                    if (v.Key.Equals("CamNum"))
                    {
                        //加载相机列表
                        CamList.Clear();
                        LoadCameraList(CamNum);
                        ChangeCameraAction();
                    }

                    //判断是否修改了标记板总数
                    if (v.Key.Equals("CalibNum"))
                    {
                        //加载标记版列表
                        CalibList.Clear();
                        LoadCalibList(CalibNum);
                    }

                    if (v.Key.Equals("GunNum") || v.Section.Substring(0, v.Section.Length - 1).Equals("Gun"))
                    {
                        for (int i = 0; i < Param.GunCommList.Count; i++)
                        {
                            Param.GunCommList[i].Close();
                        }

                        Param.GunCommList.Clear();
                        for (int i = 0; i < Param.GunList.Count; i++)
                        {
                            Param.GunCommList.Add(new GunInstance(Param.GunList[i]));
                        }

                        //UpdateGunInfo();
                    }

                    if (v.Key.Equals("MainPageMenu"))
                    {
                        MainPageMenuList?.Clear();
                        LoadMainPageMenu();
                    }

                    if (v.Section.Substring(0, v.Section.Length - 1).Equals("Calib"))
                    {
                        modifyedcalib = true;
                        //ResetCalib();
                    }

                    if (v.Section.Equals("Limit") && v.Key.Equals("Mode"))
                    {

                        Param.DeviationMode = v.Value;

                        Param.deviation.DeviationMode = (int)Enum.Parse(typeof(DeviationMode), Param.DeviationMode);
                        set_realfix_enum(Param.deviation.DeviationMode);

                        //string depthFile = Param.Str_Path + "Depth.txt";
                        //string colorFile = Param.Str_Path + "Color.png";
                        //if (File.Exists(depthFile))
                        //{
                        //    File.Delete(depthFile);
                        //}

                        //if (File.Exists(colorFile))
                        //{
                        //    File.Delete(colorFile);
                        //}
                    }

                    if (v.Key.Equals("boardType"))
                    {
                        ResetBoardType();
                    }

                    if (v.Key.Equals("bNoControlGun"))
                    {
                        ResetGunControlFlag();
                    }

                    if (v.Section.Equals("CalibPram"))
                    {
                        ResetPoseCoef();

                        ReSetPosePlaneCoefAdvanced();
                    }

                    if (v.Key.Equals("markBoardType"))
                    {
                        ResetMarkBoardType();
                    }
                }
                //保存后清理
                //ModifyList.Clear();

                foreach (var v in GlobalVariableModifyList)
                {
                    //if(v.Key.Equals("ScriptInputSwitch")&&v.Value.Equals("False") &&ScriptInputSwitch)
                    //{
                    //    Param.GlobalParamChanged?.Invoke("ScriptInputSwitch");
                    //}
                    SettingsWriter.AddOrUpdateAppSetting($"{v.Section}:{v.Key}", v.Value);
                }
                if (GlobalVariableModifyList.Count() > 0)
                {
                    Configuration.Reload();
                }
                //GlobalVariableModifyList.Clear();

                ReNew();
                if (modifyedcalib)
                {
                    ResetCalib();
                }

                if (lastmode != Param.deviation.DeviationMode)
                {
                    string depthFile = Param.Str_Path + "Depth.txt";
                    string colorFile = Param.Str_Path + "Color.png";
                    string pm2dFile = Param.Str_Path + "PM2D.txt";
                    if (File.Exists(depthFile))
                    {
                        File.Delete(depthFile);
                    }

                    if (File.Exists(colorFile))
                    {
                        File.Delete(colorFile);
                    }

                    if (File.Exists(pm2dFile))
                    {
                        File.Delete(pm2dFile);
                    }
                }

                SetLogLevel(LogLevel);//设置日志等级

                string tagetPath = configPath + "\\Vision_Configs\\" + project + "\\Setup.ini";
                string tagetBackupPath = configPath + "\\Setup_Backup.ini";
                File.Copy(iniFile, tagetPath, true);
                File.Copy(iniFile, tagetBackupPath, true);

                if ((Param.i_Mode >= 2 && lasttriggermode < 2) || (Param.i_Mode < 2 && lasttriggermode >= 2))
                {
                    ChangeAdvanceMode?.Invoke();
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }

            return res;
        }
        public static void CopyIniToProject()
        {
            try
            {
                string tagetPath = configPath + "\\Vision_Configs\\" + project + "\\Setup.ini";
                File.Copy(iniFile, tagetPath, true);
            }
            catch
            {
                LogHelper.Event_LogShow("同步工程参数文件失败", true, TsLib.LogLevel.Error);
            }
        }

        public static bool CopyProject(string oldproject)
        {
            try
            {
                string dstProject = Param.projectConfigPath + "\\" + project + "\\";
                if (!Directory.Exists(dstProject))
                {
                    Directory.CreateDirectory(dstProject);
                }

                string srcProject = Param.projectConfigPath + "\\" + oldproject + "\\";
                string[] files = Directory.GetFiles(srcProject);
                string[] dirs = Directory.GetDirectories(srcProject);

                foreach (string file in files)
                {
                    string fileName = Path.GetFileNameWithoutExtension(file);
                    string extension = Path.GetExtension(file);

                    if (fileName.Contains("Depth") && fileName.Length > 5)
                    {
                        continue;
                    }

                    if (fileName == oldproject)
                    {
                        fileName = project;
                    }

                    string destFile = Path.Combine(dstProject, fileName + extension);
                    File.Copy(file, destFile, true);
                }

                foreach (string dir in dirs)
                {
                    string destDir = Path.GetFileName(dir);
                    CopyDirectory(dir, dstProject + destDir + "\\");
                }

                IniSysToolWrapper initarget = new IniSysToolWrapper(dstProject + "Setup.ini");
                initarget.IniWriteValue("Config", "project", Param.Project);

                //scriptPath = projectConfigPath + "\\" + project + "\\CustomProcess";

                scriptFile = scriptPath + "\\CustomProcessScript.cs";
            }
            catch
            {
                LogHelper.Event_LogShow("复制工程文件失败", true, TsLib.LogLevel.Error);
                return false;
            }

            return true;
        }

        static void CopyDirectory(string sourceDir, string targetDir)
        {
            if (!Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            string[] files = Directory.GetFiles(sourceDir);
            foreach (string file in files)
            {
                string fileName = Path.GetFileName(file);
                string destFile = Path.Combine(targetDir, fileName);
                File.Copy(file, destFile, true);
            }

            string[] dirs = Directory.GetDirectories(sourceDir);
            foreach (string subdir in dirs)
            {
                string folderName = Path.GetFileName(subdir);
                string destFolder = Path.Combine(targetDir, folderName);
                CopyDirectory(subdir, destFolder);
            }
        }
    }
}