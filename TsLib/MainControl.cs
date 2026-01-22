using CommunityToolkit.Mvvm.Messaging;
using Emgu.CV;
using Emgu.CV.Structure;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using ParamLib;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.OleDb;
using System.Diagnostics;
using System.Drawing;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml.XPath;
using TsLib.DB;
using TsLib.DB.Sqlite.Entitys;
using TsLib.ProcessControl.Process;
using TsLib.Uitils;

namespace TsLib
{
    public delegate bool MainControlMessageBoxResult(string msg);

    public partial class MainControl
    {
        public static MainControl Instance { get; } = new();

        private MainControl() {
            sum = 0;
            for (int j = 0; j < 4; j++)
            {
                sum += SumNum[j];
            }
        }

        string? str_lastLog = null;

        // public List<Calib_Info> ListCalib = new List<Calib_Info>();
        bool b_OpenCam = false;
        public bool b_Init = false;

        volatile bool b_tech_thread_fetch_exit = true;
        volatile bool b_tech_thread_start = false;
        volatile bool b_image_thread_fetch_exit = true;
        volatile bool b_image_thread_start = false;
        volatile bool b_work_thread_fetch_exit = true;
        volatile bool b_work_thread_start = false;
        volatile bool b_monitor_thread_exit = true;

        volatile bool lastTriggerSignal = false;
        volatile bool b_alive_thread_exit = true;
        volatile bool b_alive_thread_start = false;

        bool b_time = false;

        //工作逻辑线程状态信息        
        public ProState prostate;
        volatile bool b_setoff_thread_exit = true;
        public bool b_setoff_start = false;
        bool b_saveDepth = false;
        float[] pointJXB = new float[7];
        bool b_Tech = false;
        bool b_TechWrite = false;
        bool b_tech_thread_exit = true;
        Thread Thread_tech = null;
        public bool b_TechChange = false;

        Thread getTrackThread = null;
        Thread WorkThread = null;
        Thread ImgThread = null;
        Thread MonitorThread = null;

        int i_num = 0;

        public int i_SumNum = 1;//示教点总数
        Rectangle ROIRect = new Rectangle(0, 0, 0, 0);
        public Rectangle PositionBoxRect = new Rectangle(0, 0, 0, 0); //位置框
        public int PositionBoxCameraId = 0;
        public string? xmlPath { get; private set; } = null;

        List<ListPointInfo> ListPoint_Prev = new List<ListPointInfo>();
        List<bool> List_bResult = new List<bool>();//结果保存列表
        List<Limit_Info> List_WorkLimit = new List<Limit_Info>();
        List<Limit_Info> List_PreWorkLimit = new List<Limit_Info>();
        public List<MarkInfo> ListMarkTech = new List<MarkInfo>();//示教时标记位置信息列表
        List<PointInfo> ListPoint = new List<PointInfo>();//导入3维模型XML的点坐标信息
        List<PointInfo> ListPointAgv = new List<PointInfo>();//示教时点求坐标平均的列表
        List<PointInfo> ListTechPoint = new List<PointInfo>();//示教完点坐标信息列表
        List<Struct_img> List_img = new List<Struct_img>();//相机采集图像的列表，列表长度为2，当前处理项和最新图像项

        volatile bool device_offline = false;
        //public static AutoResetEvent monitorEvent = new AutoResetEvent(false);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CallbackDelegate(string event_info, string userdata);

        Thread OffsetThread = null;

        public Thread Thread_Calib = null;
        public volatile bool b_Calib = false;

        int devPointCloudFileIndex = 1; // 来料偏差开始后，保存实时点云图时的文件编号（Depth-X.txt）
        internal int[] roi = new int[6];
        Matrix<float> Mat_offset = new Matrix<float>(4, 4);
        bool[] Offset = new bool[4];
        bool b_Restart = false;
        bool b_offset_result = false;
        int[] State_Result = new int[4];
        int[] Gun_Result = new int[4];

        SyncGroup? syncGroup = null; // 多枪互锁的同步组
        private HashSet<(int, int)> finishedGunTechPairs = new();

        public List<XMLInfo> List_TechXMLInfo = new List<XMLInfo>();    //示教所有XML信息列表
        public ObservableCollection<TechWorkViewModel>? TechWorkCollection = new();

        bool b_Create = false;
        string[] Str_Work = new string[4];
        bool[] b_PreWork = new bool[4];
        public int b_Save = 0;
        Gun_Info Gun_Commu = new Gun_Info();

        Comm comm = new Comm(); // 串口扫码枪
        public BarcodeScannerHelper scannerListener = new BarcodeScannerHelper();//usb扫码枪

        public List<Xiabiao> List_xiaBiao = new List<Xiabiao>();
        List<ResultInfo> List_ResultInfo = new List<ResultInfo>();
        public int[] CurrPost = new int[4];
        public bool[] b_GunState = new bool[4];
        List<NewPoint> List_NewPoint = new List<NewPoint>();
        public List<UpdateInfo> List_Update = new List<UpdateInfo>();
        private readonly object objectUpdate = new object();
        public bool b_Clear = false;
        public bool b_RevMsg = false;
        int[] Pset = new int[4];
        public int i_CurrPost = 0;//当前位置点
        public int gunID = -1;
        bool b_Complete = false;
        public int comboindex = -1;
        /* for projector screen*/
        Matrix<float> Mat_Screen = new Matrix<float>(3, 4);
        string str_point = null;

        public int[] SumNum = new int[4];
        //volatile bool b_Start = false;
        DBCommand? db = new DBCommand();

        DBClient? dbClient;

        bool b_Mode = true;//模式选择，手动模式为false，自动模式为ture

        string timePath = "D:\\time-main.txt";
        FunctionIndex i_FunctionIndex = FunctionIndex.UnKnown;
        //public bool b_FinishMarkNoSave = false;
        public bool b_MarkSave = false;
        public bool b_Mark = false;
        //public bool b_Modify;
        int i_Start = 1;
        int i_End = 1;
        /*for project management*/
        //bool b_Write = true;
        //string str_Name = "";
        public bool b_Change = false;

        public bool b_SetRoi = false;

        //扫码枪模式判断是否重复扫码
        bool isInOffset = true;

        private bool licenseChecked = false;
        public int[] GunResultListNum = new int[4]; //拧紧OK列表框的数目

        // 存储每个电枪已经完成的示教点，用于在无序模式下筛选已经完成的示教点，并调用 initTechInfo 方法更新给算法库
        private readonly Dictionary<int, (double[] tech, List<int> finished)> gunsTechPoints = new();

        //锁枪模式二 距离的基点
        Point3D currentPoint = new Point3D();

        //PlcHZHY instancePlcHZHY;
        //PlcCATL instancePlcCATL; PlcHZW instancePlcHZW;
        public PLCAllenBrandly instanceMesWHTT;
        public PLCOmron instanceMesNJSBD;
        public int[] gunNotinPlaceCount = new int[4]; //定位识别时枪不到位的连续次数，到位后置为0，用来提高到位率
        public int[] gunNotinPlaceCountEx = new int[4]; //定位识别时枪不到位的连续次数，到位后置为0，用来提高到位率

        //电枪[]更改状态才会触发PLCSendAllowedScrew
        bool[] changeVal_NG = new bool[4] { true, true, true, true };
        bool[] changeVal_OK = new bool[4] { true, true, true, true };
        //PlcGFLD instancePlcGFLD;
        public List<string> lisIndex = new List<string>();

        public bool bSetoffFirsted = false; //软件是否第一次执行过拧紧流程
        int sum = 0;
                       
        public List<MarkInfo>? list_markInfo;
        public List<MarkInfo>[] list_markInfoAll = new List<MarkInfo>[4];
        MarkInfo markInfo = new MarkInfo();

        public int GunNotinMax = 0;
        public bool b_SS, b_BS;
        Thread threadSH, threadBH;

        public bool ckllpcEnble = false;
        #region for projector screen
        public void Write_Screen(string filePath, string Text)
        {
            lock (this)
            {
                StreamWriter sw = null;
                try
                {
                    sw = new StreamWriter(filePath, true, System.Text.Encoding.UTF8);
                    sw.WriteLine(Text + "\r\n");
                    sw.Flush();
                    sw.Dispose();
                    sw.Close();
                }
                catch (Exception ex)
                {
                    if (sw != null)
                    {
                        sw.Dispose();
                        sw.Close();
                    }
                }
            }
        }
        public List<string> Read_Txt(string path)
        {
            List<string> str_List = new List<string>();
            using (StreamReader sr = new StreamReader(path, Encoding.Default))
            {
                string line = null;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line != "")
                        str_List.Add(line.Trim());
                }
            }
            return str_List;
        }
        private void Screen_Txt()
        {
            string path_Screen = Param.configPath + "\\Screen.txt";
            if (File.Exists(path_Screen))
            {
                List<string> str_list = Read_Txt(path_Screen);
                string[] str_List = str_list[0].Split(',');
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        float f = Convert.ToSingle(str_List[i * 4 + j]);
                        Mat_Screen[i, j] = f;
                    }
                }
                string s_txt = null;
                for (int i = 0; i < List_xiaBiao.Count; i++)
                {
                    float[] point = new float[3];
                    if (List_xiaBiao[i].index > 0)
                    {
                        if (List_xiaBiao[i].b_Type)
                        {
                            point[0] = (float)List_NewPoint[i].List_NewPreWork[List_xiaBiao[i].index - 1].X;
                            point[1] = (float)List_NewPoint[i].List_NewPreWork[List_xiaBiao[i].index - 1].Y;
                            point[2] = (float)List_NewPoint[i].List_NewPreWork[List_xiaBiao[i].index - 1].Z;
                        }
                        else
                        {
                            point[0] = (float)List_NewPoint[i].List_NewWork[List_xiaBiao[i].index - 1].X;
                            point[1] = (float)List_NewPoint[i].List_NewWork[List_xiaBiao[i].index - 1].Y;
                            point[2] = (float)List_NewPoint[i].List_NewWork[List_xiaBiao[i].index - 1].Z;
                        }
                    }
                    Matrix<float> mat2 = new Matrix<float>(4, 1);
                    mat2[0, 0] = point[0];
                    mat2[1, 0] = point[1];
                    mat2[2, 0] = point[2];
                    mat2[3, 0] = (float)1;
                    Matrix<float> mat3 = Mat_Screen * mat2;
                    float X = mat3[0, 0] / mat3[2, 0];
                    float Y = mat3[1, 0] / mat3[2, 0];
                    if ((X < 3840 && X > 0) && (Y > 0 && Y < 2160))
                    {
                        if (s_txt == null)
                            s_txt = ((int)X).ToString() + "," + ((int)Y).ToString();
                        else
                            s_txt = s_txt + "_" + ((int)X).ToString() + "," + ((int)Y).ToString();
                    }
                    else
                    {
                        LogHelper.Event_LogShow("电枪" + List_xiaBiao[i].Gun_ID.ToString() + "投影坐标超出范围，切换屏幕点ID：" + List_xiaBiao[i].index.ToString());
                    }
                }
                if (str_point != s_txt)
                {
                    str_point = s_txt;
                    string s_path = Param.configPath + "\\Screen\\";
                    if (!Directory.Exists(s_path))
                    {
                        Directory.CreateDirectory(s_path);
                    }
                    DirectoryInfo folder = new DirectoryInfo(s_path);
                    List<string> list_name = new List<string>();
                    foreach (FileInfo nextFile in folder.GetFiles("*.txt"))
                    {
                        list_name.Add(nextFile.Name);
                    }
                    string str = s_path + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "-" + (list_name.Count + 1).ToString() + ".txt";
                    Write_Screen(str, s_txt);

                    LogHelper.Event_LogShow("切换屏幕点,坐标：" + s_txt);
                }
            }
            else
            {
                LogHelper.Event_LogShow("投影仪标定的文件Screen.txt不存在，请检查后在进行投影", IsShowInUi: true);
            }
        }
        private bool showOnMonitor()
        {
            return true;
        }
        #endregion for projector screen

        #region Callback
        public Action<bool, bool>? OnOffSetCallback { get; set; }
        public Action<string?, string?>? UpdateLabelContentAction { get; set; }
        public Action<bool, bool>? OnStartCallback { get; set; }
        public Action<bool>? OnOnlyStartCallback { get; set; }

        public Action UpdateMainPageControlNum { get; set; }
        public Action<bool>? OnMainClearCallback { get; set; }
        public Action<bool, string, string>? OnTechCallback { get; set; }
        public Action<bool, bool, string>? OnDebugCallback { get; set; }
        public Action<bool, bool, string>? OnCalibCallback { get; set; }
        public Action<byte[], byte[], byte[]>? OnDebugImagesCallback { get; set; }
        public Action<byte[], byte[], byte[]>? OnCalibImagesCallback { get; set; }//标定

        public Action<byte[], byte[], byte[]>? OnSetParamLocateImagesCallback { get; set; }
        public Action<byte[], int, int, bool>? OnTeachImagesCallback { get; set; }//示教页面相机图片
        public Action<bool, string, string, string, string, string, string, string, string?, string?, string?, string?>? OnCurrentPostTextChangedCallback { get; set; }

        public Action<List<byte[]>, int, int, int[]>? ImageCallBack { get; set; }
        public Action<string, string, UpdateInfo>? ImageSaveCallBack { get; set; }
        public Action<List<byte[]>, int, int, int[]>? ImageIRCallBack { get; set; }

        public Action<string, int, GunStateViewModel>? OnGunStateCallBack { get; set; }
        public Action<int, int>? OnOnlyGunPositionStateCallBack { get; set; }
        public Action<string, int, GunResultViewModel>? OnGunResultCallBack { get; set; }
        public Action<string, int, TechWorkViewModel>? OnTeachWorkCallBack { get; set; }
        public Action<string>? OnTeachWorkCallBackNG { get; set; }
        public MainControlMessageBoxResult? MessageBoxResult { get; set; }
        public Action<List<MarkInfo>?, string?>? LoadTechMarkInfoAction { get; set; }
        public Action<int, List<MarkInfo>?, int, int, int, string>? LoadMainPageMarkCircleActionSH { get; set; }
        public Action<int, List<MarkInfo>?>? LoadMainPageMarkCircleActionQC { get; set; }
        public Action<int, MarkInfo, string, int, int, int>? AddMainPageMarkInfoAction { get; set; }
        public Action<int, MarkInfo, string, int, int, int>? AddMainPageMarkBaInfoAction { get; set; }
        public Action<string?>? LoadMainPageModelImage { get; set; }
        public Action<Rectangle>? LoadTechRectangleAction { get; set; }
        public Action<string>? OnCreateProjectCallBack { get; set; }
        public Action<string>? OnLoadProjectCallBack { get; set; }
        public Action<string>? OnUpdateProductIDCallBack { get; set; }

        public Action OnOffSetFailedCallback { get; set; }

        public Action? OnCameraOfflineCallback { get; set; }

        public Action<string, bool>? EnableMunuItemByNameCallBack { get; set; }
        public Func<bool> updatetechstart { get; set; }

        public Func<bool> TechMarkMessageboxCallBack { get; set; }

        public Action SecondMenuAction { get; set; }
        public Action? BarcodeScannerStartCallBack { get; set; }
        public Action? BarcodeScannerStopCallBack { get; set; }
        public Action<bool, int, int, int> AddGradientBackground { get; set; }

        public Action<bool> monitorFinish { get; set; }

        public event Action<bool, int, int, float, float, float> DaoWeiEvent;
        public event Action<int, bool> EnableGunEvent;
        public event Action<bool> OffSetEvent;
        public event Action TightenFinishEvent;
        public event Action<string> IDChangedEvent;
        public event Action<UpdateInfo> OKResultEvent;
        public event Action<UpdateInfo> NGResultEvent;
        #endregion

        private bool b_StartBtnEnable = true;

        #region assistant function

        public void Write_Txt(string filePath, string Text)
        {

            LogHelper.Event_LogShow(Text, true);

            //lock (this)
            //{
            //    StreamWriter sw = null;
            //    try
            //    {
            //        string[] str_A = filePath.Split('\\');
            //        string str = "";
            //        if (str_A.Length > 1)
            //        {
            //            for (int i = 0; i < str_A.Length - 1; i++)
            //            {
            //                str = str + str_A[i] + "\\";
            //            }
            //            if (Directory.Exists(str))
            //            {
            //                sw = new StreamWriter(filePath, true, System.Text.Encoding.UTF8);
            //                sw.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss:fff") + "：" + Text + "\r\n");
            //                sw.Flush();
            //                sw.Dispose();
            //                sw.Close();
            //            }
            //        }
            //    }
            //    catch (Exception ex)
            //    {
            //        if (sw != null)
            //        {
            //            sw.Dispose();
            //            sw.Close();
            //        }
            //    }
            //}
        }
        private void SelectInfo(int gunID)
        {
            try
            {
                for (int i = 0; i < List_xiaBiao.Count; i++)
                {
                    if (List_xiaBiao[i].Gun_ID != gunID || !List_xiaBiao[i].b_Change)
                    {
                        continue;
                    }

                    int techindex = -1;
                    for (int n = 0; n < List_TechXMLInfo.Count(); n++)
                    {
                        if (List_TechXMLInfo[n].GunID == List_xiaBiao[i].Gun_ID)
                        {
                            techindex = n;
                        }
                    }

                    if (List_xiaBiao[i].index == 0)
                    {
                        CurrPost[List_xiaBiao[i].Gun_ID] = 1;
                    }
                    else if (CurrPost[List_xiaBiao[i].Gun_ID] < SumNum[List_xiaBiao[i].Gun_ID] && CurrPost[List_xiaBiao[i].Gun_ID] > 0)
                    {
                        CurrPost[List_xiaBiao[i].Gun_ID]++;
                    }
                    // 当前枪已经完成了所有示教点，恢复初始状态
                    else if (CurrPost[List_xiaBiao[i].Gun_ID] == SumNum[List_xiaBiao[i].Gun_ID])
                    {
                        LogHelper.Event_LogShow($"电枪 {List_xiaBiao[i].Gun_ID} 当前位置：{CurrPost[List_xiaBiao[i].Gun_ID]} 总数：{SumNum[List_xiaBiao[i].Gun_ID]}");

                        if (b_PreWork[List_xiaBiao[i].Gun_ID])
                        {
                            b_PreWork[List_xiaBiao[i].Gun_ID] = false;
                            LoadModelPic();
                            Str_Work[List_xiaBiao[i].Gun_ID] = "拧紧";
                            SumNum[List_xiaBiao[i].Gun_ID] = List_TechXMLInfo[techindex].SumNum;
                            //if (List_Show.Count > 0)
                            //    List_Show.Clear();
                        }
                        else
                        {
                            Offset[List_xiaBiao[i].Gun_ID] = true;

                            LogHelper.Event_LogShow($"电枪 {List_xiaBiao[i].Gun_ID} 当前i：{i} 来料状态：true");

                            if (List_TechXMLInfo[techindex].Pre_SumNum > 0)
                            {
                                b_PreWork[List_xiaBiao[i].Gun_ID] = true;
                                LoadModelPic();
                                Str_Work[List_xiaBiao[i].Gun_ID] = "预拧";
                                SumNum[List_xiaBiao[i].Gun_ID] = List_TechXMLInfo[techindex].Pre_SumNum;
                            }
                        }


                        CurrPost[List_xiaBiao[i].Gun_ID] = 1;
                    }

                    bool b_isOffset = true;
                    for (int n = 0; n < List_TechXMLInfo.Count; n++)
                    {
                        if (!Offset[List_TechXMLInfo[n].GunID])
                        {
                            b_isOffset = false;
                            break;
                        }
                    }

                    if (b_isOffset)
                    {
                        prostate = ProState.Offset;
                        LogHelper.Event_LogShow("SelectInfo：prostate = ProState.Offset");
                    }
                    else
                    {
                        prostate = ProState.Run;
                        LogHelper.Event_LogShow("SelectInfo：prostate = ProState.Run");
                    }

                    int i_pSet = -1;
                    if (b_PreWork[List_xiaBiao[i].Gun_ID])
                    {
                        if (List_TechXMLInfo[techindex].Pre_SumNum > 0)
                        {
                            i_pSet = List_TechXMLInfo[techindex].Info_PreWork[CurrPost[List_xiaBiao[i].Gun_ID] - 1].p_set;
                        }
                        else
                        {
                            LogHelper.ShowRXMsg($"电枪{List_xiaBiao[i].Gun_ID + 1}无预拧数据");
                        }
                    }
                    else
                    {
                        if (List_TechXMLInfo[techindex].SumNum > 0)
                        {
                            i_pSet = List_TechXMLInfo[techindex].Info_Work[CurrPost[List_xiaBiao[i].Gun_ID] - 1].p_set;
                        }
                        else
                        {
                            LogHelper.ShowRXMsg($"电枪{List_xiaBiao[i].Gun_ID + 1}无拧紧数据");
                        }
                    }
                    //if(GunStateCollection != null && i < GunStateCollection.Count)
                    //{
                    //    GunStateCollection[i].SumContent = SumNum[List_xiaBiao[i].Gun_ID].ToString();
                    //    GunStateCollection[i].WorkContent = Str_Work[List_xiaBiao[i].Gun_ID].ToString();
                    //    GunStateCollection[i].NumContent = CurrPost[List_xiaBiao[i].Gun_ID].ToString();
                    //}

                    GunStateViewModel gunStateViewModel = new(i.ToString()) { SumContent = SumNum[List_xiaBiao[i].Gun_ID].ToString(), WorkContent = Str_Work[List_xiaBiao[i].Gun_ID].ToString(), NumContent = CurrPost[List_xiaBiao[i].Gun_ID].ToString() };

                    OnGunStateCallBack?.Invoke("modify", i, gunStateViewModel);

                    LogHelper.Event_LogShow($"电枪{List_xiaBiao[i].Gun_ID} 当前ID：{CurrPost[List_xiaBiao[i].Gun_ID]} 状态：{Str_Work[List_xiaBiao[i].Gun_ID]}");

                    if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                    {
                        if (i_pSet >= 0)
                        {
                            if (GlobalData.publicData.Pset_current != i_pSet)
                            {
                                if (!Param.GunList[List_xiaBiao[i].Gun_ID].b_Com)
                                {
                                    Param.GunCommList[List_xiaBiao[i].Gun_ID].SetPset(i_pSet.ToString());
                                }

                                LogHelper.Event_LogShow($"电枪{List_xiaBiao[i].Gun_ID} 切换电枪程序:{i_pSet}");
                            }

                            Pset[List_xiaBiao[i].Gun_ID] = i_pSet;
                            // if (GunStateCollection != null && i < GunStateCollection.Count)
                            //   GunStateCollection[i].ModelContent = i_pSet.ToString();

                            GunStateViewModel gsv = new(i.ToString()) { ModelContent = i_pSet.ToString() };
                            OnGunStateCallBack?.Invoke("modify", i, gsv);
                        }
                    }

                    Xiabiao xiab = new Xiabiao();
                    xiab.Gun_ID = List_xiaBiao[i].Gun_ID;
                    xiab.index = CurrPost[List_xiaBiao[i].Gun_ID];
                    xiab.b_Type = b_PreWork[List_xiaBiao[i].Gun_ID];

                    if (Offset[List_xiaBiao[i].Gun_ID] && !b_setoff_start) //lwb 需要加上不在setoffset的条件
                    {
                        xiab.b_Change = false;
                    }
                    else
                    {
                        xiab.b_Change = true;
                    }

                    List_xiaBiao[i] = xiab;

                    if (Param.IsProjector)
                        Screen_Txt();
                }
            }
            catch (Exception ee)
            {
                LogHelper.Event_LogShow("---------------SelectInfo出现异常：" + ee.ToString());
            }
        }

        public static bool JudgeDistance(Point3D pointf, ResultInfo resultinfo, double offset)
        {
            double x = 0, y = 0, z = 0;

            x = pointf.X;
            y = pointf.Y;
            z = pointf.Z;

            double d = Math.Sqrt((x - resultinfo.X) * (x - resultinfo.X) + (y - resultinfo.Y) * (y - resultinfo.Y) + (z - resultinfo.Z) * (z - resultinfo.Z));

            if (d > offset)
            {
                return true;
            }

            return false;
        }

        public static bool JudgeDistance2(Point3D pointIn, Point3D pointOut, double offset)
        {
            double x = 0, y = 0, z = 0;

            x = pointIn.X;
            y = pointIn.Y;
            z = pointIn.Z;

            double d = Math.Sqrt((x - pointOut.X) * (x - pointOut.X) + (y - pointOut.Y) * (y - pointOut.Y) + (z - pointOut.Z) * (z - pointOut.Z));

            if (d > offset)
            {
                return true;
            }

            return false;
        }

        public ResultInfo JudgeStandard(Point3D pointf, ResultInfo resultinfo, double offset)
        {
            try
            {
                double x = 0, y = 0, z = 0;
                bool b_X = false;
                bool b_Y = false;
                bool b_Z = false;

                int calibIndex = -1;
                int offset_Value = 1;

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    if (resultinfo.Gun_ID == List_TechXMLInfo[i].GunID)
                    {
                        if (b_PreWork[resultinfo.Gun_ID])
                        {
                            calibIndex = List_TechXMLInfo[i].Info_PreWork[resultinfo.xiab.index - 1].Calib_ID;
                            offset_Value = List_TechXMLInfo[i].Info_PreWork[resultinfo.xiab.index - 1].OffSet;
                            GunNotinMax = List_TechXMLInfo[i].Info_PreWork[resultinfo.xiab.index - 1].GunNotinMax;
                        }
                        else
                        {
                            calibIndex = List_TechXMLInfo[i].Info_Work[resultinfo.xiab.index - 1].Calib_ID;
                            offset_Value = List_TechXMLInfo[i].Info_Work[resultinfo.xiab.index - 1].OffSet;
                            GunNotinMax = List_TechXMLInfo[i].Info_Work[resultinfo.xiab.index - 1].GunNotinMax;
                        }
                    }
                }

                if (calibIndex >= 0)
                {
                    //Limit limit = ListCalib[calibIndex].limit;
                    Limit limit = Param.CalibList[calibIndex].limit;
                    string str_temp = limit.ToString();
                    string[] str_l = str_temp.Split('_');
                    string str_b = str_l[1];
                    char[] c_b = str_b.ToCharArray();
                    for (int i = 0; i < c_b.Length; i++)
                    {
                        if (c_b[i] == 'X')
                        {
                            b_X = true;
                        }
                        else if (c_b[i] == 'Y')
                        {
                            b_Y = true;
                        }
                        else if (c_b[i] == 'Z')
                        {
                            b_Z = true;
                        }
                    }
                }

                x = b_X ? (double)pointf.X : resultinfo.X;
                y = b_Y ? (double)pointf.Y : resultinfo.Y;
                z = b_Z ? (double)pointf.Z : resultinfo.Z;

                double d = resultinfo.offset;
                string str = $"电枪：{resultinfo.Gun_ID}, 第{resultinfo.xiab.index}点识别结果：{resultinfo.result}, 识别误差为：{resultinfo.offset:0.0000}, 识别坐标：({resultinfo.X:0.00}, {resultinfo.Y:0.00}, {resultinfo.Z:0.00}, {resultinfo.Angel:0.00}), 示教坐标：({pointf.X:0.00}, {pointf.Y:0.00}, {pointf.Z:0.00}), 运行状态：{Str_Work[resultinfo.Gun_ID]}";

                LogHelper.Event_LogShow(str, IsShowInUi: true);

                for (int i = 0; i < ListPoint_Prev.Count; i++)
                {
                    if (resultinfo.Gun_ID == ListPoint_Prev[i].GunID)
                    {
                        if (ListPoint_Prev[i].listpoint.Count < 6)
                        {
                            ListPoint_Prev[i].listpoint.Add(resultinfo);
                        }
                        else
                        {
                            ListPoint_Prev[i].listpoint.RemoveAt(0);
                            ListPoint_Prev[i].listpoint.Add(resultinfo);
                        }

                        if (ListPoint_Prev[i].listpoint.Count == 6)
                        {
                            int i_count0 = 0;
                            int i_count1 = 0;

                            for (int n = 0; n < ListPoint_Prev[i].listpoint.Count; n++)
                            {
                                if (ListPoint_Prev[i].listpoint[n].xiab.index == List_xiaBiao[i].index)
                                {
                                    if (ListPoint_Prev[i].listpoint[n].X == 0 && ListPoint_Prev[i].listpoint[n].Y == 0 && ListPoint_Prev[i].listpoint[n].Z == 0)
                                    {
                                        i_count0++;
                                    }
                                    if (ListPoint_Prev[i].listpoint[n].result == 1)
                                    {
                                        i_count1++;
                                    }
                                }
                            }

                            if (resultinfo.result == 1)
                            {

                            }
                            else if (resultinfo.result == -1)
                            {
                                if (resultinfo.X == 0 && resultinfo.Y == 0 && resultinfo.Z == 0)
                                {
                                    if (i_count1 >= 3 && i_count0 <= 3)
                                    {
                                        LogHelper.Event_LogShow("主界面：电枪：" + List_xiaBiao[i].Gun_ID.ToString() + "  第" + List_xiaBiao[i].index.ToString() + "点结果逻辑置为1------注意");

                                        resultinfo.result = 1;
                                        for (int n = 4; n >= 0; n--)
                                        {
                                            if (ListPoint_Prev[i].listpoint[n].X != 0 && ListPoint_Prev[i].listpoint[n].Y != 0 && ListPoint_Prev[i].listpoint[n].Z != 0)
                                            {
                                                resultinfo.X = ListPoint_Prev[i].listpoint[n].X;
                                                resultinfo.Y = ListPoint_Prev[i].listpoint[n].Y;
                                                resultinfo.Z = ListPoint_Prev[i].listpoint[n].Z;
                                                break;
                                            }
                                        }
                                    }
                                }
                                if (d < offset_Value * 1.5)
                                {
                                    if (i_count1 >= 5)
                                    {
                                        LogHelper.Event_LogShow("主界面：电枪：" + List_xiaBiao[i].Gun_ID.ToString() + "  第" + List_xiaBiao[i].index.ToString() + "点结果逻辑置为1------注意");

                                        resultinfo.result = 1;
                                    }
                                }
                            }
                        }
                    }

                }
                if (offset_Value == 0) //一定到位
                {
                    resultinfo.result = 1;
                }
                else if (offset_Value == 1000) //一定到位
                {
                    if (resultinfo.X == 0 && resultinfo.Y == 0 && resultinfo.Z == 0)
                    {
                        resultinfo.result = 1;
                    }
                    else
                    {
                        resultinfo.result = -1;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), logLevel: LogLevel.Error);
            }
            return resultinfo;
        }

        public static List<byte[]> SplitList(byte[] superbyte, int size)
        {
            List<byte[]> result = new List<byte[]>();
            int length = superbyte.Length;
            int count = length / size;
            int r = length % size;

            for (int i = 0; i < count; i++)
            {
                byte[] newbyte = new byte[size];
                Array.Copy(superbyte, size * i, newbyte, 0, size);
                result.Add(newbyte);
            }
            return result;
        }

        public bool CreateLogFile(string filePath)
        {
            if (!Directory.Exists(filePath))
            {
                try
                {
                    Directory.CreateDirectory(filePath);
                    return true;
                }
                catch (Exception ex)
                {
                    ex.ToString();
                    return false;
                }
            }
            return true;
        }
        public void Event_Callback_From_Camera(string event_info, string userdata)
        {
            LogHelper.Event_LogShow("相机连接中断！", IsShowInUi: true, LogLevel.Error);

            if (!device_offline)
            {
                device_offline = true;
                preoffline = true;

                OnCameraOfflineCallback?.Invoke();
                monitorInSetParamCallBack?.Invoke();

                //monitorEvent.Set();
                AutoResetEventClass.SetEvent();
            }
        }
        private void initCalib()
        {
           // instanceMesNJSBD = new PLCOmron();
            //相机SN合法性
            if (!IsCameraSN())
            {
                return;
            }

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
        private void DeleteTxt()
        {
            string s_path = Param.configPath + "\\Screen\\";

            if (Directory.Exists(s_path))
            {
                DirectoryInfo folder = new DirectoryInfo(s_path);
                List<string> list_name = new List<string>();
                foreach (FileInfo nextFile in folder.GetFiles("*.txt"))
                {
                    list_name.Add(nextFile.Name);
                }
                if (list_name.Count > 0)
                {
                    for (int i = 0; i < list_name.Count; i++)
                    {
                        File.Delete(s_path + list_name[i]);
                    }
                }
            }
        }
        internal void LoadModelPic()
        {
            string modelFile = Param.Str_Path + "\\Model.jpg";

            if (File.Exists(modelFile))
            {
                try
                {
                    LoadMainPageMarkCircleActionQC?.Invoke(0, null);
                    LoadMainPageModelImage?.Invoke(modelFile);
                    if (List_TechXMLInfo.Count > 0)
                    {
                        for (int i = 0; i < List_TechXMLInfo.Count; i++)
                        {
                            if (b_PreWork[List_TechXMLInfo[i].GunID])
                            {
                                if (List_TechXMLInfo[i].ListMark_PreWork.Count > 0)
                                {
                                    for (int n = 0; n < List_TechXMLInfo[i].ListMark_PreWork.Count; n++)
                                    {
                                        AddMainPageMarkBaInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_PreWork[n], (n + 1).ToString(), List_TechXMLInfo[i].ListMark_PreWork[n].Radius, 0, List_TechXMLInfo[i].ListMark_PreWork[n].Radius);
                                        AddMainPageMarkInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_PreWork[n], (n + 1).ToString(), List_TechXMLInfo[i].ListMark_PreWork[n].Radius, List_TechXMLInfo[i].GunID, 2);
                                    }
                                }
                            }
                            else
                            {
                                if (List_TechXMLInfo[i].ListMark_Work.Count > 0)
                                {
                                    for (int n = 0; n < List_TechXMLInfo[i].ListMark_Work.Count; n++)
                                    {
                                        AddMainPageMarkBaInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_Work[n], (n + 1).ToString(), List_TechXMLInfo[i].ListMark_Work[n].Radius, 0, List_TechXMLInfo[i].ListMark_Work[n].Radius);
                                        AddMainPageMarkInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_Work[n], (n + 1).ToString(), List_TechXMLInfo[i].ListMark_Work[n].Radius, List_TechXMLInfo[i].GunID, 2);
                                    }
                                }
                            }
                        }

                    }
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("主界面：加载模板示意图失败：" + ex.Message);
                }
            }
            else
            {
                LogHelper.Event_LogShow("示教时，模板图未选择，图像为NULL", true, LogLevel.Error);
            }
        }
        public bool LoadData()
        {
            i_SumNum = 1;
            ROIRect = new Rectangle(0, 0, 0, 0);

            if (Param.Project == "")
            {
                LogHelper.Event_LogShow("主界面：工程目录路径不存在;");
                LogHelper.ShowRXMsg("工程目录路径不存在;");
                return false;
            }

            xmlPath = Param.Str_Path + "\\" + Param.Project + ".xml";
            bool b_is = LoadXMLData(xmlPath);
            if (!b_is)
            {
                return b_is;
            }

            syncGroup = new(XDocument.Load(xmlPath).Root); // 在加载项目后重新读取同步组信息
            finishedGunTechPairs.Clear();

            //lbSum0.Text = i_SumNum.ToString();

            if (ROIRect.Height == 0 && ROIRect.Width == 0)
            {
                roi[0] = 0;
                roi[1] = 1280;
                roi[2] = 0;
                roi[3] = 960;
            }
            else
            {
                roi[0] = ROIRect.X;
                roi[1] = ROIRect.X + ROIRect.Width;
                roi[2] = ROIRect.Y;
                roi[3] = ROIRect.Y + ROIRect.Height;
            }
            roi[4] = (int)(Param.deviation.MinHeight * 1000);
            roi[5] = (int)(Param.deviation.MaxHeight * 1000);

            LogHelper.Event_LogShow("主界面：加载" + Param.Project + "模板图及对应的Mark信息", true);

            if (File.Exists(Param.Str_Path + "\\" + Param.Project + "-Temp.xml"))
            {
                File.Delete(Param.Str_Path + "\\" + Param.Project + "-Temp.xml");
            }

            return true;
        }

        private static List<XMLInfo> ReadXml()
        {
#pragma warning disable CS8602
            var listTeachInfo = new List<XMLInfo>();
            try
            {
                string xmlPath = Param.ProjectXmlFilePath;
                var doc = XDocument.Load(xmlPath);
                var project = doc.Root;

                foreach (var gun in project.Elements("Gun"))
                {
                    var xmlInfo = new XMLInfo
                    {
                        GunID = int.Parse(gun.Attribute("ID").Value),
                        Info_Work = new(),
                        Info_PreWork = new(),
                        ListMark_Work = new(),
                        ListMark_PreWork = new()
                    };
                    // Work
                    var work = gun.Elements("Tech").First(x => x.Attribute("Type").Value == "Work");
                    xmlInfo.SumNum = int.Parse(work.Element("Sum").Attribute("Num").Value);
                    foreach (var pt in work.Elements("NO.").OrderBy(x => int.Parse(x.Attribute("ID").Value)))
                    {
                        xmlInfo.Info_Work.Add(Tech_Info.Parse(pt));
                        xmlInfo.ListMark_Work.Add(MarkInfo.Parse(pt));
                    }
                    // PreWork
                    var prework = gun.Elements("Tech").FirstOrDefault(x => x.Attribute("Type").Value == "Pre-Work");
                    if (Param.IsPreWorkModeActive && prework != null)
                    {
                        xmlInfo.Pre_SumNum = int.Parse(prework.Element("Sum").Attribute("Num").Value);
                        foreach (var pt in prework.Elements("NO.").OrderBy(x => int.Parse(x.Attribute("ID").Value)))
                        {
                            xmlInfo.Info_PreWork.Add(Tech_Info.Parse(pt));
                            xmlInfo.ListMark_PreWork.Add(MarkInfo.Parse(pt));
                        }
                    }

                    listTeachInfo.Add(xmlInfo);
                }
#pragma warning restore CS8602
            }
            catch (Exception ex)
            {
                LogHelper.ShowRXMsg(ex.ToString(), LogLevel.Error);
            }

            return listTeachInfo;
        }

        public bool LoadXMLData(string? xmlPath = null)
        {
#pragma warning disable CS8602
            if (string.IsNullOrEmpty(xmlPath))
                xmlPath = Param.ProjectXmlFilePath;

            List_TechXMLInfo = new List<XMLInfo>();
            try
            {
                if (!File.Exists(xmlPath))
                {
                    LogHelper.ShowRXMsg("无模板对应的文件以及XML信息，请重新创建；");
                    b_Create = true;
                    return false;
                }

                var doc = XDocument.Load(xmlPath);
                var project = doc.Root;

                // NOTE: Project 节点下不仅有 Gun，还有 ROI 等，所以不能仅根据有没有子节点来判断是否未示教，但之前的逻辑是如此
                if (project == null || !project.Elements().Any())
                {
                    LogHelper.Event_LogShow("模板对应的XML信息数据为空，请先进行示教；", true, LogLevel.Warn);
                    b_Create = true;
                    return false;
                }

                // ROI
                var roi = project.Element("ROI");
                if (roi != null)
                {
                    ROIRect.X = Convert.ToInt32(roi.Element("X").Value);
                    ROIRect.Y = Convert.ToInt32(roi.Element("Y").Value);
                    ROIRect.Width = Convert.ToInt32(roi.Element("Width").Value);
                    ROIRect.Height = Convert.ToInt32(roi.Element("Height").Value);
                    LoadTechRectangleAction?.Invoke(ROIRect);
                }

                //位置框
                var positionBox = project.Element("PositonBox");
                if (positionBox != null)
                {
                    PositionBoxRect.X = Convert.ToInt32(positionBox.Element("X").Value);
                    PositionBoxRect.Y = Convert.ToInt32(positionBox.Element("Y").Value);
                    PositionBoxRect.Width = Convert.ToInt32(positionBox.Element("Width").Value);
                    PositionBoxRect.Height = Convert.ToInt32(positionBox.Element("Height").Value);
                    PositionBoxCameraId = Convert.ToInt32(positionBox.Element("id").Value);
                }

                // Gun
                foreach (var gun in project.Elements("Gun"))
                {
                    var xmlInfo = new XMLInfo
                    {
                        GunID = Convert.ToInt32(gun.Attribute("ID").Value),
                        Info_Work = new(),
                        Info_PreWork = new(),
                        ListMark_Work = new(),
                        ListMark_PreWork = new()
                    };
                    // Work
                    var work = gun.Elements("Tech").First(x => x.Attribute("Type").Value == "Work");
                    xmlInfo.SumNum = Convert.ToInt32(work.Element("Sum").Attribute("Num").Value);
                    foreach (var pt in work.Elements("NO.").OrderBy(x => Convert.ToInt32(x.Attribute("ID").Value)))
                    {
                        var techInfo = Tech_Info.Parse(pt);
                        var markInfo = MarkInfo.Parse(pt);
                        xmlInfo.Info_Work.Add(techInfo);
                        xmlInfo.ListMark_Work.Add(markInfo);
                    }
                    // 检查是否有未示教的点
                    for (int i = 0; i < xmlInfo.Info_Work.Count; i++)
                    {
                        if (xmlInfo.Info_Work[i].Index != i + 1)
                        {
                            Param.OnShowMessageBoxCallBack?.Invoke($"第{i + 1}点螺丝未进行示教，请重新示教后再进行操作；");
                            return false;
                        }
                    }
                    // PreWork
                    var prework = gun.Elements("Tech").FirstOrDefault(x => x.Attribute("Type").Value == "Pre-Work");
                    if (Param.IsPreWorkModeActive && prework != null)
                    {
                        xmlInfo.Pre_SumNum = Convert.ToInt32(prework.Element("Sum").Attribute("Num").Value);
                        foreach (var pt in prework.Elements("NO.").OrderBy(x => Convert.ToInt32(x.Attribute("ID").Value)))
                        {
                            var techInfo = Tech_Info.Parse(pt);
                            var markInfo = MarkInfo.Parse(pt);
                            xmlInfo.Info_PreWork.Add(techInfo);
                            xmlInfo.ListMark_PreWork.Add(markInfo);
                        }
                    }
                    /* 
                     * 检查 SumNum 与实际螺丝数量是否一致：
                     *   - 如果 SumNum 超过实际螺丝数量，则报错；
                     *   - 如果小于，则删除多余的示教点
                     * 这样的情况发生的原因可能是，在示教时刻意跳过了某个点，导致这里存储的示教点的 ID 不连续
                     * 但是界面上已经杜绝了这样操作的可能性，基本只能通过手动修改 XML 文件来实现
                     */
                    if (xmlInfo.SumNum > xmlInfo.Info_Work.Count)
                    {
                        Param.OnShowMessageBoxCallBack?.Invoke($"螺丝数量与示教点数量不一致，请重新示教后再进行操作；");
                        return false;
                    }
                    else if (xmlInfo.SumNum < xmlInfo.Info_Work.Count)
                    {
                        xmlInfo.Info_Work.RemoveRange(xmlInfo.SumNum, xmlInfo.Info_Work.Count - xmlInfo.SumNum);
                        xmlInfo.ListMark_Work.RemoveRange(xmlInfo.SumNum, xmlInfo.ListMark_Work.Count - xmlInfo.SumNum);
                    }

                    List_TechXMLInfo.Add(xmlInfo);
                }

                for (int i = 0; i < 4; i++)
                {
                    Str_Work[i] = null;
                    b_PreWork[i] = false;
                }

                //initCalib();
                clearTechInfo();

                gunsTechPoints.Clear();

                if (List_TechXMLInfo.Count <= 0)
                {
                    b_Create = true;
                    return true;
                }

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    LogHelper.Event_LogShow("主界面：显示隐藏tabPage" + List_TechXMLInfo[i].GunID);

                    int num = List_TechXMLInfo[i].SumNum;
                    if (List_TechXMLInfo[i].Info_PreWork.Count > 0 && Param.IsPreWorkModeActive)
                    {
                        Str_Work[List_TechXMLInfo[i].GunID] = "预拧";
                        b_PreWork[List_TechXMLInfo[i].GunID] = true;
                        SumNum[List_TechXMLInfo[i].GunID] = List_TechXMLInfo[i].Pre_SumNum;
                        num += List_TechXMLInfo[i].Pre_SumNum;
                    }
                    else
                    {
                        Str_Work[List_TechXMLInfo[i].GunID] = "拧紧";
                        b_PreWork[List_TechXMLInfo[i].GunID] = false;
                        SumNum[List_TechXMLInfo[i].GunID] = List_TechXMLInfo[i].SumNum;
                    }

                    LogHelper.Event_LogShow("主界面：设置tabPage" + List_TechXMLInfo[i].GunID + "的控件显示信息");

                    int techInfoSize = 13;
                    double[] d_tech = GetTechDataForInitTechInfo(i, num, techInfoSize);

                    initTechInfo(d_tech, d_tech.Length, List_TechXMLInfo[i].GunID);
                    gunsTechPoints[List_TechXMLInfo[i].GunID] = (d_tech, new());

                    LogHelper.Event_LogShow("主界面：发送电枪" + List_TechXMLInfo[i].GunID + "的示教信息");
                }

                LoadModelPic();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("主界面：加载XML信息报错" + ex.ToString());
            }
            return true;
#pragma warning restore CS8602
        }

        /// <summary>
        /// 获取用于调用 <see cref="initTechInfo(double[], int, int)"/> 方法的示教数据
        /// </summary>
        /// <param name="i">电枪序号</param>
        /// <param name="num">示教点数量（预拧+正常）</param>
        /// <param name="techInfoSize">常数 12</param>
        /// <returns></returns>
        private double[] GetTechDataForInitTechInfo(int i, int num, int techInfoSize)
        {
            double[] d_tech = new double[num * techInfoSize];
            if (List_TechXMLInfo[i].Info_PreWork.Count > 0)
            {
                for (int n = 0; n < List_TechXMLInfo[i].Pre_SumNum; n++)
                {
                    d_tech[n * techInfoSize] = List_TechXMLInfo[i].Info_PreWork[n].i_type;
                    d_tech[n * techInfoSize + 1] = List_TechXMLInfo[i].Info_PreWork[n].Calib_ID;
                    d_tech[n * techInfoSize + 2] = List_TechXMLInfo[i].Info_PreWork[n].camID;
                    d_tech[n * techInfoSize + 3] = List_TechXMLInfo[i].Info_PreWork[n].X;
                    d_tech[n * techInfoSize + 4] = List_TechXMLInfo[i].Info_PreWork[n].Y;
                    d_tech[n * techInfoSize + 5] = List_TechXMLInfo[i].Info_PreWork[n].Z;
                    d_tech[n * techInfoSize + 6] = List_TechXMLInfo[i].Info_PreWork[n].CamX;
                    d_tech[n * techInfoSize + 7] = List_TechXMLInfo[i].Info_PreWork[n].CamY;
                    d_tech[n * techInfoSize + 8] = List_TechXMLInfo[i].Info_PreWork[n].CamZ;
                    d_tech[n * techInfoSize + 9] = List_TechXMLInfo[i].Info_PreWork[n].OffsetAngel;
                    d_tech[n * techInfoSize + 10] = List_TechXMLInfo[i].Info_PreWork[n].OffSet;
                    d_tech[n * techInfoSize + 11] = List_TechXMLInfo[i].Info_PreWork[n].poseID;
                    d_tech[n * techInfoSize + 12] = List_TechXMLInfo[i].Info_PreWork[n].BoardHeight;
                }
            }

            if (List_TechXMLInfo[i].Info_Work.Count > 0)
            {
                int num_temp = List_TechXMLInfo[i].Pre_SumNum;
                for (int n = 0; n < List_TechXMLInfo[i].SumNum; n++)
                {
                    d_tech[(num_temp + n) * techInfoSize] = List_TechXMLInfo[i].Info_Work[n].i_type;
                    d_tech[(num_temp + n) * techInfoSize + 1] = List_TechXMLInfo[i].Info_Work[n].Calib_ID;
                    d_tech[(num_temp + n) * techInfoSize + 2] = List_TechXMLInfo[i].Info_Work[n].camID;
                    d_tech[(num_temp + n) * techInfoSize + 3] = List_TechXMLInfo[i].Info_Work[n].X;
                    d_tech[(num_temp + n) * techInfoSize + 4] = List_TechXMLInfo[i].Info_Work[n].Y;
                    d_tech[(num_temp + n) * techInfoSize + 5] = List_TechXMLInfo[i].Info_Work[n].Z;
                    d_tech[(num_temp + n) * techInfoSize + 6] = List_TechXMLInfo[i].Info_Work[n].CamX;
                    d_tech[(num_temp + n) * techInfoSize + 7] = List_TechXMLInfo[i].Info_Work[n].CamY;
                    d_tech[(num_temp + n) * techInfoSize + 8] = List_TechXMLInfo[i].Info_Work[n].CamZ;
                    d_tech[(num_temp + n) * techInfoSize + 9] = List_TechXMLInfo[i].Info_Work[n].OffsetAngel;
                    d_tech[(num_temp + n) * techInfoSize + 10] = List_TechXMLInfo[i].Info_Work[n].OffSet;
                    d_tech[(num_temp + n) * techInfoSize + 11] = List_TechXMLInfo[i].Info_Work[n].poseID;
                    d_tech[(num_temp + n) * techInfoSize + 12] = List_TechXMLInfo[i].Info_Work[n].BoardHeight;
                }
            }

            return d_tech;
        }

        /// <summary>
        /// 确保当前项目的XML文件存在，且包含Project根节点
        /// </summary>
        private bool EnsureXmlExists(string path)
        {
            if (File.Exists(path))
            {
                var project = XDocument.Load(path).Root;

                if (project == null || project.Name != "Project")
                    LogHelper.ShowRXMsg("读取示教XML数据失败，请重新示教");

                return true;
            }
            else
            {
                var doc = new XDocument(new XDeclaration("1.0", "utf-8", null));
                doc.Add(new XElement("Project"));
                doc.Save(path);

                LogHelper.ShowRXMsg("示教数据文件不存在，请先进行示教操作");

                return true;
            }
        }

        private bool Readini_Excel()
        {
            List_WorkLimit.Clear();
            List_PreWorkLimit.Clear();
            IniSysToolWrapper ini_S = new IniSysToolWrapper(Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\Standard.ini");//ini配置文件路劲
            string Str_Path = ini_S.IniReadValue("Config", "Path");
            if (Str_Path == null)
                return false;
            string Str_Table = ini_S.IniReadValue("Config", "Table");
            string Str_Sheet = ini_S.IniReadValue("Config", "Sheet");
            string Str_Sheet_2 = ini_S.IniReadValue("Config", "Sheet_2");
            string Str_SN = ini_S.IniReadValue("Config", "SN");
            string Str_MinTorque = ini_S.IniReadValue("Config", "MinTorque");
            string Str_MaxTorque = ini_S.IniReadValue("Config", "MaxTorque");
            string Str_MinAngle = ini_S.IniReadValue("Config", "MinAngle");
            string Str_MaxAngle = ini_S.IniReadValue("Config", "MaxAngle");
            string path = Str_Path + Str_Table;
            string fileSuffix = System.IO.Path.GetExtension(path);
            if (string.IsNullOrEmpty(fileSuffix))
                return false;
            using (DataSet ds = new DataSet())
            {
                //判断Excel文件是2003版本还是2007版本
                string connString = "";
                if (fileSuffix == ".xls")
                    connString = "Provider=Microsoft.Jet.OLEDB.4.0;" + "Data Source=" + path + ";" + ";Extended Properties=\"Excel 8.0;HDR=YES;IMEX=1\"";
                else
                    connString = "Provider=Microsoft.ACE.OLEDB.12.0;" + "Data Source=" + path + ";" + ";Extended Properties=\"Excel 12.0;HDR=YES;IMEX=1\"";

                //读取文件
                string sql_select = " SELECT * FROM [" + Str_Sheet + "$]";
                using (OleDbConnection conn = new OleDbConnection(connString))
                {
                    conn.Open();
                    using (OleDbDataAdapter cmd = new OleDbDataAdapter(sql_select, conn))
                    {
                        cmd.Fill(ds);
                        DataTable dt = new DataTable();
                        if (ds != null && ds.Tables.Count > 0)
                        {
                            dt = ds.Tables[0];

                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                Limit_Info temp_Info = new Limit_Info();
                                for (int n = 0; n < dt.Columns.Count; n++)
                                {
                                    if (dt.Columns[n].ColumnName == Str_SN)
                                        temp_Info.Index = Convert.ToInt32(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MinTorque)
                                        temp_Info.MinToruqe = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MaxTorque)
                                        temp_Info.MaxToruqe = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MinAngle)
                                        temp_Info.MinAngle = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MaxAngle)
                                        temp_Info.MaxAngle = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                }
                                List_WorkLimit.Add(temp_Info);
                            }
                        }
                    }
                    string sql_select_2 = " SELECT * FROM [" + Str_Sheet_2 + "$]";
                    DataSet ds_2 = new DataSet();
                    using (OleDbDataAdapter cmd = new OleDbDataAdapter(sql_select_2, conn))
                    {
                        cmd.Fill(ds_2);
                        DataTable dt = new DataTable();
                        if (ds_2 != null && ds_2.Tables.Count > 0)
                        {
                            dt = ds_2.Tables[0];

                            for (int i = 0; i < dt.Rows.Count; i++)
                            {
                                Limit_Info temp_Info = new Limit_Info();
                                for (int n = 0; n < dt.Columns.Count; n++)
                                {
                                    if (dt.Columns[n].ColumnName == Str_SN)
                                        temp_Info.Index = Convert.ToInt32(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MinTorque)
                                        temp_Info.MinToruqe = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MaxTorque)
                                        temp_Info.MaxToruqe = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MinAngle)
                                        temp_Info.MinAngle = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                    else if (dt.Columns[n].ColumnName == Str_MaxAngle)
                                        temp_Info.MaxAngle = Convert.ToSingle(dt.Rows[i].ItemArray[n]);
                                }
                                List_PreWorkLimit.Add(temp_Info);
                            }
                        }
                    }
                    conn.Close();
                }
            }
            return true;
        }

        void DeleteDirectory(string path)
        {
            DirectoryInfo dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                DirectoryInfo[] childs = dir.GetDirectories();
                foreach (DirectoryInfo child in childs)
                {
                    child.Delete(true);
                }
                dir.Delete(true);
            }
        }

        #endregion assistant function

        public static byte[] data_Depth16;
        bool b_save = false;
        #region main thread
        void Cam_Fetch()
        {
            byte[] data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
            //ushort[] data_depth = new ushort[640 * 480];
            byte[] data_IR_L = new byte[1280 * 960 * Param.CamNum];
            byte[] data_IR_R = new byte[1280 * 960 * Param.CamNum];
            byte[] data_Depth = new byte[1280 * 960 * 3 * Param.CamNum];
            data_Depth16 = new byte[1280 * 960 * 2 * Param.CamNum];
            Image<Bgr, Byte> imgRGB = null;
            Image<Gray, Byte> imgIR_R = null;
            Image<Gray, Byte> imgIR_L = null;
            Image<Bgr, Byte> imgDepth = null;

            while (!b_tech_thread_fetch_exit)
            {
                try
                {
                    Thread.Sleep(1);

                    if (!b_tech_thread_start || b_saveDepth)
                        continue;

                    if (data_rgb.Length != 1280 * 960 * 3 * Param.CamNum)
                    {
                        data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
                        data_IR_L = new byte[1280 * 960 * Param.CamNum];
                        data_IR_R = new byte[1280 * 960 * Param.CamNum];
                        data_Depth = new byte[1280 * 960 * 3 * Param.CamNum];
                        data_Depth16 = new byte[1280 * 960 * 2 * Param.CamNum];
                    }
                    for (int num = 0; num < 7; num++)
                    {
                        pointJXB[num] = 0;
                    }

                    int[] out_i = new int[Param.CamNum];

                    //LogHelper.Event_LogShow("调用Fetch-All获取图像--示教；");

                    int i = fetch_all(data_IR_L, data_IR_R, data_rgb, data_Depth, pointJXB, out_i, data_Depth16);
                    if (b_Tech)
                    {
                        if (i_num < 10)
                        {
                            //OnTechCallback?.Invoke(true, "OK", String.Empty);
                            PointInfo tempInfo = new PointInfo();
                            for (int n = 0; n < Param.CamNum; n++)
                            {
                                if (out_i[i] > 0)
                                {
                                    tempInfo.Index = out_i[i];
                                }
                            }

                            tempInfo.CamID = (int)pointJXB[0];
                            tempInfo.X = pointJXB[1];
                            tempInfo.Y = pointJXB[2];
                            tempInfo.Z = pointJXB[3];
                            tempInfo.CamX = pointJXB[4];
                            tempInfo.CamY = pointJXB[5];
                            tempInfo.CamZ = pointJXB[6];

                            ListPointAgv.Add(tempInfo);
                            i_num++;
                        }

                        if (i_num == 10)
                        {
                            LogHelper.ShowRXMsg("已处理完图像示教信息");
                            b_Tech = false;
                            i_num = 0;
                            b_TechWrite = true;
                            setTechSampleFlag(b_Tech);
                        }
                    }

                    if (i == 0 || i == 1)
                    {
                        if (getRoiFlag())
                        {

                            imgDepth = new Image<Bgr, byte>(1280, 960);
                            if (data_Depth != null)
                            {
                                List<byte[]> List_byte = SplitList(data_Depth, 1280 * 960 * 3);

                                if (List_byte.Count > 0)
                                {
                                    imgDepth.Bytes = List_byte[Param.CamID];
                                }

                                if (i_FunctionIndex == FunctionIndex.TeachingPage)
                                {
                                    if (ROIRect.Height != 0 && ROIRect.Width != 0)
                                    {
                                        LoadTechRectangleAction?.Invoke(ROIRect);
                                    }

                                    if (OnTeachImagesCallback != null)
                                    {
                                        OnTeachImagesCallback?.Invoke(List_byte[Param.CamID], 1280, 960, true);
                                    }
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("  fetch_all获得新数据出错：数据为null", true, LogLevel.Error);
                            }
                        }
                        else
                        {
                            imgRGB = new Image<Bgr, byte>(1280, 960);
                            if (data_rgb != null)
                            {
                                List<byte[]> List_byte = SplitList(data_rgb, 1280 * 960 * 3);

                                if (List_byte.Count > 0)
                                {
                                    imgRGB.Bytes = List_byte[Param.CamID];
                                }

                                if (i_FunctionIndex == FunctionIndex.TeachingPage)
                                {
                                    bool drawRect = false;
                                    bool setroi = b_SetRoi;

                                    if (Param.deviation.DeviationMode == 3 || Param.deviation.DeviationMode == 4 || Param.deviation.DeviationMode == 5)
                                    {

                                        if (Param.markBoardType == 1 && Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板)
                                        {
                                            setroi = false;
                                        }
                                        if (setroi)
                                        {
                                            LoadTechRectangleAction?.Invoke(ROIRect);
                                        }
                                        if (setroi)
                                        {
                                            drawRect = true;
                                        }

                                    }

                                    if (OnTeachImagesCallback != null)
                                    {
                                        OnTeachImagesCallback?.Invoke(List_byte[Param.CamID], 1280, 960, drawRect);
                                    }

                                }
                                else if (i_FunctionIndex == FunctionIndex.CalibPage || i_FunctionIndex == FunctionIndex.DebugPage || i_FunctionIndex == FunctionIndex.SetParamPage)
                                {
                                    string strTime = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                                    if (imgRGB != null)
                                    {
                                        if (Param.SaveImageInCalib)
                                        {
                                            string RGBfilePath = "D:\\Img_Cam" + Param.CamID.ToString() + "\\RGB\\";
                                            if (!Directory.Exists(RGBfilePath))
                                            {
                                                try
                                                {
                                                    Directory.CreateDirectory(RGBfilePath);
                                                    imgRGB.Save(RGBfilePath + strTime + ".jpg");
                                                }
                                                catch (Exception ex)
                                                {
                                                    throw ex;
                                                }
                                            }
                                            else
                                            {
                                                imgRGB.Save(RGBfilePath + strTime + ".jpg");
                                            }

                                        }
                                        //ShowDispImg(disp_out, imgRGB);
                                    }
                                    else
                                    {
                                        LogHelper.Event_LogShow("  imgRGB图像数据为null");
                                    }

                                    imgIR_L = new Image<Gray, byte>(1280, 960);
                                    List<byte[]> List_IR_L = new();
                                    if (data_IR_L != null)
                                    {
                                        List_IR_L = SplitList(data_IR_L, 1280 * 960);
                                        if (List_byte.Count > 0)
                                            imgIR_L.Bytes = List_IR_L[Param.CamID];
                                        if (Param.SaveImageInCalib)
                                        {
                                            string LeftfilePath = "D:\\Img_Cam" + Param.CamID.ToString() + "\\Left\\";
                                            if (!Directory.Exists(LeftfilePath))
                                            {
                                                try
                                                {
                                                    Directory.CreateDirectory(LeftfilePath);
                                                    imgIR_L.Save(LeftfilePath + strTime + ".jpg");
                                                }
                                                catch (Exception ex)
                                                {
                                                    throw ex;
                                                }
                                            }
                                            else
                                            {
                                                imgIR_L.Save(LeftfilePath + strTime + ".jpg");
                                            }
                                        }

                                        // ShowDispImg_IR(disp_Left, imgIR_L);
                                    }

                                    imgIR_R = new Image<Gray, byte>(1280, 960);
                                    List<byte[]> List_IR_R = new();
                                    if (data_IR_R != null)
                                    {
                                        List_IR_R = SplitList(data_IR_R, 1280 * 960);
                                        if (List_byte.Count > 0)
                                            imgIR_R.Bytes = List_IR_R[Param.CamID];

                                        if (Param.SaveImageInCalib)
                                        {
                                            string RightfilePath = "D:\\Img_Cam" + Param.CamID.ToString() + "\\Right\\";
                                            if (!Directory.Exists(RightfilePath))
                                            {
                                                try
                                                {
                                                    Directory.CreateDirectory(RightfilePath);
                                                    imgIR_R.Save(RightfilePath + strTime + ".jpg");
                                                }
                                                catch (Exception ex)
                                                {
                                                    throw ex;
                                                }
                                            }
                                            else
                                            {
                                                imgIR_R.Save(RightfilePath + strTime + ".jpg");
                                            }
                                        }
                                        //   ShowDispImg_IR(disp_Right, imgIR_R);
                                    }

                                    if (OnCalibImagesCallback != null && i_FunctionIndex == FunctionIndex.CalibPage)
                                    {
                                        OnCalibImagesCallback.Invoke(List_byte[Param.CamID], List_IR_R[Param.CamID], List_IR_L[Param.CamID]);
                                    }

                                    if (OnDebugImagesCallback != null && i_FunctionIndex == FunctionIndex.DebugPage)
                                    {
                                        OnDebugImagesCallback.Invoke(List_byte[Param.CamID], List_IR_R[Param.CamID], List_IR_L[Param.CamID]);
                                    }

                                    //if (OnSetParamLocateImagesCallback != null && i_FunctionIndex == FunctionIndex.SetParamPage)
                                    //{
                                    //    OnSetParamLocateImagesCallback.Invoke(List_byte[Param.CamID], List_IR_R[Param.CamID], List_IR_L[Param.CamID]);
                                    //}
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("  fetch_all获得新数据出错：数据为null", true, LogLevel.Error);
                            }
                        }
                    }

                    else
                    {
                        LogHelper.Event_LogShow("  fetch_all获得新数据出错：" + i.ToString(), true, LogLevel.Error);
                    }

                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("示教采图线程出错");
                }
                finally
                {
                    if (imgRGB != null)
                    {
                        imgRGB.Dispose();
                        imgRGB = null;
                    }
                    if (imgIR_R != null)
                    {
                        imgIR_R.Dispose();
                        imgIR_R = null;
                    }
                    if (imgIR_L != null)
                    {
                        imgIR_L.Dispose();
                        imgIR_L = null;
                    }
                }
                Thread.Sleep(10);
            }
        }

        public void ImgPro()
        {
            byte[]? data_rgb = null;
            byte[]? data_IR_L = null;
            byte[]? data_IR_R = null;
            byte[]? data_Depth = null;
            int[]? out_i = null;

            while (!b_image_thread_fetch_exit)
            {
                Thread.Sleep(10);

                if (!b_image_thread_start)
                {
                    continue;
                }

                try
                {
                    bool disableGun = true;
                    data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
                    data_IR_L = new byte[1280 * 960 * Param.CamNum];
                    data_IR_R = new byte[1280 * 960 * Param.CamNum];
                    data_Depth = new byte[1280 * 960 * 3 * Param.CamNum];
                    out_i = new int[Param.CamNum];

                    if (!GlobalData.publicData.b_Depth)
                    {
                        // 如果开启定位模式
                        if (b_Mode)
                        {
                            double[] f_result = new double[8 * List_xiaBiao.Count];
                            int[] i_xiabiao = new int[2 * List_xiaBiao.Count];
                            List<Xiabiao> xia = new List<Xiabiao>();
                            int[] outErr = new int[Param.CamNum + List_xiaBiao.Count];

                            for (int i = 0; i < List_xiaBiao.Count; i++)
                            {
                                i_xiabiao[i * 2] = List_xiaBiao[i].Gun_ID;

                                if (b_PreWork[List_xiaBiao[i].Gun_ID])
                                {
                                    i_xiabiao[i * 2 + 1] = List_xiaBiao[i].index - 1;
                                }
                                else
                                {
                                    if (List_TechXMLInfo[i].Pre_SumNum > 0)
                                    {
                                        i_xiabiao[i * 2 + 1] = List_TechXMLInfo[i].Pre_SumNum + List_xiaBiao[i].index - 1;
                                    }
                                    else
                                    {
                                        i_xiabiao[i * 2 + 1] = List_xiaBiao[i].index - 1;
                                    }
                                }

                                xia.Add(List_xiaBiao[i]);
                            }


                            if (Param.b_savemsg)
                            {
                                LogHelper.Event_LogShow("开始调用算法,示教点");
                            }

                            //data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
                            double d_offset = 0;
                            Stopwatch sw = new Stopwatch();
                            sw.Start();
                            Daowei(i_xiabiao, i_xiabiao.Length, data_rgb, data_IR_L, data_IR_R, !Param.IsDeviation, Param.IsDisorderMode, f_result, outErr);
                            sw.Stop();

                            if (Param.b_savemsg)
                            {
                                LogHelper.Event_LogShow($"算法识别时间： {sw.ElapsedMilliseconds}ms");
                            }

                            if (outErr[0] == 1000)
                            {
                                LogHelper.Event_LogShow("随动板不存在!请安装随动板后重新进行来料偏差", IsShowInUi: true, LogLevel.Error);
                                //continue;
                            }
                            if (outErr[0] == -100)
                            {
                                LogHelper.Event_LogShow("动态彩色图匹配失败!", IsShowInUi: true, LogLevel.Error);
                                //continue;
                            }
                            sw.Restart();
                            UpdateMainPageImage();
                            sw.Stop();

                            if (Param.b_savemsg)
                            {
                                LogHelper.Event_LogShow("图像显示时间： " + sw.ElapsedMilliseconds.ToString() + "ms");
                            }

                            for (int i = 0; i < xia.Count; i++)
                            {
                                ResultInfo resultinfo = ResultInfo.Parse(f_result, i, xia[i]);
                                if (Param.IsDisorderMode)
                                    resultinfo.xiab.index = (int)f_result[i * 8 + 7];

                                //if (Param.b_savemsg)
                                //{
                                //    LogHelper.Event_LogShow("电枪：" + resultinfo.Gun_ID.ToString() + ", " + "第" + xia[i].index.ToString() + "点识别结果：" + resultinfo.result.ToString() + ", " + "识别坐标：(" + resultinfo.X.ToString("0.00") + ", " + resultinfo.Y.ToString("0.00") + ", " + resultinfo.Z.ToString("0.00") + ", " + resultinfo.Angel.ToString() + ")" + ", " + "识别时间：" + sw.ElapsedMilliseconds.ToString() + "ms" + ", " + "运行状态：" + Str_Work[xia[i].Gun_ID], IsShowInUi: false, LogLevel.Debug);
                                //}


                                if (xia[i].b_Change)
                                {
                                    Point3D pointf = new Point3D();
                                    if (b_PreWork[xia[i].Gun_ID])
                                    {
                                        pointf = List_NewPoint[i].List_NewPreWork[xia[i].index - 1];
                                    }
                                    else
                                    {
                                        pointf = List_NewPoint[i].List_NewWork[xia[i].index - 1];
                                    }

                                    resultinfo = JudgeStandard(pointf, resultinfo, d_offset);

                                    if (xia[i].index != List_xiaBiao[i].index)
                                    {
                                        GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_StartWork = false;

                                        LogHelper.Event_LogShow($"主界面：电枪：{List_xiaBiao[i].Gun_ID}识别下标编号为：{xia[i].index}当前位置编号为：{List_xiaBiao[i].index},编号不一致，跳过此帧");

                                        continue;
                                    }

                                    if (!b_GunState[List_xiaBiao[i].Gun_ID])
                                    {
                                        ByteDataWithInfo byteDataWithInfo = new ByteDataWithInfo();
                                        byteDataWithInfo.index = xia[i].index;
                                        byteDataWithInfo.time = DateTime.Now;
                                        byteDataWithInfo.commuType = CommuType.是否到位计算结束;
                                        byteDataWithInfo.data = new byte[] { 0x00 };
                                        byteDataWithInfo.guid = Guid.Empty;
                                        Param.GunCommList[List_xiaBiao[i].Gun_ID].GetCommuList().Add(byteDataWithInfo);
                                    }

                                    if (outErr[0] == -102)
                                    {
                                        LogHelper.Event_LogShow($"主界面：电枪：{List_xiaBiao[i].Gun_ID}  第{List_xiaBiao[i].index}点标记板颜色识别错误");
                                    }

                                    //锁枪模式二
                                    if (Param.LockMode == "1" && resultinfo.X != 0 && resultinfo.Y != 0 && resultinfo.Z != 0)
                                    {
                                        disableGun = JudgeDistance(currentPoint, resultinfo, Param.LockModeThreshold);
                                    }
                                    b_Save = resultinfo.result;
                                    if (resultinfo.result == 1)//到位
                                    {
                                        gunNotinPlaceCountEx[resultinfo.Gun_ID] = 0;
                                        if (resultinfo.xiab.index != CurrPost[resultinfo.Gun_ID])
                                        {
                                            if (Param.IsDisorderMode)
                                            {
                                                //CurrPost[resultinfo.Gun_ID] = resultinfo.xiab.index;
                                            }
                                            else
                                            {
                                                LogHelper.Event_LogShow($"主界面：电枪：{resultinfo.Gun_ID}反馈结果下标编号为：{resultinfo.xiab.index}当前位置编号为：{CurrPost[resultinfo.Gun_ID]},编号不一致，跳过此帧--ImgPro");

                                                GlobalData.publicData.list_GunResult[resultinfo.Gun_ID].b_StartWork = false;
                                                continue;
                                            }
                                        }

                                        if (Param.i_Mode == 6)
                                        {
                                            if (changeVal_OK[resultinfo.Gun_ID])
                                            {
                                                instanceMesWHTT.PLCSendAllowedScrew(resultinfo.Gun_ID, true, resultinfo.xiab.index, (float)resultinfo.X, (float)resultinfo.Y, (float)resultinfo.Z);
                                                gunNotinPlaceCount[resultinfo.Gun_ID] = 0;
                                                changeVal_OK[resultinfo.Gun_ID] = false;
                                                changeVal_NG[resultinfo.Gun_ID] = true;
                                            }
                                            
                                        }

                                        if (Param.TiltDetect && resultinfo.Angel > Param.TiltThreshold)
                                        {
                                            LogHelper.Event_LogShow($"电枪 {List_xiaBiao[i].Gun_ID} 倾斜角度过大（阈值: {Param.TiltThreshold}，实际: {resultinfo.Angel:F3}）", true, LogLevel.Info, true);

                                            List_ResultInfo[i] = resultinfo;
                                            AddGradientBackground?.Invoke(false, outErr[i + Param.CamNum], resultinfo.Gun_ID, xia.Count);

                                            if (Param.i_Mode >= (int)TriggerMode.通讯控枪跳点)
                                            {
                                                DaoWeiEvent?.Invoke(false, resultinfo.Gun_ID, CurrPost[resultinfo.Gun_ID], (float)resultinfo.X, (float)resultinfo.Y, (float)resultinfo.Z);
                                            }

                                            if (b_GunState[List_xiaBiao[i].Gun_ID] && disableGun)
                                            {
                                                if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点)
                                                {
                                                    Param.GunCommList[List_xiaBiao[i].Gun_ID].Disable(xia[i].index);
                                                }
                                                else
                                                {
                                                    EnableGunEvent?.Invoke(List_xiaBiao[i].Gun_ID, false);
                                                }

                                                LogHelper.Event_LogShow($"主界面：未到位,关闭电枪{List_xiaBiao[i].Gun_ID}使能------ImgPro", IsShowInUi: true);

                                                b_GunState[List_xiaBiao[i].Gun_ID] = false;
                                            }

                                            GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_StartWork = false;

                                            if (State_Result[List_xiaBiao[i].Gun_ID] != (int)StateResult.NG)
                                            {
                                                UpdateGunPositionState(i, StateResult.NG.ToString(), outErr[i + Param.CamNum]);

                                                LogHelper.Event_LogShow($"主界面：电枪{List_xiaBiao[i].Gun_ID}未到位控件设为NG");

                                                State_Result[List_xiaBiao[i].Gun_ID] = (int)StateResult.NG;
                                            }
                                            else
                                            {
                                                OnOnlyGunPositionStateCallBack?.Invoke(outErr[i + Param.CamNum], i);
                                            }
                                            continue;
                                        }

                                        LogHelper.Event_LogShow($"主界面：电枪{List_xiaBiao[i].Gun_ID}第{xia[i].index}点已到位");

                                        List_ResultInfo[i] = resultinfo;
                                        LogHelper.Event_LogShow($"Imgpro：List_ResultInfo[{i}]，X：{List_ResultInfo[i].X}，Y：{List_ResultInfo[i].Y}，Z：{List_ResultInfo[i].Z}");
                                        LogHelper.Event_LogShow("主界面：b_GunState[List_xiaBiao[i].Gun_ID]: " + b_GunState[List_xiaBiao[i].Gun_ID]);

                                        AddGradientBackground?.Invoke(true, 0, i, xia.Count);
                                        if (Param.i_Mode >= (int)TriggerMode.通讯控枪跳点)
                                        {
                                            DaoWeiEvent?.Invoke(true, resultinfo.Gun_ID, CurrPost[resultinfo.Gun_ID], (float)resultinfo.X, (float)resultinfo.Y, (float)resultinfo.Z);
                                            gunNotinPlaceCount[resultinfo.Gun_ID] = 0;
                                        }

                                        if (!b_GunState[List_xiaBiao[i].Gun_ID])
                                        {
                                            if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点)
                                            {
                                                Param.GunCommList[List_xiaBiao[i].Gun_ID].Enable(xia[i].index);
                                            }
                                            else
                                            {
                                                //if (Param.b_sever)
                                                //    Send_Msg(0, "Open," + List_xiaBiao[i].Gun_ID.ToString() + "," + CurrPost[List_xiaBiao[i].Gun_ID].ToString());
                                                EnableGunEvent?.Invoke(List_xiaBiao[i].Gun_ID, true);
                                            }

                                            LogHelper.Event_LogShow($"主界面：第{xia[i].index}点已到位, 打开电枪{List_xiaBiao[i].Gun_ID}使能 ------ ImgPro", true);
                                        }

                                        GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_Rev = true;
                                        b_GunState[List_xiaBiao[i].Gun_ID] = true;

                                        if (State_Result[List_xiaBiao[i].Gun_ID] != (int)StateResult.OK)
                                        {
                                            State_Result[List_xiaBiao[i].Gun_ID] = (int)StateResult.OK;
                                        }

                                        UpdateGunPositionState(i, StateResult.OK.ToString());
                                        GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_StartWork = true;

                                        LogHelper.Event_LogShow($"主界面：发送电枪{List_xiaBiao[i].Gun_ID}到位信号到Work线程");
                                    }
                                    else if (resultinfo.result == -1)//未到位
                                    {
                                        gunNotinPlaceCountEx[resultinfo.Gun_ID]++;
                                        if (gunNotinPlaceCountEx[resultinfo.Gun_ID] > GunNotinMax)
                                        {

                                            List_ResultInfo[i] = resultinfo;
                                            LogHelper.Event_LogShow($"主界面：电枪{List_xiaBiao[i].Gun_ID}第{xia[i].index}点未到位");

                                            AddGradientBackground?.Invoke(false, outErr[i + Param.CamNum], resultinfo.Gun_ID, xia.Count);

                                            if (Param.i_Mode >= (int)TriggerMode.通讯控枪跳点)
                                            {
                                                DaoWeiEvent?.Invoke(false, resultinfo.Gun_ID, CurrPost[resultinfo.Gun_ID], (float)resultinfo.X, (float)resultinfo.Y, (float)resultinfo.Z);
                                            }

                                            if (Param.i_Mode == 6)
                                            {
                                                if (changeVal_NG[resultinfo.Gun_ID])
                                                {
                                                    gunNotinPlaceCount[resultinfo.Gun_ID]++;
                                                    if (gunNotinPlaceCount[resultinfo.Gun_ID] > instanceMesWHTT.gunNotinPlaceMax)
                                                    {
                                                        instanceMesWHTT.PLCSendAllowedScrew(resultinfo.Gun_ID, false, CurrPost[resultinfo.Gun_ID],
                                                            (float)resultinfo.X, (float)resultinfo.Y, (float)resultinfo.Z);
                                                        LogHelper.Event_LogShow("主界面&GFLD：电枪" + List_xiaBiao[i].Gun_ID.ToString() + "第" + xia[i].index.ToString() + "发送点未到位信号！");
                                                        changeVal_NG[resultinfo.Gun_ID] = false;
                                                        changeVal_OK[resultinfo.Gun_ID] = true;
                                                    }
                                                }
                                               
                                            }

                                            if (b_GunState[List_xiaBiao[i].Gun_ID] && disableGun)
                                            {
                                                if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点)
                                                {
                                                    Param.GunCommList[List_xiaBiao[i].Gun_ID].Disable(xia[i].index);
                                                }
                                                else
                                                {
                                                    //if (Param.b_sever)
                                                    //{
                                                    //    Send_Msg(0, "Close," + List_xiaBiao[i].Gun_ID.ToString() + ",");
                                                    //}
                                                    EnableGunEvent?.Invoke(List_xiaBiao[i].Gun_ID, false);
                                                }

                                                LogHelper.Event_LogShow($"主界面：未到位,关闭电枪{List_xiaBiao[i].Gun_ID}使能------ImgPro", IsShowInUi: true);

                                                b_GunState[List_xiaBiao[i].Gun_ID] = false;
                                            }

                                            GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_StartWork = false;

                                            if (State_Result[List_xiaBiao[i].Gun_ID] != (int)StateResult.NG)
                                            {
                                                UpdateGunPositionState(i, StateResult.NG.ToString(), outErr[i + Param.CamNum]);

                                                LogHelper.Event_LogShow($"主界面：电枪{List_xiaBiao[i].Gun_ID}未到位控件设为NG");

                                                State_Result[List_xiaBiao[i].Gun_ID] = (int)StateResult.NG;
                                            }
                                            else
                                            {
                                                OnOnlyGunPositionStateCallBack?.Invoke(outErr[i + Param.CamNum], i);
                                            }
                                        }
                                    }
                                    else//报错
                                    {
                                        LogHelper.Event_LogShow($"主界面：识别报错{resultinfo.result},电枪{List_xiaBiao[i].Gun_ID}------ImgPro");
                                        GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_StartWork = false;

                                        if (State_Result[List_xiaBiao[i].Gun_ID] != (int)StateResult.Wait)
                                        {
                                            UpdateGunPositionState(i, StateResult.Wait.ToString());
                                            State_Result[List_xiaBiao[i].Gun_ID] = (int)StateResult.Wait;
                                            AddGradientBackground?.Invoke(false, 1, i, xia.Count);
                                        }
                                    }
                                }
                                else
                                {
                                    LogHelper.Event_LogShow($"主界面：电枪{List_xiaBiao[i].Gun_ID}本轮已经完成------ImgPro");

                                    if (b_GunState[List_xiaBiao[i].Gun_ID])
                                    {
                                        if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点)
                                        {
                                            Param.GunCommList[List_xiaBiao[i].Gun_ID].Disable();
                                        }
                                        else
                                        {
                                            //if (param.b_sever)
                                            //    send_msg(0, "close," + list_xiabiao[i].gun_id.tostring() + ",");
                                            EnableGunEvent?.Invoke(List_xiaBiao[i].Gun_ID, false);
                                        }

                                        LogHelper.Event_LogShow($"主界面：已完成本轮任务,关闭电枪{List_xiaBiao[i].Gun_ID}使能------ImgPro", IsShowInUi: true);
                                    }

                                    b_GunState[List_xiaBiao[i].Gun_ID] = false;

                                    GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].b_StartWork = false;

                                    if (State_Result[List_xiaBiao[i].Gun_ID] != (int)StateResult.Wait)
                                    {
                                        UpdateGunPositionState(i, StateResult.Wait.ToString());
                                        State_Result[List_xiaBiao[i].Gun_ID] = (int)StateResult.Wait;
                                        AddGradientBackground?.Invoke(false, 1, i, xia.Count);
                                    }
                                }
                            }
                        }
                        else
                        {
                            //byte[] data_Depth16 = new byte[1280 * 960 * 2 * Param.CamNum];
                            byte[] data_Depth16 = new byte[1];
                            int i = fetch_all(data_IR_L, data_IR_R, data_rgb, data_Depth, pointJXB, out_i, data_Depth16);
                            if (i == 0 || i == 1)
                            {
                                LogHelper.Event_LogShow("  进入手动模式更新界面RGB图像");

                                UpdateMainPageImage();

                                for (int j = 0; j < List_xiaBiao.Count; j++)
                                {
                                    if (State_Result[List_xiaBiao[j].Gun_ID] != (int)StateResult.Wait)
                                    {
                                        UpdateGunPositionState(j, StateResult.Wait.ToString());
                                        State_Result[List_xiaBiao[j].Gun_ID] = (int)StateResult.Wait;
                                    }
                                }
                            }
                        }
                    }
                    // 未开启来料偏差时，界面相机图像的刷新走这个分支
                    else
                    {
                        if (!b_setoff_start)
                        {
                            //byte[] data_Depth16 = new byte[1280 * 960 * 2 * Param.CamNum];
                            byte[] data_Depth16 = new byte[1];
                            //LogHelper.Event_LogShow("  调用Fetch-All获取图像；", LogLevel.Debug);

                            if (Param.LockMode == "1" && currentPoint.X != 0 && currentPoint.Y != 0 && currentPoint.Z != 0)
                            {
                                setTechSampleFlag(true);
                                setCalibPoint(0, Pose_ID);
                            }
                            else
                            {
                                setTechSampleFlag(false);
                            }

                            int i = fetch_all(data_IR_L, data_IR_R, data_rgb, data_Depth, pointJXB, out_i, data_Depth16);
                            if (i == 0 || i == 1)
                            {
                               // LogHelper.Event_LogShow("  进入更新RGB图像界面", LogLevel.Debug);

                                UpdateMainPageImage();

                                if (Param.LockMode == "1")
                                {
                                    Point3D point = new Point3D(pointJXB[1], pointJXB[2], pointJXB[3]);

                                    disableGun = JudgeDistance2(currentPoint, point, Param.LockModeThreshold);
                                    if (disableGun)
                                    {
                                        //LogHelper.Event_LogShow("x: " + pointJXB[1].ToString() + " y: " + pointJXB[2].ToString() + " z: " + pointJXB[3].ToString(), true, LogLevel.Debug);
                                        currentPoint.X = 0;
                                        currentPoint.Y = 0;
                                        currentPoint.Z = 0;
                                    }
                                }

                                for (int n = 0; n < List_TechXMLInfo.Count; n++)
                                {
                                    if (b_GunState[List_TechXMLInfo[n].GunID] && disableGun)
                                    {
                                        if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点)
                                        {
                                            Param.GunCommList[List_TechXMLInfo[n].GunID].Disable();
                                            //LogHelper.Event_LogShow("关闭电枪", true, LogLevel.Debug);
                                        }
                                        else
                                        {
                                            //if (Param.b_sever)
                                            //{
                                            //    Send_Msg(0, "Close," + List_TechXMLInfo[n].GunID.ToString() + ",");
                                            //}
                                            EnableGunEvent?.Invoke(List_TechXMLInfo[n].GunID, false);
                                        }

                                        b_GunState[List_TechXMLInfo[n].GunID] = false;
                                    }

                                    if (prostate == ProState.Offset)
                                    {
                                        UpdateGunPositionState(n, StateResult.Wait.ToString());
                                        State_Result[List_TechXMLInfo[n].GunID] = (int)StateResult.Wait;
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ee)
                {
                    LogHelper.Event_LogShow("---------------图像显示处理线程出现异常：" + ee.ToString());
                    LogHelper.Event_LogShow("------图像显示处理线程出现异常------", true, LogLevel.Info, true);
                }
                finally
                {
                    if (data_rgb != null)
                    {
                        data_rgb = null;
                    }
                    if (data_IR_L != null)
                    {
                        data_IR_L = null;
                    }
                    if (data_IR_R != null)
                    {
                        data_IR_R = null;
                    }
                }
                //LogHelper.Event_LogShow("--------------imgpro while end");
            }
            LogHelper.Event_LogShow("--------------imgpro exit thread id: " + Thread.CurrentThread.ManagedThreadId.ToString());

            void UpdateMainPageImage()
            {
                List<byte[]> bytes = SplitList(data_rgb, 1280 * 960 * 3);
                if (bytes.Count != Param.CamNum)
                    return;
                switch (Param.imageType)
                {
                    case 0:
                        ImageCallBack?.Invoke(bytes, 1280, 960, out_i);
                        break;
                    case 1:
                        bytes = SplitList(data_IR_L, 1280 * 960);
                        ImageIRCallBack?.Invoke(bytes, 1280, 960, out_i);
                        break;
                    case 2:
                        bytes = SplitList(data_IR_R, 1280 * 960);
                        ImageIRCallBack?.Invoke(bytes, 1280, 960, out_i);
                        break;
                }
            }
        }

        public void UpdateGunPositionState(int i, string state = "Wait", int errInfo = 0)
        {
            //if (GunStateCollection != null && i < GunStateCollection.Count)
            //{
            //    GunStateCollection[i].PositionState = state;
            //}
            GunStateViewModel gsv = new(i.ToString()) { PositionState = state, GunState = string.Empty };
            gsv.GunPositionStateConverterParameter = errInfo.ToString();
            OnGunStateCallBack?.Invoke("modify", i, gsv);
        }

        public void UpdateGunState(int i, string state = "Wait")
        {
            //if (GunStateCollection != null && i < GunStateCollection.Count)
            //{
            //    GunStateCollection[i].GunState = state;
            //}      

            GunStateViewModel gsv = new(i.ToString()) { GunState = state, PositionState = string.Empty };
            OnGunStateCallBack?.Invoke("modify", i, gsv);

            if (state.ToLower().Equals("ng"))
            {
                Thread.Sleep(Param.GunNGStateHoldTime);
                GunStateViewModel gsv1 = new(i.ToString()) { PositionState = string.Empty };
                OnGunStateCallBack?.Invoke("modify", i, gsv1);
            }

            if (state.ToLower().Equals("ok"))
            {
                Thread.Sleep(Param.GunOKStateHoldTime);
            }
        }


        bool[] LockJump = new bool[] { false, false, false, false };
        int ixvss = 0;
        public void Work()
        {
            while (!b_work_thread_fetch_exit)
            {
                Thread.Sleep(10);

                if (!b_work_thread_start)
                {
                    continue;
                }

                if (GlobalData.publicData.b_Depth || !b_Mode)
                {
                    ixvss = 0;
                    List_Update.Clear();
                    continue;
                }

                try
                {
                    bool disableGun = true;

                    if (List_Update.Count > 0)
                    {
                        if (List_Update[0].tightenResult == "OK")
                        {
                            if (Param.b_savemsg)
                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 准备更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--OK");

                            bool b_temp = false;
                            if (b_Clear)
                            {
                                b_temp = true;
                                b_Clear = false;
                            }

                            ShowList(List_Update[0], b_temp);//更新主界面上列表框的拧紧结果，增加一行
                            if (Param.b_savemsg)
                            {
                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 已更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--OK");
                            }

                            LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点，已完成拧紧操作", true);

                            // 在无序模式下，使用 setFinishIdList 方法更新示教点信息
                            if (Param.IsDisorderMode)
                            {
                                // 当前新完成的示教点的序号
                                int newFinishedTech = List_Update[0].currentPos - 1;
                                int gunId = List_Update[0].gunID;
                                var finished = gunsTechPoints[gunId].finished;
                                //// 添加到已完成示教点列表
                                finished.Add(newFinishedTech);
                                setFinishIdList(finished.ToArray(), finished.Count, gunId);
                            }

                            if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯不控枪跳点)//更新到下一个螺丝位置
                            {
                                GunStateViewModel gsv = new(List_Update[0].gunID.ToString());
                                OnGunStateCallBack?.Invoke("modify", List_Update[0].gunID, gsv);
                                State_Result[List_Update[0].gunID] = (int)StateResult.Wait;

                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}进入第{CurrPost[List_Update[0].gunID]}点的拧紧操作", true);

                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}更新下一拧紧信息");

                                SelectInfo(List_Update[0].gunID);
                                //更新picbox
                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}更新picbox图像");

                                LockJump[List_Update[0].gunID] = true;
                            }

                            ShowPicBox();
                            OKResultEvent?.Invoke(List_Update[0]);
                            if (prostate == ProState.Offset)
                            {
                                workFinish();
                                if (b_GunState[List_Update[0].gunID] && disableGun)
                                {
                                    if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                                    {
                                        Param.GunCommList[List_Update[0].gunID].Disable();
                                    }
                                    else
                                    {
                                        //if (Param.b_sever)
                                        //    Send_Msg(0, "Close," + List_Update[0].GunID.ToString() + ",");
                                        EnableGunEvent?.Invoke(List_Update[0].gunID, false);
                                    }

                                    b_GunState[List_Update[0].gunID] = false;
                                }
                                if (Param.OutputGunControlLog)
                                {
                                    for (int i = 0; i < Param.GunCommList.Count; i++)
                                    {
                                        if (Param.GunCommList[i].GetCommuList().Count != 0)
                                            WriteDataListToExcel(Param.GunCommList[i].GetCommuList(), $"D:\\Log_File\\FlowTime{i}.xls");
                                    }
                                }
                            }

                            List_bResult.Clear();
                        }
                        else if (List_Update[0].tightenResult == "NG")
                        {
                            if (Param.b_savemsg)
                            {
                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 准备更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--NG");
                            }
                            if (Param.ShowNGList)
                            {
                                bool b_temp = false;
                                if (b_Clear)
                                {
                                    b_temp = true;
                                    b_Clear = false;
                                }
                                ShowList(List_Update[0], b_temp);//更新主界面上列表框的拧紧结果，增加一行
                            }
                            NGResultEvent?.Invoke(List_Update[0]);

                            //if (Param.i_Mode == 7)
                            //{
                            //    instanceRTU232.HandleWriteSingleHolding(double.Parse(GlobalData.publicData.list_GunResult[0].d_toruqe.ToString("F1")),
                            //        int.Parse(GlobalData.publicData.list_GunResult[0].d_angle.ToString()), List_Update[0].tightenResult);
                            //}
                            LockJump[List_Update[0].gunID] = true;
                            if (Param.b_savemsg)
                            {
                                LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 已更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--NG");
                            }
                            LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点的拧紧操作NG", true);
                        }
                        lock (objectUpdate)
                        {
                            LogHelper.Event_LogShow("当前完成位置：" + List_Update[0].currentPos + "，记录判断完成！！！！！！！", IsShowInUi: true);
                            if (LockJump[List_Update[0].gunID])
                            {
                                LockJump[List_Update[0].gunID] = false;
                                List_Update.RemoveAt(0);
                            }

                        }
                    }

                    Thread.Sleep(10);
                }
                catch (Exception ee)
                {
                    LogHelper.Event_LogShow($"[work线程] ---------------工作逻辑线程出现异常：{ee}");
                }
            }
        }
        //public void Work()
        //{
        //    while (!b_work_thread_fetch_exit)
        //    {
        //        Thread.Sleep(10);

        //        if (!b_work_thread_start)
        //        {
        //            continue;
        //        }

        //        if (GlobalData.publicData.b_Depth || !b_Mode)
        //        {
        //            continue;
        //        }

        //        try
        //        {
        //            bool disableGun = true;

        //            //if (Param.b_sever || Param.i_Mode == 5 || Param.i_Mode == 6 || Param.i_Mode == 7 || Param.i_Mode == 8)
        //            //{
        //            for (int i = 0; i < List_ResultInfo.Count; i++) //获取拧紧结果
        //            {
        //                if (Param.OutPostionSelectInfo != true && List_ResultInfo[i].result != 1)
        //                {
        //                    continue;
        //                }

        //                if (!GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].b_Result)
        //                {
        //                    continue;
        //                }

        //                if (Param.IsDisorderMode)
        //                {
        //                    //LogHelper.Event_LogShow($"[work线程,{List_ResultInfo[i].xiab.Gun_ID}] 主界面：电枪：{List_xiaBiao[i].Gun_ID}反馈结果下标编号为：{List_ResultInfo[i].xiab.index}当前位置编号为：{CurrPost[List_ResultInfo[i].Gun_ID]},编号不一致，跳过此帧--Work");
        //                }
        //                else if (List_ResultInfo[i].xiab.index != CurrPost[List_ResultInfo[i].Gun_ID])
        //                {
        //                    LogHelper.Event_LogShow($"[work线程,{List_ResultInfo[i].xiab.Gun_ID}] 主界面：电枪：{List_xiaBiao[i].Gun_ID}反馈结果下标编号为：{List_ResultInfo[i].xiab.index}当前位置编号为：{CurrPost[List_ResultInfo[i].Gun_ID]},编号不一致，跳过此帧--Work");

        //                    continue;
        //                }

        //                LogHelper.Event_LogShow($"[work线程,{List_ResultInfo[i].xiab.Gun_ID}] 电枪{List_ResultInfo[i].xiab.Gun_ID} 第{List_ResultInfo[i].xiab.index}点程序进入-----work模式");
        //                UpdateInfo updatatemp = new UpdateInfo();
        //                bool b_temp = false;
        //                double MinToruqe = 0;
        //                double MaxToruqe = 0;
        //                double MinAngle = 0;
        //                double MaxAngle = 0;

        //                UpdateGunPositionState(i, StateResult.OK.ToString());
        //                //if (GunStateCollection != null && i < GunStateCollection.Count)
        //                //{
        //                //    GunStateCollection[i].NMContent = GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].d_toruqe.ToString();
        //                //    GunStateCollection[i].DegContent = GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].d_angle.ToString();
        //                //}
        //                GunStateViewModel gsv = new(i.ToString()) { NMContent = GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].d_toruqe.ToString("F3"), DegContent = GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].d_angle.ToString("F3"), PositionState = string.Empty };
        //                OnGunStateCallBack?.Invoke("modify", i, gsv);

        //                updatatemp.gunID = List_ResultInfo[i].xiab.Gun_ID;
        //                updatatemp.resultAngle = GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].d_angle;
        //                updatatemp.resultTorque = GlobalData.publicData.list_GunResult[List_xiaBiao[i].Gun_ID].d_toruqe;
        //                updatatemp.currentPos = List_ResultInfo[i].xiab.index;

        //                if (List_ResultInfo[i].xiab.b_Type)
        //                {
        //                    MinToruqe = List_TechXMLInfo[i].Info_PreWork[List_ResultInfo[i].xiab.index - 1].MinToruqe;
        //                    MaxToruqe = List_TechXMLInfo[i].Info_PreWork[List_ResultInfo[i].xiab.index - 1].MaxToruqe;
        //                    MinAngle = List_TechXMLInfo[i].Info_PreWork[List_ResultInfo[i].xiab.index - 1].MinAngle;
        //                    MaxAngle = List_TechXMLInfo[i].Info_PreWork[List_ResultInfo[i].xiab.index - 1].MaxAngle;
        //                }
        //                else
        //                {
        //                    MinToruqe = List_TechXMLInfo[i].Info_Work[List_ResultInfo[i].xiab.index - 1].MinToruqe;
        //                    MaxToruqe = List_TechXMLInfo[i].Info_Work[List_ResultInfo[i].xiab.index - 1].MaxToruqe;
        //                    MinAngle = List_TechXMLInfo[i].Info_Work[List_ResultInfo[i].xiab.index - 1].MinAngle;
        //                    MaxAngle = List_TechXMLInfo[i].Info_Work[List_ResultInfo[i].xiab.index - 1].MaxAngle;
        //                }

        //                if (!Param.GunList[List_ResultInfo[i].xiab.Gun_ID].b_Com)
        //                {
        //                    for (int n = 0; n < List_xiaBiao.Count; n++)
        //                    {
        //                        if (List_ResultInfo[i].xiab.Gun_ID == List_xiaBiao[n].Gun_ID)
        //                        {
        //                            if (Param.IsDisorderMode)
        //                                b_temp = true;
        //                            else
        //                                b_temp = List_ResultInfo[i].xiab.index == List_xiaBiao[n].index;
        //                        }
        //                    }
        //                }
        //                else
        //                {
        //                    b_temp = true;
        //                }

        //                if (List_ResultInfo[i].xiab.b_Change)
        //                {
        //                    if (b_temp && GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].str_Result == "OK")
        //                    {
        //                        updatatemp.tightenResult = "OK";
        //                        GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].b_Rev = false;
        //                        if (Gun_Result[List_ResultInfo[i].xiab.Gun_ID] != (int)StateResult.OK)
        //                        {
        //                            Gun_Result[List_ResultInfo[i].xiab.Gun_ID] = (int)StateResult.OK;
        //                        }
        //                    }
        //                    else
        //                    {
        //                        updatatemp.tightenResult = "NG";
        //                        if (Gun_Result[List_ResultInfo[i].xiab.Gun_ID] != (int)StateResult.NG)
        //                        {
        //                            Gun_Result[List_ResultInfo[i].xiab.Gun_ID] = (int)StateResult.NG;
        //                        }
        //                    }
        //                }
        //                else
        //                {
        //                    updatatemp.tightenResult = "Wait";
        //                    if (Gun_Result[List_ResultInfo[i].xiab.Gun_ID] != (int)StateResult.Wait)
        //                    {
        //                        Gun_Result[List_ResultInfo[i].xiab.Gun_ID] = (int)StateResult.Wait;
        //                    }
        //                }

        //                UpdateGunState(i, updatatemp.tightenResult);
        //                AddGradientBackground(false, 1, i, List_xiaBiao.Count);

        //                updatatemp.resultX = List_ResultInfo[i].X;
        //                updatatemp.resultY = List_ResultInfo[i].Y;
        //                updatatemp.resultZ = List_ResultInfo[i].Z;
        //                updatatemp.resultA = List_ResultInfo[i].Angel;
        //                LogHelper.Event_LogShow($"work：List_ResultInfo[{i}]，X：{List_ResultInfo[i].X}，Y：{List_ResultInfo[i].Y}，Z：{List_ResultInfo[i].Z}");

        //                if (Param.LockMode == "1")
        //                {
        //                    if (b_PreWork[List_ResultInfo[i].xiab.Gun_ID])
        //                    {
        //                        currentPoint = List_NewPoint[i].List_NewPreWork[List_ResultInfo[i].xiab.index - 1];
        //                    }
        //                    else
        //                    {
        //                        currentPoint = List_NewPoint[i].List_NewWork[List_ResultInfo[i].xiab.index - 1];
        //                    }

        //                    disableGun = JudgeDistance(currentPoint, List_ResultInfo[i], Param.LockModeThreshold);
        //                }
        //                updatatemp.time = DateTime.Now;

        //                lock (objectUpdate)
        //                {
        //                    List_Update.Add(updatatemp);
        //                }

        //                GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].str_Result = "";
        //                GlobalData.publicData.list_GunResult[List_ResultInfo[i].xiab.Gun_ID].b_Result = false;

        //                LogHelper.Event_LogShow($"[work线程,{List_ResultInfo[i].xiab.Gun_ID}] ------主界面：收到电枪{List_xiaBiao[i].Gun_ID}信号：{updatatemp.tightenResult}------work", IsShowInUi: true);

        //                if (updatatemp.tightenResult == "OK")
        //                {
        //                    if (Param.IsSaveTighteningImage)
        //                    {
        //                        DateTime today = updatatemp.time;
        //                        ImageSaveCallBack($"{Param.logPath}\\Images\\{today:yyyy-MM}\\{today:yyyy-MM-dd}", today.ToString("HH-mm-ss-fff"), updatatemp);
        //                    }

        //                    int offset_Value = -1000;
        //                    bool FinshDisableGun = true;
        //                    for (int m = 0; m < List_TechXMLInfo.Count; m++)
        //                    {
        //                        if (updatatemp.gunID == List_TechXMLInfo[m].GunID)
        //                        {
        //                            if (b_PreWork[updatatemp.gunID] && updatatemp.currentPos < List_TechXMLInfo[m].Info_PreWork.Count)
        //                            {
        //                                offset_Value = List_TechXMLInfo[m].Info_PreWork[updatatemp.currentPos].OffSet;   //判断下一个示教点的偏差值
        //                            }
        //                            else if (updatatemp.currentPos < List_TechXMLInfo[m].Info_Work.Count)
        //                            {
        //                                offset_Value = List_TechXMLInfo[m].Info_Work[updatatemp.currentPos].OffSet;
        //                            }
        //                        }
        //                    }
        //                    if (Param.CheckNextOffsetValueIsZero && offset_Value == 0)
        //                    {
        //                        FinshDisableGun = false;
        //                    }
        //                    if (Param.NeedDisable == false)
        //                    {
        //                        FinshDisableGun = false;
        //                    }
        //                    if (b_GunState[List_ResultInfo[i].xiab.Gun_ID] && disableGun && FinshDisableGun)
        //                    {
        //                        if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
        //                        {
        //                            Param.GunCommList[List_ResultInfo[i].xiab.Gun_ID].Disable();
        //                        }
        //                        else
        //                        {
        //                            //if (Param.b_sever)
        //                            //{
        //                            //    Send_Msg(0, "Close," + List_ResultInfo[i].xiab.Gun_ID.ToString() + ",");
        //                            //}
        //                            EnableGunEvent?.Invoke(List_ResultInfo[i].xiab.Gun_ID, false);
        //                        }

        //                        b_GunState[List_ResultInfo[i].xiab.Gun_ID] = false;
        //                    }

        //                    Xiabiao xia = new Xiabiao();
        //                    xia.b_Change = true;
        //                    xia.b_Type = List_xiaBiao[i].b_Type;
        //                    xia.Gun_ID = List_xiaBiao[i].Gun_ID;
        //                    xia.index = List_xiaBiao[i].index;
        //                    List_xiaBiao[i] = xia;
        //                }
        //            }

        //            if (List_Update.Count > 0)
        //            {
        //                // 多枪互锁模式
        //                if (Param.IsMultiGunLockMode /*&& syncGroup.IsActive */&& b_work_thread_start)
        //                {
        //                    UpdateInfo? info = null;
        //                    /*
        //                     * 此时 List_Update.Last 是最新进来的点
        //                     * 在目前的互锁模式下，某个拥有互锁关系的点在拧紧后，因为没有跳点，所以不会被判定为完成
        //                     * 因此当电枪再次来到这个点时，仍然可以开启使能，导致再次拧紧后，相同的点也会出现在这里
        //                     * 所以这里要判断的是，Last 是否已经出现在了 List_Update 当中（不包括 Last）
        //                     */
        //                    if (List_Update.Count > 1)
        //                    {
        //                        var tmpList = List_Update.Select(x => (x.gunID, x.currentPos));
        //                        if (tmpList.SkipLast(1).Contains(tmpList.Last()))
        //                        {
        //                            List_Update.RemoveAt(List_Update.Count - 1);
        //                            goto checkSyncGroups;
        //                        }
        //                    }

        //                    bool needAddColor = false;
        //                    foreach (var item in List_Update)
        //                    {
        //                        var pair = (item.gunID, item.currentPos);
        //                        if (!finishedGunTechPairs.Contains(pair))
        //                        {
        //                            info = item;
        //                            // 在互锁模式下，将所有已完成的点存放在 finishedGunTechPairs 集合中
        //                            finishedGunTechPairs.Add(pair);
        //                            needAddColor = true;
        //                            break;
        //                        }
        //                    }
        //                    // 此时发现了一个新点
        //                    if (info != null)
        //                    {
        //                        int i = info.Value.gunID;
        //                        int j = info.Value.currentPos - 1;
        //                        var curXmlInfo = List_TechXMLInfo[i];
        //                        var curMark = curXmlInfo.ListMark_Work[j];
        //                        // 如果该点参与互锁逻辑，则先将其颜色标记为半透明 Green（已完成）
        //                        if (syncGroup!.HasRule(info.Value.gunID, info.Value.currentPos))
        //                        {
        //                            AddMainPageMarkBaInfoAction?.Invoke(curXmlInfo.GunID, curMark, (j + 1).ToString(), curMark.Radius, 2, curMark.Radius);
        //                            AddMainPageMarkInfoAction?.Invoke(curXmlInfo.GunID, curMark, (j + 1).ToString(), curMark.Radius, -1, 2);

        //                            ShowList(info.Value, !b_Clear);
        //                        }
        //                        // 此时说明该点不参与互锁逻辑，采用普通点的着色逻辑
        //                        else
        //                        {
        //                            List_Update.Remove(info.Value);
        //                            List_Update.Insert(0, info.Value);
        //                            if (needAddColor)
        //                            {
        //                                AddMainPageMarkBaInfoAction?.Invoke(curXmlInfo.GunID, curMark, (j + 1).ToString(), curMark.Radius, 1, curMark.Radius);
        //                                AddMainPageMarkInfoAction?.Invoke(curXmlInfo.GunID, curMark, (j + 1).ToString(), curMark.Radius, curXmlInfo.GunID, 2);
        //                            }
        //                        }
        //                    }

        //                checkSyncGroups:
        //                    // 如果当前没有新的示教点加入，则任意选取一个进行 syncGroup 相关的判定
        //                    info ??= List_Update.First();

        //                    if (syncGroup.HasRule(info.Value.gunID, info.Value.currentPos))
        //                    {
        //                        var others = syncGroup.GetOtherRuleItems(info.Value.gunID, info.Value.currentPos);
        //                        bool allFinished = true;
        //                        foreach (var other in others)
        //                        {
        //                            if (!finishedGunTechPairs.Contains((other.GunId, other.Id)))
        //                            {
        //                                // 当前同步组中存在尚未完成的任务
        //                                allFinished = false;
        //                                break;
        //                            }
        //                        }
        //                        // 当前同步组中的任务尚未完成，需要等待其他示教点完成
        //                        if (!allFinished)
        //                        {
        //                            Thread.Sleep(10);
        //                            continue;
        //                        }
        //                    }
        //                }

        //                if (List_Update[0].tightenResult == "OK")
        //                {
        //                    if (Param.b_savemsg)
        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 准备更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--OK");

        //                    bool b_temp = false;
        //                    if (b_Clear)
        //                    {
        //                        b_temp = true;
        //                        b_Clear = false;
        //                    }

        //                    ShowList(List_Update[0], b_temp);//更新主界面上列表框的拧紧结果，增加一行
        //                    if (Param.b_savemsg)
        //                    {
        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 已更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--OK");
        //                    }

        //                    LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点，已完成拧紧操作", true);

        //                    // 在无序模式下，使用 setFinishIdList 方法更新示教点信息
        //                    if (Param.IsDisorderMode)
        //                    {
        //                        // 当前新完成的示教点的序号
        //                        int newFinishedTech = List_Update[0].currentPos - 1;
        //                        int gunId = List_Update[0].gunID;
        //                        var finished = gunsTechPoints[gunId].finished;
        //                        //// 添加到已完成示教点列表
        //                        finished.Add(newFinishedTech);
        //                        setFinishIdList(finished.ToArray(), finished.Count, gunId);
        //                    }

        //                    if (Param.i_Mode != (int)TriggerMode.通讯控枪跳点 && Param.i_Mode != (int)TriggerMode.通讯不控枪跳点)//更新到下一个螺丝位置
        //                    {
        //                        GunStateViewModel gsv = new(List_Update[0].gunID.ToString());
        //                        OnGunStateCallBack?.Invoke("modify", List_Update[0].gunID, gsv);
        //                        State_Result[List_Update[0].gunID] = (int)StateResult.Wait;

        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}进入第{CurrPost[List_Update[0].gunID]}点的拧紧操作", true);

        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}更新下一拧紧信息");

        //                        SelectInfo(List_Update[0].gunID);
        //                        //更新picbox
        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}更新picbox图像");
        //                    }

        //                    ShowPicBox();
        //                    OKResultEvent?.Invoke(List_Update[0]);
        //                    if (prostate == ProState.Offset)
        //                    {
        //                        workFinish();
        //                        if (b_GunState[List_Update[0].gunID] && disableGun)
        //                        {
        //                            if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
        //                            {
        //                                Param.GunCommList[List_Update[0].gunID].Disable();
        //                            }
        //                            else
        //                            {
        //                                //if (Param.b_sever)
        //                                //    Send_Msg(0, "Close," + List_Update[0].GunID.ToString() + ",");
        //                                EnableGunEvent?.Invoke(List_Update[0].gunID, false);
        //                            }

        //                            b_GunState[List_Update[0].gunID] = false;
        //                        }
        //                        if (Param.OutputGunControlLog)
        //                        {
        //                            for (int i = 0; i < Param.GunCommList.Count; i++)
        //                            {
        //                                if (Param.GunCommList[i].GetCommuList().Count != 0)
        //                                    WriteDataListToExcel(Param.GunCommList[i].GetCommuList(), $"D:\\Log_File\\FlowTime{i}.xls");
        //                            }
        //                        }
        //                    }

        //                    List_bResult.Clear();
        //                }
        //                else if (List_Update[0].tightenResult == "NG")
        //                {
        //                    if (Param.b_savemsg)
        //                    {
        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 准备更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--NG");
        //                    }
        //                    if (Param.ShowNGList)
        //                    {
        //                        bool b_temp = false;
        //                        if (b_Clear)
        //                        {
        //                            b_temp = true;
        //                            b_Clear = false;
        //                        }
        //                        ShowList(List_Update[0], b_temp);//更新主界面上列表框的拧紧结果，增加一行
        //                    }
        //                    NGResultEvent?.Invoke(List_Update[0]);
        //                    if (Param.b_savemsg)
        //                    {
        //                        LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 已更新界面-电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点显示的List控件信息--NG");
        //                    }
        //                    LogHelper.Event_LogShow($"[work线程,{List_Update[0].gunID}] 主界面：电枪{List_Update[0].gunID}第{List_Update[0].currentPos}点的拧紧操作NG", true);
        //                }
        //                lock (objectUpdate)
        //                {
        //                    List_Update.RemoveAt(0);
        //                }
        //            }

        //            if (!GlobalData.publicData.b_Depth)
        //            {
        //                if (Param.BoolTime)
        //                {
        //                    bool b_EnableGun = false;
        //                    for (int ij = 0; ij < Param.IntTime; ij++)
        //                    {
        //                        if (b_Save == 1)
        //                        {
        //                            Thread.Sleep(1); //0.001秒
        //                            b_EnableGun = true;
        //                        }
        //                        else if (b_Save == -1)
        //                        {
        //                            b_EnableGun = false;
        //                            break;
        //                        }
        //                    }
        //                    if (b_EnableGun)
        //                    {
        //                        UpdateInfo updateTemp = new UpdateInfo();

        //                        updateTemp.tightenResult = "OK"; //状态
        //                        UpdateGunState(0, updateTemp.tightenResult);

        //                        updateTemp.gunID = 0;    //电枪
        //                                                 //updateTemp.d_toruqe = 0; //转矩
        //                                                 //updateTemp.d_angle = 0;  //角度
        //                                                 //updateTemp.resultX = _ptx;
        //                                                 //updateTemp.resultY = _pty;
        //                                                 //updateTemp.resultZ = _ptz;
        //                                                 //updateTemp.Curr_Num = int.Parse(str1[2]); //数量
        //                        updateTemp.currentPos = CurrPost[updateTemp.gunID];
        //                        List_Update.Clear();
        //                        List_Update.Add(updateTemp);
        //                    }
        //                }
        //            }

        //            Thread.Sleep(10);
        //        }
        //        catch (Exception ee)
        //        {
        //            LogHelper.Event_LogShow($"[work线程] ---------------工作逻辑线程出现异常：{ee}");
        //        }
        //    }
        //}


        public static void WriteDataListToCSV(List<ByteDataWithInfo> dataList, string filePath)
        {
            try
            {
                // 创建文件流并指定编码为 UTF-8（避免中文乱码）
                using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    // 写入表头
                    writer.WriteLine("Index,Time,CommuType,Data");

                    // 遍历 dataList，并将每个对象的属性写入 CSV 文件
                    foreach (var data in dataList)
                    {
                        // 将时间格式化为字符串
                        string timeString = data.time.ToString("yyyy-MM-dd HH:mm:ss.fff");

                        // 将数据写入 CSV 文件，并使用逗号分隔
                        writer.WriteLine($"{data.index},{timeString},{data.commuType},{Character_string_字符串.BytesToHexStr_转化为16进制显示(data.data)}");
                    }
                }

                LogHelper.Event_LogShow("数据成功写入文件：" + filePath);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("写入文件时出错：" + ex.Message);
            }
        }

        public static void WriteDataListToExcel(List<ByteDataWithInfo> dataList, string filePath)
        {
            try
            {
                // 创建新的 Excel 工作簿
                IWorkbook workbook = new HSSFWorkbook();
                // 创建工作表
                ISheet sheet = workbook.CreateSheet("FlowTime");

                // 写入表头
                IRow headerRow = sheet.CreateRow(0);
                headerRow.CreateCell(0).SetCellValue("螺丝编号");
                headerRow.CreateCell(1).SetCellValue("时间");
                headerRow.CreateCell(2).SetCellValue("完成的任务");
                headerRow.CreateCell(3).SetCellValue("交互数据");
                headerRow.CreateCell(4).SetCellValue("备注");
                headerRow.CreateCell(5).SetCellValue("唯一标识符");
                // 写入数据
                int rowIndex = 1;
                foreach (var data in dataList)
                {
                    IRow dataRow = sheet.CreateRow(rowIndex++);
                    if (data.index != -1)
                    {
                        dataRow.CreateCell(0).SetCellValue(data.index);
                    }
                    else
                    {
                        dataRow.CreateCell(0).SetCellValue("");
                    }
                    dataRow.CreateCell(1).SetCellValue(data.time.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    dataRow.CreateCell(2).SetCellValue(data.commuType.ToString());
                    string strdata = Character_string_字符串.BytesToHexStr_转化为16进制显示(data.data);
                    dataRow.CreateCell(3).SetCellValue(strdata);
                    string type = "";
                    switch ((strdata))
                    {
                        case "303032303030343330303130202020203030202000": type = "使能"; break;
                        case "303032303030343230303130202020203030202000": type = "不使能"; break;
                        default: type = ""; break;


                    }
                    //if(data.guid==data.time&&type!="")
                    //{
                    //    type += "加入队列";
                    //}
                    //else if(data.guid != data.guid && type != "")
                    //{
                    //    type += "发送";
                    //}
                    dataRow.CreateCell(4).SetCellValue(type);
                    if (data.guid != Guid.Empty)
                        dataRow.CreateCell(5).SetCellValue(data.guid.ToString());
                }

                // 将 Excel 数据写入文件
                using (FileStream fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                {
                    workbook.Write(fileStream);
                }

                LogHelper.Event_LogShow("数据成功写入文件：" + filePath);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("写入文件时出错：" + ex.Message);
            }
        }
        private void workFinish()
        {
            //if (Param.i_Mode == 5 && !instancePlcHZHY.TestResult)
            //{
            //    if (!instancePlcHZHY.TestResult)
            //    {
            //        instancePlcHZHY.SendTightenResult(true);
            //        LogHelper.Event_LogShow("[work线程," + List_Update[0].gunID.ToString() + "]" + " 发送流程结束信号NG到PLC", IsShowInUi: true);
            //    }
            //    else
            //    {
            //        instancePlcHZHY.SendTightenResult(false);
            //        LogHelper.Event_LogShow("[work线程," + List_Update[0].gunID.ToString() + "]" + " 发送流程结束信号OK到PLC", IsShowInUi: true);
            //    }
            //}

            b_Clear = true;
            b_Restart = false;
            GlobalData.publicData.b_Depth = true;
            //来料偏差按钮可用
            OnOffSetCallback?.Invoke(false, true);

            TightenFinishEvent?.Invoke();

            if (Param.IsBarcodeGun)
            {
                b_RevMsg = true;
            }

            LogHelper.Event_LogShow($"主界面：{Param.triggerMode}模式，等待开始作业信号……", IsShowInUi: true);
            //if (Param.interruptContinue == true)
            {
                Param.deviationCompleted = "0";
                Param.IniWrite("continue", "deviationCompleted", "0");
                ClearResToCsv();
            }

            if (Param.IsDisorderMode)
            {
                //for disorder mode
                for (int i = 0; i < gunsTechPoints.Count(); i++)
                {
                    gunsTechPoints[i].finished.Clear();
                }
                clearFinishIdList();
            }

        }
        private void ShowList(UpdateInfo updataTemp, bool b_Clear)
        {
            try
            {
                if (b_Clear)
                {
                    OnGunResultCallBack?.Invoke("clear", 0, null);

                    for (int ii = 0; ii < 4; ii++)
                    {
                        GunResultListNum[ii] = 0;
                    }
                }

                GunResultViewModel model = new();
                model.ID = updataTemp.currentPos;
                model.GunID = updataTemp.gunID.ToString();
                model.X = updataTemp.resultX.ToString("F3");
                model.Y = updataTemp.resultY.ToString("F3");
                model.Z = updataTemp.resultZ.ToString("F3");
                model.NMContent = updataTemp.resultTorque.ToString("F3");
                model.DegContent = updataTemp.resultAngle.ToString("F3");
                model.GunResult = updataTemp.tightenResult;
                //GunResultCollection?.Add(model);
                OnGunResultCallBack?.Invoke("add", 0, model);
                GunResultListNum[updataTemp.gunID]++;

                LogHelper.Event_LogShow($"ListView增加列，当前点{updataTemp.currentPos}  是否清除当前列表:{b_Clear}，model.X:{model.X}，model.Y:{model.Y}，model.Z:{model.Z}");

                string msg = $"{updataTemp.gunID},{updataTemp.currentPos},{updataTemp.resultTorque},{updataTemp.resultAngle},{updataTemp.resultX:0.00},{updataTemp.resultY:0.00},{updataTemp.resultZ:0.00},{updataTemp.tightenResult}";

                InsertResToDataBase(updataTemp);

                if (Param.interruptContinue == true)
                {
                    InsertResToCsv(updataTemp);//同时记录序号
                    if (updataTemp.tightenResult == "OK")
                    {
                        int num = updataTemp.gunID + 1;
                        Param.IniWrite("continue", "preNum" + num, updataTemp.currentPos.ToString()); //调用ParamLib库
                    }
                }
                else if (Param.CsvSave)
                {
                    InsertResToCsv(updataTemp);
                }
            }
            catch (Exception ee)
            {
                LogHelper.Event_LogShow("刷新数据时出错：" + ee.ToString(), true, LogLevel.Error);
            }
        }

        private void InsertResToDataBase(UpdateInfo updataTemp)
        {
            LogHelper.Event_LogShow("InsertResult, Param.bSQL: " + Param.bSQL);

            if (Param.bSQL)
            {
                try
                {
                    if (dbClient == null)
                    {
                        dbClient = DBClient.GetInstance();
                    }


                    Table_Info data = new Table_Info()
                    {
                        Project = Param.Project,
                        ProjectID = Param.productID,
                        Time = updataTemp.time,
                        GunID = updataTemp.gunID.ToString(),
                        ScrewID = updataTemp.currentPos,
                        Type = Str_Work[updataTemp.gunID].ToString(),
                        Toruqe = float.Parse(updataTemp.resultTorque.ToString()),
                        Angle = float.Parse(updataTemp.resultAngle.ToString()),
                        X = float.Parse(updataTemp.resultX.ToString("0.00")),
                        Y = float.Parse(updataTemp.resultY.ToString("0.00")),
                        Z = float.Parse(updataTemp.resultZ.ToString("0.00")),
                        Result = updataTemp.tightenResult,
                        Role = GlobalData.publicData.m_StrRole,
                        Name = GlobalData.publicData.m_StrName
                    };

                    var res = dbClient?.client?.Insertable(data).ExecuteCommand();

                    //string command = "insert into [Table_Info](Project,ProjectID,Time,gunID,SN,Type,Toruqe,Angle,X,Y,Z,Result,Role,Name)values ('" + Param.Project + "','" + Param.productID + "','" + DateTime.Now.ToString("yyyy'-'MM'-'dd' 'HH':'mm':'ss") + "','" + updataTemp.gunID.ToString() + "','" + updataTemp.currentPos.ToString() + "','" + Str_Work[updataTemp.gunID].ToString() + "','" + updataTemp.d_toruqe.ToString() + "','" + updataTemp.d_angle.ToString() + "','" + updataTemp.X.ToString("0.00") + "','" + updataTemp.Y.ToString("0.00") + "','" + updataTemp.Z.ToString("0.00") + "','" + updataTemp.str_Result + "','" + GlobalData.publicData.m_StrRole + "','" + GlobalData.publicData.m_StrName + "')";

                    //var res = dbClient?.client?.Ado.ExecuteCommand(command);

                    //db?.ExecuteNonQuery(command);

                    LogHelper.Event_LogShow("数据添加成功", true);
                    return;
                }
                catch (Exception ex)
                {
                    Param.OnShowMessageBoxCallBack("添加数据出错，请确认数据库连接");
                    LogHelper.Event_LogShow("添加数据时出错：" + ex.ToString(), true, LogLevel.Error);

                    return;
                }
            }
        }


        public void InsertResToCsv(UpdateInfo updataTemp)
        {
            //生成csv
            if (Param.csvPath != "")
            {
                try
                {
                    Encoding encoding = Encoding.UTF8;

                    LogHelper.Event_LogShow("开始生成csv");

                    var csvPath = Param.csvPath;
                    if (!Directory.Exists(csvPath))
                    {
                        Directory.CreateDirectory(csvPath);
                    }

                    string path = csvPath + "\\" + DateTime.Now.ToString("yyyy");
                    if (!Directory.Exists(path))
                    {
                        Directory.CreateDirectory(path);
                    }

                    path = path + "\\" + DateTime.Now.ToString("MM");
                    if (!Directory.Exists(path))
                    {
                        Directory.CreateDirectory(path);
                    }

                    path = path + "\\" + DateTime.Now.ToString("dd");
                    if (!Directory.Exists(path))
                    {
                        Directory.CreateDirectory(path);
                    }

                    var filePath = path + "\\" + Param.productID + ".csv";
                    LogHelper.Event_LogShow("csv path:" + filePath);
                    if (!File.Exists(filePath))
                    {
                        File.AppendAllText(filePath, "Project,ProjectID,Time,GunID,ScrewID,Type,Torque,Angle,X,Y,Z,Result,Role,Name" + "\n", encoding);
                    }

                    string Separator = ",";
                    File.AppendAllText(filePath, Param.Project + Separator + Param.productID + Separator
                                       + DateTime.Now.ToString("yyyy'-'MM'-'dd' 'HH':'mm':'ss") + Separator
                                       + updataTemp.gunID.ToString() + Separator + updataTemp.currentPos.ToString() + Separator
                                       + Str_Work[updataTemp.gunID].ToString() + Separator
                                       + updataTemp.resultTorque.ToString("F3") + Separator
                                       + updataTemp.resultAngle.ToString("F3") + Separator
                                       + updataTemp.resultX.ToString("F3") + Separator
                                       + updataTemp.resultY.ToString("F3") + Separator
                                       + updataTemp.resultZ.ToString("F3") + Separator
                                       + updataTemp.tightenResult + Separator
                                       + GlobalData.publicData.m_StrRole + Separator
                                       + GlobalData.publicData.m_StrName + "\n", encoding);

                    LogHelper.Event_LogShow("csv添加成功", true);

                    //将当前文件复制到c盘下，lastData
                    string targetPath = Path.Combine(Param.configPath, "lastData.csv");
                    FileInfo file = new FileInfo(filePath);
                    if (!file.Exists)
                    {
                        File.AppendAllText(targetPath, "Project,ProjectID,Time,gunID,SN,Type,Toruqe,Angle,X,Y,Z,Result,Role,Name" + "\n", encoding);
                        ////true 为覆盖已存在的同名文件，false 为不覆盖
                        //file.CopyTo(targetPath, true);
                    }
                    File.AppendAllText(targetPath, Param.Project + Separator + Param.productID + Separator
                                       + DateTime.Now.ToString("yyyy'-'MM'-'dd' 'HH':'mm':'ss") + Separator
                                       + updataTemp.gunID.ToString() + Separator + updataTemp.currentPos.ToString() + Separator
                                       + Str_Work[updataTemp.gunID].ToString() + Separator
                                       + updataTemp.resultTorque.ToString("F3") + Separator
                                       + updataTemp.resultAngle.ToString("F3") + Separator
                                       + updataTemp.resultX.ToString("F3") + Separator
                                       + updataTemp.resultY.ToString("F3") + Separator
                                       + updataTemp.resultZ.ToString("F3") + Separator
                                       + updataTemp.tightenResult + Separator
                                       + GlobalData.publicData.m_StrRole + Separator
                                       + GlobalData.publicData.m_StrName + "\n", encoding);

                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("导出csv数据时出错：" + ex.ToString(), true, LogLevel.Error);
                }
            }
        }

        public void ClearResToCsv()
        {
            string targetPath = Path.Combine(Param.configPath, "lastData.csv");

            try
            {
                if (File.Exists(targetPath))
                {
                    // 使用 StreamWriter 打开文件并将其内容清空
                    using (StreamWriter sw = new StreamWriter(targetPath, false))
                    {
                        sw.Flush();
                    }

                    LogHelper.Event_LogShow("csv文件已经清空");
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("csv文件清空失败");
            }
        }
        public void UpdateAllCameraParam()
        {
            if (device_offline == true)
                return;
            bool b_image_thread = false, b_tech_thread = false, b_work_thread = false;
            if (b_image_thread_start)
            {
                b_image_thread = b_image_thread_start;
                b_image_thread_start = false;
            }

            if (b_tech_thread_start)
            {
                b_tech_thread = b_tech_thread_start;
                b_tech_thread_start = false;
            }

            if (b_work_thread_start)
            {
                b_work_thread = b_work_thread_start;
                b_work_thread_start = false;
            }
            for (int i = 0; i < Param.CamNum; i++)
            {
                setCamCoef(Param.CamList[i].GainValue, Param.CamList[i].AlogGain, Param.CamList[i].Exposure, i);
                setColorCamCoef(Convert.ToInt32(Param.CamList[i].Color_Auto_Exp), Param.CamList[i].Color_AlogGain, Param.CamList[i].Color_R_Gain, Param.CamList[i].Color_G_Gain, Param.CamList[i].Color_B_Gain, Param.CamList[i].Color_Exp, i);
            }
            b_image_thread_start = b_image_thread;
            b_tech_thread_start = b_tech_thread;
            b_work_thread_start = b_work_thread;
        }

        public void UpdateLocateParam()
        {

            setFloodlightFlag(Param.IsFloodlight);
            setFloodlightCoef(Param.fps, Param.durationtime);

            setRectifyCoef(Param.rectifyCoef);
            setMarkBoardType(Param.markBoardType);

            if (Param.markBoardType == 1)
            {
                setLocationMedianFilter(Param.locationMedianFilter);
            }
            initCalib();

            setPosePlaneCoef(Param.calib_Pram.ThreshValue_H_MIN, Param.calib_Pram.ThreshValue_H, Param.calib_Pram.ThreshValue_L, Param.calib_Pram.Round, Param.calib_Pram.Area, Param.calib_Pram.Radius, Param.calib_Pram.Find, Param.calib_Pram.Delta, Param.calib_Pram.Value);
            setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis, Param.calib_Pram.FilterClosest3DPointDis,
        Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin, Param.calib_Pram.ThetaMax,
        Param.calib_Pram.Filter3DCulsterDis);
            setLocationCoef(Param.markBoardHeight);
            setDepthField(Param.markBoardDepthField);
        }
        public void updatecameraParam()
        {
            LogHelper.Event_LogShow("相机被更新", true, TsLib.LogLevel.Info, isHighLight: true);
            bool sameSn = allSn.SequenceEqual(Param.CamList.Select(t => t.CamSn));
            if (!device_offline || !sameSn)   //不同sn强制再次连一遍，以防sn变了但是连接的是上次的sn
            {
                device_offline = true;
                preoffline = true;

                OnStartCallback?.Invoke(false, device_offline);
                checkFlag = false;

                //monitorEvent.Set();
                AutoResetEventClass.SetEvent();
            }
        }
        public bool preoffline = false;
        public bool checkFlag;
        public bool blockMonitor;
        public Action monitorInSetParamCallBack;
        List<string> allSn = new List<string>();
        public object searchCameraLock = new object();
        public void Monitor()
        {
            while (!b_monitor_thread_exit)
            {
                if (b_monitor_thread_exit) break;

                bool closeDone = false;
                //monitorEvent.WaitOne();
                AutoResetEventClass.WaitForEvent();
                if (b_monitor_thread_exit) break;

                LogHelper.Event_LogShow("相机监控线程被激活", IsShowInUi: true, isHighLight: true);

                int exit = 0;
                checkFlag = true;
                allSn.Clear();
                for (int i = 0; i < Param.CamNum; i++)
                {
                    allSn.Add(Param.CamList[i].CamSn);
                }
                try
                {
                    do
                    {
                        if (b_monitor_thread_exit) break;

                        if (b_image_thread_start)
                        {
                            b_image_thread_start = false;
                        }

                        if (b_tech_thread_start)
                        {
                            b_tech_thread_start = false;
                        }

                        if (b_work_thread_start)
                        {
                            b_work_thread_start = false;
                        }
                        if (blockMonitor)
                            continue;
                        int ret = 0;
                        //if (!closeDone)              //打开失败时需要再次关闭相机才能正常打开，重复关闭也不会影响，所以不用判断closeDone
                        {
                            lock (searchCameraLock)
                            {
                                ret = closeCam();
                            }
                            if (ret != 0)
                            {
                                LogHelper.Event_LogShow("关闭相机失败,错误代码: " + ret, IsShowInUi: false, LogLevel.Error);
                            }
                            else
                            {
                                closeDone = true;
                            }

                            if (b_StartBtnEnable)
                            {
                                b_StartBtnEnable = false;
                                OnStartCallback?.Invoke(false, device_offline);
                            }
                        }
                        //initCam();
                        byte[] snList = new byte[120 * 50];
                        int[] snCount = new int[1];
                        int[] camStatus = new int[100];
                        List<string> camList = new List<string>();
                        lock(searchCameraLock)
                        {
                            LogHelper.Event_LogShow("重新刷新相机列表", IsShowInUi: true, isHighLight: true);
                            ret = Param.searchDeviceList(snList, snCount, Param.IsShowCameraStatus, camStatus);
                        }
                        if (ret == 0)
                        {
                            for (int i = 0; i < snCount[0]; i++)
                            {

                                byte[] sn = new byte[12];
                                for (int n = 0; n < 12; n++)
                                {
                                    sn[n] = snList[i * 12 + n];
                                }

                                string str = System.Text.Encoding.ASCII.GetString(sn);
                                camList.Add(str);
                            }
                        }
                        else
                        {
                            LogHelper.Event_LogShow("搜索相机失败", IsShowInUi: true, isHighLight: true);
                            Thread.Sleep(50);
                            continue;
                        }
                        bool canConnect = false;
                        char[] camSN = new char[Param.CamNum * 12];
                        for (int i = 0; i < Param.CamNum; i++)
                        {
                            if (camList.Exists(t => t == Param.CamList[i].CamSn))
                            {
                                if (!IsCameraSN(Param.CamList[i].CamSn))
                                {
                                    return;
                                }

                                char[] sn = Param.CamList[i].CamSn.ToCharArray();

                                for (int n = 0; n < 12; n++)
                                {
                                    camSN[i * 12 + n] = sn[n];
                                }

                                canConnect = true;
                            }
                            else
                            {
                                LogHelper.Event_LogShow("搜索不到对应的相机sn", IsShowInUi: true, isHighLight: true);
                                Thread.Sleep(10);
                                canConnect = false;
                                break;
                            }
                        }

                        if (canConnect)
                        {
                            CallbackDelegate cb = new CallbackDelegate(Event_Callback_From_Camera);
                            GCHandle.Alloc(cb);

                            LogHelper.Event_LogShow("相机连接中断，正在重新初始化......", IsShowInUi: true, isHighLight: true);
                            lock (searchCameraLock)
                            {
                                exit = openCam(camSN, Param.CamNum);
                            }
                            LogHelper.Event_LogShow("打开相机结果：" + exit, IsShowInUi: true, isHighLight: true);
                            if (exit == 1001)
                            {
                                LogHelper.Event_LogShow("主界面：相机型号错误！", true, LogLevel.Error);
                                exit = 0;
                            }
                            else if (exit == 1 || exit == 0)
                            {
                                IntPtr userdata = Marshal.AllocHGlobal(100);
                                setCamCallBack(camSN, cb, userdata);

                                //initCalib();

                                //if (!b_StartBtnEnable)
                                {
                                    b_Init = true;
                                    if (!AutoResetEventClass.isEventSet)
                                        preoffline = false;
                                    OnStartCallback?.Invoke(true, device_offline);
                                    b_StartBtnEnable = true;
                                    if (DoStart())
                                    {
                                        checkFlag = false;
                                        if (!AutoResetEventClass.isEventSet)
                                            device_offline = false;

                                        UpdateAllCameraParam();

                                        if (updatetechstart() == true)
                                        {
                                            b_tech_thread_start = true;
                                            b_saveDepth = false;
                                        }

                                        LogHelper.Event_LogShow("相机重新初始化已完成", IsShowInUi: true, isHighLight: true);
                                    }
                                    else //if (!LoadData())
                                    {
                                        checkFlag = false;
                                        if (!AutoResetEventClass.isEventSet)
                                            device_offline = false;

                                        UpdateAllCameraParam();

                                        if (updatetechstart() == true)
                                        {
                                            b_tech_thread_start = true;
                                            b_saveDepth = false;
                                        }
                                        OnStartCallback?.Invoke(false, device_offline);
                                        b_StartBtnEnable = false;
                                        LogHelper.Event_LogShow("相机重新初始化已完成", IsShowInUi: true, isHighLight: true);
                                    }

                                    UpdateLocateParam();
                                }

                                closeDone = false;
                                monitorFinish?.Invoke(true);
                            }
                        }

                        Thread.Sleep(10);

                    } while (checkFlag);
                }
                catch (Exception e)
                {
                    LogHelper.Event_LogShow(e.Message, LogLevel.Error);
                }
            }
        }

        //循环求平均示教点坐标
        public void Work_Tech()
        {
            try 
            {
                while (!b_tech_thread_exit)
                {
                    string _state = "";
                    string _currPost = "";
                    try
                    {
                        if (b_TechWrite)
                        {
                            //StreamWriter sw = null;
                            //string filePath = "D:\\示教.txt";
                            //sw = new StreamWriter(filePath, true, System.Text.Encoding.UTF8);
                            //sw.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss:fff") + "：" + "--------第" + i_CurrPost.ToString() + "点------" + "\t");                        
                            tempPointInfo.Index = i_CurrPost;
                            tempPointInfo.X = 0;
                            tempPointInfo.Y = 0;
                            tempPointInfo.Z = 0;
                            tempPointInfo.CamX = 0;
                            tempPointInfo.CamY = 0;
                            tempPointInfo.CamZ = 0;
                            tempPointInfo.BoardHeight = getBoardHeight();
                            int num = 0;
                            for (int i = 0; i < ListPointAgv.Count(); i++)
                            {
                                if (ListPointAgv[i].Index >= 0)
                                {
                                    if (!(ListPointAgv[i].X == 0 && ListPointAgv[i].Y == 0 && ListPointAgv[i].Z == 0))
                                    {
                                        tempPointInfo.CamID = ListPointAgv[i].CamID;
                                        tempPointInfo.X = ListPointAgv[i].X + tempPointInfo.X;
                                        tempPointInfo.Y = ListPointAgv[i].Y + tempPointInfo.Y;
                                        tempPointInfo.Z = ListPointAgv[i].Z + tempPointInfo.Z;
                                        tempPointInfo.CamX = ListPointAgv[i].CamX + tempPointInfo.CamX;
                                        tempPointInfo.CamY = ListPointAgv[i].CamY + tempPointInfo.CamY;
                                        tempPointInfo.CamZ = ListPointAgv[i].CamZ + tempPointInfo.CamZ;

                                        num++;
                                    }
                                }

                                if (i == ListPointAgv.Count - 1 && num != 0)
                                {
                                    tempPointInfo.X = tempPointInfo.X / num;
                                    tempPointInfo.Y = tempPointInfo.Y / num;
                                    tempPointInfo.Z = tempPointInfo.Z / num;
                                    tempPointInfo.CamX = tempPointInfo.CamX / num;
                                    tempPointInfo.CamY = tempPointInfo.CamY / num;
                                    tempPointInfo.CamZ = tempPointInfo.CamZ / num;
                                }

                                LogHelper.ShowRXMsg($"{i_CurrPost}点示教结果：{ListPointAgv[i].Index:0.00}  X = {ListPointAgv[i].X:0.00} Y={ListPointAgv[i].Y:0.00} Z={ListPointAgv[i].Z:0.00}");
                                if (Param.b_savemsg)
                                {
                                    LogHelper.Event_LogShow($"{i_CurrPost}点 第{i}张示教结果：{ListPointAgv[i].Index}  X = {ListPointAgv[i].X:0.00} Y = {ListPointAgv[i].Y:0.00} Z = {ListPointAgv[i].Z:0.00}");
                                }
                            }

                            if (tempPointInfo.X == 0 && tempPointInfo.Y == 0 && tempPointInfo.Z == 0)
                            {
                                _state = "NG";
                                LogHelper.Event_LogShow("示教结果出错：结果全为0，请做检查后再重新示教", true, LogLevel.Error);
                            }
                            else
                            {
                                LogHelper.Event_LogShow($"{i_CurrPost}点 示教平均结果：X={tempPointInfo.X} Y={tempPointInfo.Y} Z={tempPointInfo.Z}", true);

                                bool b_is = true;
                                if (List_TechInfo.Info_Work.Count == 0)
                                {
                                    b_is = true;
                                }
                                else if (List_TechInfo.Info_Work.Count > 0 && Param.TechDoubleCheck)
                                {
                                    for (int i = 0; i < List_TechInfo.Info_Work.Count; i++)
                                    {
                                        if (List_TechInfo.Info_Work[i].Index != i_CurrPost)
                                        {
                                            double d = Math.Sqrt((tempPointInfo.X - List_TechInfo.Info_Work[i].X) * (tempPointInfo.X - List_TechInfo.Info_Work[i].X) + (tempPointInfo.Y - List_TechInfo.Info_Work[i].Y) * (tempPointInfo.Y - List_TechInfo.Info_Work[i].Y) + (tempPointInfo.Z - List_TechInfo.Info_Work[i].Z) * (tempPointInfo.Z - List_TechInfo.Info_Work[i].Z));
                                            if (d < i_OffSet)
                                            {
                                                b_is = false;
                                            }
                                        }
                                    }
                                }

                                if (b_is)
                                {
                                    bool b_t = false;
                                    for (int i = 0; i < ListTechPoint.Count; i++)
                                    {
                                        if (ListTechPoint[i].Index == i_CurrPost)
                                        {
                                            ListTechPoint[i] = tempPointInfo;
                                            b_t = true;
                                        }
                                    }
                                    if (!b_t)
                                    {
                                        ListTechPoint.Add(tempPointInfo);
                                    }

                                    bool b_temp = Write_Info();
                                    if (b_temp)
                                    {
                                        if (i_CurrPost < i_SumNum)
                                        {
                                            i_CurrPost++;
                                        }
                                        else
                                        {
                                            i_CurrPost = 1;
                                            LogHelper.Event_LogShow("示教界面：示教已完成", true);
                                            autofinish = true;
                                        }
                                        _currPost = i_CurrPost.ToString();
                                    }

                                    _state = "OK";
                                }
                                else
                                {
                                    LogHelper.ShowRXMsg("标定的点位置信息与上一点的位置信息接近，且小于允许偏差，请检查后再操作", LogLevel.Warn);
                                    _state = "NG";
                                }

                                b_TechChange = false;
                            }

                            b_TechWrite = false;

                            OnTechCallback?.Invoke(true, _state, _currPost);
                        }

                        Thread.Sleep(10);
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Event_LogShow("示教报错：" + ex.ToString());
                        _state = "NG";
                        autofinish = true;
                        OnTechCallback?.Invoke(true, _state, _currPost);
                    }
                }
            }
            catch(Exception ex) 
            {
                LogHelper.Event_LogShow($"开始示教取值出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }
        }
        private bool StartCam()
        {
            try
            {
                b_tech_thread_fetch_exit = false;

                if (getTrackThread == null)
                {
                    getTrackThread = new Thread(Cam_Fetch);
                    getTrackThread.Start();
                }
                //if (tabControl1.SelectedIndex == 1)
                //{
                LogHelper.ShowRXMsg("已打开相机，开始采集图像！");
                //}
                //else if (tabControl1.SelectedIndex == 2)
                //{
                //ShowRXMsg(richTextBox_Cam, "已打开相机，开始采集图像！");
                //}
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                //if (tabControl1.SelectedIndex == 1)
                //{
                LogHelper.ShowRXMsg("打开相机报错：" + ex.ToString());
                //}
                //else if (tabControl1.SelectedIndex == 2)
                //{
                //ShowRXMsg(richTextBox_Cam, "打开相机报错：" + ex.ToString());
                //}

                //b_StartCam = false;
                return false;
            }
            return true;
        }
        private bool StopCam()
        {
            if (!b_tech_thread_fetch_exit)
            {
                b_tech_thread_fetch_exit = true;

                if (getTrackThread != null)
                {
                    LogHelper.Event_LogShow("主界面：getTrackThread state " + getTrackThread.ThreadState);

                    if (getTrackThread.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                    {
                        getTrackThread.Join(2000);
                    }

                    LogHelper.Event_LogShow("主界面：getTrackThread join out");

                    getTrackThread = null;

                    LogHelper.Event_LogShow("关闭相机Cam_Fetch线程：");
                }
            }
            return true;
        }
        private bool StartImageThread()
        {
            try
            {
                b_image_thread_fetch_exit = false;

                if (ImgThread == null)
                {
                    ImgThread = new Thread(ImgPro);
                    ImgThread.Start();

                    LogHelper.Event_LogShow("主界面：图像处理线程已开启", IsShowInUi: true);
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                LogHelper.ShowRXMsg("启动图像处理线程报错：" + ex.ToString());

                return false;
            }

            return true;
        }
        private async Task<bool> StopImageThread()
        {
            if (!b_image_thread_fetch_exit)
            {
                b_image_thread_fetch_exit = true;

                if (ImgThread != null)
                {
                    LogHelper.Event_LogShow("主界面：ImgThread state " + ImgThread.ThreadState);

                    if (ImgThread.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                    {
                        await Task.Run(() =>
                        {
                            ImgThread.Join();
                        });
                    }

                    LogHelper.Event_LogShow("主界面：ImgThread join out");

                    ImgThread = null;

                    LogHelper.Event_LogShow("主界面：已关闭工作逻辑线程", IsShowInUi: true);
                }
            }

            return true;
        }
        private bool StartWorkThread()
        {
            try
            {
                b_work_thread_fetch_exit = false;

                if (WorkThread == null)
                {
                    WorkThread = new Thread(Work);
                    WorkThread.Start();

                    LogHelper.Event_LogShow("主界面：工作逻辑线程已开启", IsShowInUi: true);
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                LogHelper.Event_LogShow("启动工作逻辑线程报错：" + ex.ToString(), IsShowInUi: true);

                return false;
            }

            return true;
        }
        private async Task<bool> StopWorkThread()
        {
            if (!b_work_thread_fetch_exit)
            {
                b_work_thread_fetch_exit = true;

                if (WorkThread != null)
                {
                    LogHelper.Event_LogShow("主界面：WorkThread state " + WorkThread.ThreadState);

                    if (WorkThread.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                    {
                        await Task.Run(() =>
                        {
                            WorkThread.Join();
                        });
                    }

                    LogHelper.Event_LogShow("主界面：WorkThread join out");

                    WorkThread = null;

                    LogHelper.Event_LogShow("主界面：已关闭工作逻辑线程", IsShowInUi: true);
                }
            }
            return true;
        }

        public bool SetMonitorEvent()
        {
            //monitorEvent.Set();
            AutoResetEventClass.SetEvent();
            return true;
        }

        private bool StartMonitorThread()
        {
            try
            {
                b_monitor_thread_exit = false;

                if (MonitorThread == null)
                {
                    MonitorThread = new Thread(Monitor);
                    MonitorThread.Start();

                    LogHelper.Event_LogShow("主界面：监控线程已开启", IsShowInUi: true);
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                LogHelper.ShowRXMsg("启动监控线程报错：" + ex.ToString());
                return false;
            }

            return true;
        }
        private bool StopMonitorThread()
        {
            b_monitor_thread_exit = true;
            //monitorEvent.Set();
            AutoResetEventClass.SetEvent();

            if (MonitorThread != null)
            {
                if (MonitorThread.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                {
                    MonitorThread.Join(200);
                }

                MonitorThread = null;

                LogHelper.Event_LogShow("主界面：已关闭监控线程线程", IsShowInUi: true);
            }

            return true;
        }
        #endregion main thread

        #region for server

        //TCPServer server;
        //// bool b_sever = false;
        //private void StartSever(string ip, int port)
        //{
        //    server = new TCPServer(ip, port);
        //    server.Start();

        //    LogHelper.Event_LogShow("服务器已启动，IP:" + ip + string.Format("端口号：{0}", port), true);
        //}
        //int severNum = 0;
        //private void GetClientCount(string count)
        //{
        //    try
        //    {
        //        LogHelper.Event_LogShow("服务器连接" + string.Format("客户端数量：{0}", int.Parse(count)), IsShowInUi: true);

        //        severNum = int.Parse(count);
        //    }
        //    catch
        //    {
        //    }
        //}
        //private void ReceviedData(Socket temp, byte[] msg)
        //{
        //    try
        //    {
        //        string ip = ((IPEndPoint)temp.RemoteEndPoint).Address.ToString();
        //        string port = ((IPEndPoint)temp.RemoteEndPoint).Port.ToString();
        //        string str_msg = System.Text.Encoding.ASCII.GetString(msg).TrimEnd('\0');

        //        LogHelper.Event_LogShow("服务器接收到：" + string.Format("IP：{0}-端口：{1}=>发来消息：{2}", ip, port, str_msg));

        //        if (Param.i_Mode >= 2)
        //        {
        //            string[] list_msg = str_msg.Split(',');
        //            if (list_msg.Length >= 2)
        //            {
        //                if (Param.i_Mode == 3 && (list_msg[0] == "OK" || list_msg[0] == "NG"))
        //                {
        //                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
        //                    {
        //                        if ((Convert.ToInt32(list_msg[1]) - 1) == List_TechXMLInfo[i].gunID)
        //                        {
        //                            if (GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].b_StartWork)
        //                            {
        //                                GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].b_Result = true;
        //                                GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].str_Result = list_msg[0];

        //                                LogHelper.Event_LogShow("---客户端反馈电枪" + List_TechXMLInfo[i].GunID.ToString() + "--结果信号：" + GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].str_Result + "----");
        //                            }
        //                            else
        //                            {
        //                                GlobalData.publicData.list_GunResult[Gun_Commu.GunID].b_Result = false;
        //                                GlobalData.publicData.list_GunResult[Gun_Commu.GunID].str_Result = "";

        //                                LogHelper.Event_LogShow("  由于到位信号为false，电枪" + Gun_Commu.GunID.ToString() + "--反馈结果设为空；");
        //                            }
        //                        }
        //                    }
        //                }
        //                else if (Param.i_Mode == 2 && (list_msg[0] == "OK" || list_msg[0] == "NG"))
        //                {

        //                }
        //                else if (Param.i_Mode == 4 && (list_msg[0] == "OK" || list_msg[0] == "NG"))
        //                {
        //                    if (list_msg[0] == "NG" && list_msg[1] != "" && list_msg[2] != "")
        //                    {
        //                        string str_sql = "select * from Table_Info where ProjectID = '" + Param.Project + "' and GunID = '" + list_msg[1] + "' and SN = '" + list_msg[2] + "'";
        //                        db.Execute(str_sql);
        //                        bool b_check = db?.sdr?.Read() ?? false;
        //                        if (!b_check)
        //                        {
        //                            LogHelper.Event_LogShow("  没有你要查找的产品ID记录--SQL", IsShowInUi: true);

        //                            db?.Close();
        //                        }
        //                        else
        //                        {
        //                            string project_id = "";
        //                            string x_value = "";
        //                            string y_value = "";
        //                            string z_value = "";
        //                            string gun_id = "";
        //                            string toruqe_value = "";
        //                            string angle_value = "";
        //                            string result_value = "";
        //                            string current_id = "";

        //                            while (db.sdr.Read())
        //                            {
        //                                project_id = db.sdr["ProjectID"].ToString().Trim();
        //                                x_value = db.sdr["X"].ToString().Trim();
        //                                y_value = db.sdr["Y"].ToString().Trim();
        //                                z_value = db.sdr["Z"].ToString().Trim();
        //                                gun_id = db.sdr["GunID"].ToString().Trim();
        //                                toruqe_value = db.sdr["Toruqe"].ToString().Trim();
        //                                angle_value = db.sdr["Angle"].ToString().Trim();
        //                                result_value = db.sdr["Result"].ToString().Trim();
        //                                current_id = db.sdr["SN"].ToString().Trim();
        //                            }
        //                            db?.Close();

        //                            if (Param.b_sever)
        //                            {
        //                                Send_Msg(0, project_id + "," + x_value + "," + y_value + "," + z_value + "," + gun_id + "," +
        //                                             toruqe_value + "," + angle_value + "," + result_value + "," + current_id);

        //                                LogHelper.Event_LogShow("  重新发送产品记录", IsShowInUi: true);
        //                            }
        //                        }
        //                    }
        //                }
        //                else
        //                {
        //                    if (list_msg[1] != Param.Project)
        //                    {
        //                        if (GlobalData.publicData.b_Start)
        //                        {
        //                            DoStop();
        //                        }
        //                        Param.Project = list_msg[1];
        //                        LogHelper.Event_LogShow("已加载项目：" + Param.Project);

        //                        bool b_temp = LoadData();
        //                        if (!b_temp)
        //                        {
        //                            LogHelper.Event_LogShow("主界面：加载工程，读取示教数据失败！", true);

        //                            b_StartBtnEnable = false;
        //                            OnStartCallback?.Invoke(false, device_offline);
        //                        }
        //                        else
        //                        {
        //                            b_StartBtnEnable = true;
        //                            OnStartCallback?.Invoke(true, device_offline);
        //                            if (!GlobalData.publicData.b_Start)
        //                            {
        //                                DoStart();
        //                            }
        //                        }
        //                    }

        //                    if (Param.i_Mode == 4)
        //                    {
        //                        if (list_msg[3] != null)
        //                        {
        //                            //int pSet_id = Convert.ToInt32(list_msg[2]);
        //                            //if (pSet_id >= 0)
        //                            //{
        //                            //    for (int i = 0; i < List_xiaBiao.Count; i++)
        //                            //    {
        //                            //        if (Pset[List_xiaBiao[i].Gun_ID] != pSet_id)
        //                            //        {
        //                            //            if (List_xiaBiao[i].Gun_ID == 0 && !ListGun[0].b_Com)
        //                            //                commu0.SwitchPset(pSet_id.ToString());
        //                            //            else if (List_xiaBiao[i].Gun_ID == 1 && !ListGun[1].b_Com)
        //                            //                commu1.SwitchPset(pSet_id.ToString());
        //                            //            else if (List_xiaBiao[i].Gun_ID == 2 && !ListGun[2].b_Com)
        //                            //                commu2.SwitchPset(pSet_id.ToString());
        //                            //            else if (List_xiaBiao[i].Gun_ID == 3 && !ListGun[3].b_Com)
        //                            //                commu3.SwitchPset(pSet_id.ToString());
        //                            //            LogHelper.Event_LogShow("电枪" + List_xiaBiao[i].Gun_ID.ToString() + "  切换电枪程序:" + pSet_id.ToString());
        //                            //        }
        //                            //        Pset[List_xiaBiao[i].Gun_ID] = pSet_id;
        //                            //        ShowMsg("lbModel" + List_xiaBiao[i].Gun_ID.ToString(), "P-" + pSet_id.ToString(), Color.LightSkyBlue);
        //                            //    }
        //                            //}
        //                        }
        //                        else
        //                        {
        //                            LogHelper.Event_LogShow("主界面：没有收到程序号！", true);

        //                        }
        //                    }

        //                    if (list_msg[0] != null)
        //                    {
        //                        int sum = 0;
        //                        for (int i = 0; i < List_TechXMLInfo.Count; i++)
        //                            sum = List_TechXMLInfo[i].Pre_SumNum + List_TechXMLInfo[i].SumNum + sum;
        //                        if (sum == Convert.ToInt32(list_msg[2]))
        //                        {
        //                            if (GlobalData.publicData.b_Depth)
        //                            {
        //                                if (prostate == ProState.Offset)
        //                                {
        //                                    UpdateLabelContentAction?.Invoke(list_msg[0], null);
        //                                    LogHelper.Event_LogShow("主界面：收到新产品ID：" + list_msg[0], true);
        //                                    DoOffset();
        //                                }
        //                            }
        //                            else
        //                            {
        //                                LogHelper.Event_LogShow("主界面：上一轮数据还未进行完成，请待完成后客户端再发数据；", true);

        //                            }
        //                        }
        //                        else
        //                        {
        //                            LogHelper.Event_LogShow("主界面：收到Old产品ID：" + list_msg[0] + " 螺丝总数：" + sum.ToString() + " ，已打完螺丝总数为：" + list_msg[2], true);
        //                            ReTighten();
        //                            UpdateLabelContentAction?.Invoke(list_msg[0], null);

        //                        }
        //                    }
        //                }
        //            }
        //            else
        //            {
        //                LogHelper.Event_LogShow("服务器接收到：无效的数据");

        //            }
        //        }
        //    }
        //    catch
        //    {
        //    }
        //}
        //List<string> StateInfoList = new List<string>();
        //private void StateInfoData(string msg, EnumClass.SocketState state)
        //{
        //    try
        //    {
        //        StateInfoList.Add(string.Format("状态消息：{0}", msg));
        //        LogHelper.Event_LogShow("服务器" + string.Format("状态消息：{0}", msg));

        //    }
        //    catch
        //    {
        //    }
        //}
        //List<string> ErrorMsgList = new List<string>();
        //private void ErrorMsgData(string msg)
        //{
        //    try
        //    {
        //        ErrorMsgList.Add(string.Format("错误消息：{0}", msg));
        //        LogHelper.Event_LogShow("服务器" + string.Format("错误消息：{0}", msg), true);


        //        if (msg == "远程主机强迫关闭了一个现有的连接。")
        //        {
        //            if (ClientList.Count > 0)
        //            {
        //                ClientList.RemoveAt(0);
        //            }
        //            Param.b_sever = false;
        //        }
        //    }
        //    catch
        //    {
        //    }
        //}
        //List<string> ClientList = new List<string>();
        //private void AddClient(Socket temp)
        //{
        //    try
        //    {
        //        string ip = ((IPEndPoint)temp.RemoteEndPoint).Address.ToString();
        //        string port = ((IPEndPoint)temp.RemoteEndPoint).Port.ToString();
        //        ClientList.Add(string.Format("{0}:{1}", ip, port));
        //        Param.b_sever = true;

        //        LogHelper.Event_LogShow("客户端连接到服务器，" + string.Format("客户端IP：{0}--端口：{1}", ip, port), true);
        //    }
        //    catch
        //    {
        //    }
        //}
        //private void DelClient(Socket temp)
        //{
        //    try
        //    {
        //        string ip = ((IPEndPoint)temp.RemoteEndPoint).Address.ToString();
        //        string port = ((IPEndPoint)temp.RemoteEndPoint).Port.ToString();
        //        ClientList.Remove(string.Format("{0}:{1}", ip, port));

        //        LogHelper.Event_LogShow("客户端断开连接，" + string.Format("IP：{0}--端口：{1}", ip, port), IsShowInUi: true);

        //        Param.b_sever = false;
        //    }
        //    catch
        //    {
        //    }
        //}
        //private void CloseServer()
        //{
        //    if (server != null)
        //    {
        //        //server.Stop();
        //        try
        //        {
        //            server.IsStartListening = false;
        //            server.StartSockst.Interrupt();
        //            server.ServerSocket.Close();
        //            for (int i = 0; i < server.ClientSocketList.Count; i++)
        //            {
        //                DelegateHelper.TcpServerDelClient(server.ClientSocketList[i]);
        //                server.ClientSocketList[i].Shutdown(SocketShutdown.Both);
        //            }

        //            // GC.Collect();
        //        }
        //        catch (SocketException)
        //        {
        //        }
        //        server = null;
        //        GC.Collect();
        //    }
        //}
        //public void Send_Msg(int num, string msg)
        //{
        //    if (ClientList.Count > num)
        //    {
        //        try
        //        {
        //            string[] strArr = ClientList[0].ToString().Split(':');
        //            server.SendData(strArr[0], int.Parse(strArr[1]), msg);

        //            LogHelper.Event_LogShow("服务器发送到：" + string.Format("IP：{0}-端口：{1}=>消息：{2}", strArr[0], strArr[1], msg), IsShowInUi: true);
        //        }
        //        catch (Exception ex)
        //        {
        //            ex.ToString();
        //        }
        //    }
        //    else
        //    {

        //    }
        //}
        #endregion for server

        #region for teaching function

        string str_Model = null;//电枪选择模型的编号，预留的参数，暂时未有太大作用
                                //int[] Pset = new int[4];
        string str_Type = null;
        float Max_Torque = 20;
        float Min_Torque = 5;
        float Max_Angle = 10;
        float Min_Angle = 1;
        int Calib_ID = -1;
        int Pose_ID = -1;
        int Cam_ID = 0;
        int i_OffSet = 15;//偏差值设置
        float Angel_OffSet = 5;//偏差值设置
        public XMLInfo List_TechInfo = new XMLInfo();
        PointInfo tempPointInfo = new PointInfo();
        int set_CalibID = -1;
        int i_workType = -1;
        int i_Radius = 15;//画圆半径
        int i_Sum = 1;

        private void WriteXMLInfo()
        {
            var doc = XDocument.Load(xmlPath);
            for (int i = 0; i < List_TechInfo.Info_Work.Count; i++)
            {
                var tech = doc.XPathSelectElement("//Project//Gun[@ID='" + gunID + "']//Tech[@Type='Work']");
                var node = doc.XPathSelectElement("//Project//Gun[@ID='" + gunID + "']//Tech[@Type='Work']//NO.[@ID='" + List_TechInfo.Info_Work[i].Index + "']");
                if (node == null)
                {
                    node = new XElement("NO.",
                        new XAttribute("ID", List_TechInfo.Info_Work[i].Index),
                        new XElement("P-Set", List_TechInfo.Info_Work[i].p_set),
                        new XElement("Screw", List_TechInfo.Info_Work[i].screw),
                        new XElement("Type", List_TechInfo.Info_Work[i].i_type),
                        new XElement("MinToruqe", List_TechInfo.Info_Work[i].MinToruqe),
                        new XElement("MaxToruqe", List_TechInfo.Info_Work[i].MaxToruqe),
                        new XElement("MinAngle", List_TechInfo.Info_Work[i].MinAngle),
                        new XElement("MaxAngle", List_TechInfo.Info_Work[i].MaxAngle),
                        new XElement("Calib_ID", List_TechInfo.Info_Work[i].Calib_ID),
                        new XElement("Cam_ID", List_TechInfo.Info_Work[i].camID),
                        new XElement("X", List_TechInfo.Info_Work[i].X.ToString("0.00")),
                        new XElement("Y", List_TechInfo.Info_Work[i].Y.ToString("0.00")),
                        new XElement("Z", List_TechInfo.Info_Work[i].Z.ToString("0.00")),
                        new XElement("CamX", List_TechInfo.Info_Work[i].CamX.ToString("0.00")),
                        new XElement("CamY", List_TechInfo.Info_Work[i].CamY.ToString("0.00")),
                        new XElement("CamZ", List_TechInfo.Info_Work[i].CamZ.ToString("0.00")),
                        new XElement("OffSet", List_TechInfo.Info_Work[i].OffSet),
                        new XElement("OffSetAngel", List_TechInfo.Info_Work[i].OffsetAngel),
                        new XElement("ImgX", List_TechInfo.ListMark_Work[i].X),
                        new XElement("ImgY", List_TechInfo.ListMark_Work[i].Y),
                        new XElement("Radiu", List_TechInfo.ListMark_Work[i].Radius),
                        new XElement("Pose_ID", List_TechInfo.Info_Work[i].poseID),
                        new XElement("GunNotinMax", List_TechInfo.Info_Work[i].GunNotinMax),
                        new XElement("BoardHeight", List_TechInfo.Info_Work[i].BoardHeight)
                        );
                    tech.Add(node);
                }
                else
                {
                    if (ListMarkTech.Count > 0 && i < ListMarkTech.Count)
                    {
                        node.Element("ImgX").SetValue(ListMarkTech[i].X);
                        node.Element("ImgY").SetValue(ListMarkTech[i].Y);
                        node.Element("Radiu").SetValue(ListMarkTech[i].Radius);
                    }

                    node.Element("P-Set").SetValue(List_TechInfo.Info_Work[i].p_set);
                    node.Element("Screw").SetValue(List_TechInfo.Info_Work[i].screw);
                    node.Element("Type").SetValue(List_TechInfo.Info_Work[i].i_type);
                    node.Element("MinToruqe").SetValue(List_TechInfo.Info_Work[i].MinToruqe);
                    node.Element("MaxToruqe").SetValue(List_TechInfo.Info_Work[i].MaxToruqe);
                    node.Element("MinAngle").SetValue(List_TechInfo.Info_Work[i].MinAngle);
                    node.Element("MaxAngle").SetValue(List_TechInfo.Info_Work[i].MaxAngle);
                    node.Element("Calib_ID").SetValue(List_TechInfo.Info_Work[i].Calib_ID);
                    node.Element("Cam_ID").SetValue(List_TechInfo.Info_Work[i].camID);
                    node.Element("X").SetValue(List_TechInfo.Info_Work[i].X.ToString("0.00"));
                    node.Element("Y").SetValue(List_TechInfo.Info_Work[i].Y.ToString("0.00"));
                    node.Element("Z").SetValue(List_TechInfo.Info_Work[i].Z.ToString("0.00"));
                    node.Element("CamX").SetValue(List_TechInfo.Info_Work[i].CamX.ToString("0.00"));
                    node.Element("CamY").SetValue(List_TechInfo.Info_Work[i].CamY.ToString("0.00"));
                    node.Element("CamZ").SetValue(List_TechInfo.Info_Work[i].CamZ.ToString("0.00"));
                    node.Element("OffSet").SetValue(List_TechInfo.Info_Work[i].OffSet);
                    node.Element("OffSetAngel").SetValue(List_TechInfo.Info_Work[i].OffsetAngel);
                    node.Element("Pose_ID").SetValue(List_TechInfo.Info_Work[i].poseID);
                    node.Element("GunNotinMax").SetValue(List_TechInfo.Info_Work[i].GunNotinMax);
                    node.Element("BoardHeight").SetValue(List_TechInfo.Info_Work[i].BoardHeight);
                }
            }
            doc.Save(xmlPath);

            if (File.Exists(MarkCacheXmlPath))
            {
                var cacheDoc = XDocument.Load(MarkCacheXmlPath);
                var gun = cacheDoc.XPathSelectElement("//Project//Gun[@ID='" + gunID + "']");
                gun?.Remove();
                cacheDoc.Save(MarkCacheXmlPath);
            }
            LogHelper.Event_LogShow("示教文件已修改", true);
        }

        public void WriteXMLInfoMark(string xmlPath)
        {
            XDocument doc = !File.Exists(xmlPath)
                ? new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("Project"))
                : XDocument.Load(xmlPath);

            var project = doc.Root;
            var gun = project.XPathSelectElement($"//Gun[@ID='{gunID}']");
            if (gun == null)
            {
                gun = new XElement("Gun", new XAttribute("ID", gunID));
                project.Add(gun);
            }
            var tech = gun.XPathSelectElement("//Tech[@Type='Work']");
            if (tech == null)
            {
                tech = new XElement("Tech", new XAttribute("Type", "Work"));
                gun.Add(tech);
            }
            else
            {
                tech.RemoveNodes();
            }

            var sum = tech.Element("Sum");
            if (sum == null)
            {
                sum = new XElement("Sum", new XAttribute("Num", ListMarkTech.Count));
                tech.Add(sum);
            }

            for (int i = 0; i < ListMarkTech.Count; i++)
            {
                var node = new XElement("NO.",
                    new XAttribute("ID", i + 1),
                    new XElement("ImgX", ListMarkTech[i].X),
                    new XElement("ImgY", ListMarkTech[i].Y),
                    new XElement("Radiu", ListMarkTech[i].Radius)
                    );
                tech.Add(node);
            }
            doc.Save(xmlPath);

            LogHelper.Event_LogShow("未保存的模板信息已备份", true);
        }

        private bool Judue_Info()
        {
            if (i_SumNum == 0)
            {
                LogHelper.Event_LogShow("示教螺丝总数未设置，请做设置后再示教!", true, LogLevel.Error);

                return false;
            }
            if (i_SumNum < i_CurrPost)
            {
                LogHelper.Event_LogShow("示教螺丝总数小于当前示教点ID，请做检查后再示教!", true, LogLevel.Error);
                return false;
            }
            if (str_Model == "" || str_Model == null)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点电枪模型编号未选择，请做设置后再示教!", true, LogLevel.Error);
                return false;
            }
            if (str_Type == "" || str_Type == null)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点螺丝型号未选择，请做设置后再示教!", true, LogLevel.Error);
                return false;
            }
            if (Max_Torque <= 0)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点螺丝拧紧扭矩范围未设置，请做设置后再示教；", true, LogLevel.Error);
                return false;
            }
            if (Max_Angle <= 0)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点螺丝拧紧角度范围未设置，请做设置后再示教；", true, LogLevel.Error);
                return false;
            }
            if (Calib_ID < 0)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点标记板编号未设置，请做设置后再示教；", true, LogLevel.Error);
                return false;
            }
            if (Pose_ID < 0)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点标定数据编号未设置，请做设置后再示教；", true, LogLevel.Error);
                return false;
            }
            if (i_OffSet == 0)
            {
                LogHelper.Event_LogShow($"第{i_CurrPost}点将会被设置为一直到位", true, logLevel: LogLevel.Warn);
                //return false;
            }

            if (b_Create)
            {
                if (ListMarkTech.Count == 0)
                {
                    LogHelper.Event_LogShow("未进行标记参考点位置信息，请做相应的设置后再进行示教;", true, LogLevel.Error);
                    return false;
                }
                else if (ListMarkTech.Count < i_SumNum)
                {
                    LogHelper.Event_LogShow("标记总数小于螺丝总数，请做检查后再进行示教", true, LogLevel.Error);
                    return false;
                }
            }
            else
            {
                if (ListMarkTech.Count == 0)
                {
                    if (List_TechInfo.ListMark_Work.Count < i_SumNum)
                    {
                        LogHelper.Event_LogShow("标记总数小于螺丝总数，请做检查后再进行示教", true, LogLevel.Error);
                        return false;
                    }
                }
                else
                {
                    if (ListMarkTech.Count < i_SumNum)
                    {
                        LogHelper.Event_LogShow("标记总数小于螺丝总数，请做检查后再进行示教", true, LogLevel.Error);
                        return false;
                    }
                }
            }
            return true;
        }
        private bool Write_Info()
        {
            Tech_Info tech_Temp = new Tech_Info();
            tech_Temp.p_set = Convert.ToInt32(str_Model);
            tech_Temp.screw = (Screw)Enum.Parse(typeof(Screw), str_Type, true);
            tech_Temp.i_type = i_workType;
            tech_Temp.Index = i_CurrPost;
            tech_Temp.MinToruqe = Min_Torque;
            tech_Temp.MaxToruqe = Max_Torque;
            tech_Temp.MinAngle = Min_Angle;
            tech_Temp.MaxAngle = Max_Angle;
            tech_Temp.Calib_ID = Calib_ID;
            tech_Temp.poseID = Pose_ID;
            tech_Temp.camID = tempPointInfo.CamID;
            tech_Temp.X = tempPointInfo.X;
            tech_Temp.Y = tempPointInfo.Y;
            tech_Temp.Z = tempPointInfo.Z;
            tech_Temp.CamX = tempPointInfo.CamX;
            tech_Temp.CamY = tempPointInfo.CamY;
            tech_Temp.CamZ = tempPointInfo.CamZ;
            tech_Temp.OffSet = i_OffSet;
            tech_Temp.OffsetAngel = Angel_OffSet;
            tech_Temp.BoardHeight = tempPointInfo.BoardHeight;

            if (List_TechInfo.Info_Work.Count < i_CurrPost)
            {
                if (ListMarkTech.Count >= i_CurrPost)
                {
                    MarkInfo markTemp = new MarkInfo();
                    markTemp.X = ListMarkTech[i_CurrPost - 1].X;
                    markTemp.Y = ListMarkTech[i_CurrPost - 1].Y;
                    markTemp.Radius = ListMarkTech[i_CurrPost - 1].Radius;
                    List_TechInfo.ListMark_Work.Add(markTemp);
                    List_TechInfo.Info_Work.Add(tech_Temp);
                }
                else
                {
                    string msg = null;
                    if (ListMarkTech.Count == 0)
                    {
                        msg = "未进行标记参考点位置信息，请做相应的设置后再进行示教;";
                    }
                    else
                    {
                        msg = $"报错：标记总数小于当前位置，标记总数：{ListMarkTech.Count}  当前位置：{Param.CurrentPost}";
                    }

                    LogHelper.ShowRXMsg(msg);

                    return false;
                }
            }
            else
            {
                if (ListMarkTech.Count > 0)
                {
                    if (i_CurrPost <= ListMarkTech.Count)
                    {
                        MarkInfo markTemp = new MarkInfo();
                        markTemp.X = ListMarkTech[i_CurrPost - 1].X;
                        markTemp.Y = ListMarkTech[i_CurrPost - 1].Y;
                        markTemp.Radius = ListMarkTech[i_CurrPost - 1].Radius;
                        List_TechInfo.ListMark_Work[i_CurrPost - 1] = markTemp;
                    }
                }
                List_TechInfo.Info_Work[i_CurrPost - 1] = tech_Temp;
            }

            OnTeachWorkCallBack?.Invoke("remove", i_CurrPost, null);

            if (ListMarkTech.Count >= i_CurrPost)
            {
                OnTeachWorkCallBack?.Invoke("add", -1, new TechWorkViewModel()
                {
                    ID = Param.CurrentPost + "",
                    ImgX = ListMarkTech[i_CurrPost - 1].X + "",
                    ImgY = ListMarkTech[i_CurrPost - 1].Y + "",
                    Radius = ListMarkTech[i_CurrPost - 1].Radius + "",
                    X = tempPointInfo.X.ToString("0.00") + "",
                    Y = tempPointInfo.Y.ToString("0.00") + "",
                    Z = tempPointInfo.Z.ToString("0.00") + "",
                    CamX = tempPointInfo.CamX.ToString("0.00") + "",
                    CamY = tempPointInfo.CamY.ToString("0.00") + "",
                    CamZ = tempPointInfo.CamZ.ToString("0.00") + "",
                    OffSet = i_OffSet.ToString(),
                    CalibID = Calib_ID + "",
                    CalibDataID = Pose_ID + "",
                    GunNotinMax = GunNotinMax + ""
                });
            }
            else
            {
                OnTeachWorkCallBack?.Invoke("add", -1, new TechWorkViewModel()
                {
                    ID = "",
                    ImgX = "0 ",
                    ImgY = "0 ",
                    Radius = "0 ",
                    X = tempPointInfo.X.ToString("0.00") + "",
                    Y = tempPointInfo.Y.ToString("0.00") + "",
                    Z = tempPointInfo.Z.ToString("0.00") + "",
                    CamX = tempPointInfo.CamX.ToString("0.00") + "",
                    CamY = tempPointInfo.CamY.ToString("0.00") + "",
                    CamZ = tempPointInfo.CamZ.ToString("0.00") + "",
                    OffSet = i_OffSet.ToString(),
                    CalibID = Calib_ID.ToString(),
                    CalibDataID = Pose_ID.ToString(),
                    GunNotinMax = GunNotinMax.ToString()
                });
            }

            LogHelper.Event_LogShow("示教界面：录入示教信息到XML", true);

            return true;
        }

        #endregion for teaching function

        public static bool JoinImages(string leftImage, string rightImg, string newImgPath)
        {
            char[] leftImageFile = leftImage.ToCharArray();
            char[] rightImageFile = rightImg.ToCharArray();
            char[] newImagePath = newImgPath.ToCharArray();

            string newImage = newImgPath + "\\Model.jpg";
            char[] newImageFile = newImage.ToCharArray();

            int ret = joinImages(leftImageFile, rightImageFile, newImageFile);
            if (ret == -1)
            {
                LogHelper.Event_LogShow("生成模板图失败, 无效的左图像!", true, LogLevel.Error, true);

                return false;
            }

            if (ret == -2)
            {
                LogHelper.Event_LogShow("生成模板图失败, 无效的右图像!", true, LogLevel.Error, true);

                return false;
            }

            LogHelper.Event_LogShow($"生成模板图{newImage}成功", true, LogLevel.Info, true);

            return true;
        }

        public long GetDirectoryLength(string dirPath)
        {
            //判断给定的路径是否存在, 如果不存在则退出
            if (!Directory.Exists(dirPath))
            {
                return 0;
            }

            return new DirectoryInfo(dirPath).GetFiles("*", SearchOption.AllDirectories).Sum(fi => fi.Length);
        }

        public static bool RemoveDir(string dirName)
        {
            //DirectoryInfo dyInfo = new DirectoryInfo(dirPath);

            ////获取文件夹下所有的文件
            //foreach (FileInfo feInfo in dyInfo.GetFiles())
            //{
            //    //判断文件日期是否小于今天，是则删除
            //    if (feInfo.CreationTime < DateTime.Today)
            //    {
            //        feInfo.Delete();
            //    }
            //}
            if (!Directory.Exists(dirName))
            {
                return false;
            }
            // TODO: 考虑使用 Directory.Delete(dirName, true) 递归删除
            string[] fileNames = Directory.GetFiles(dirName);
            string[] dirNames = Directory.GetDirectories(dirName);

            foreach (string fileName in fileNames)
            {
                if (File.GetCreationTime(fileName) < DateTime.Today)
                {
                    if (File.GetAttributes(fileName).ToString().IndexOf("ReadOnly") != -1)
                    {
                        File.SetAttributes(fileName, FileAttributes.Normal);
                    }

                    File.Delete(fileName);
                }
            }

            foreach (string dirName_ in dirNames)
            {
                RemoveDir(dirName_);
            }

            DirectoryInfo dyInfo = new DirectoryInfo(dirName);
            if (!Directory.EnumerateFiles(dirName, "*", SearchOption.AllDirectories).Any())
            {
                Directory.Delete(dirName);
            }

            return true;
        }

        public bool CheckLogFile(long maxSize)
        {
            long curSize = GetDirectoryLength(Param.logPath);

            if (curSize > maxSize)
            {
                LogHelper.Event_LogShow($"{Param.logPath}大小超过{maxSize}, 准备进行清理");

                bool ret = RemoveDir(Param.logPath);

                if (ret)
                {
                    LogHelper.Event_LogShow($"{Param.logPath}清理完成");
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        public bool SwitchChecking()
        {
            if (i_FunctionIndex == FunctionIndex.UnKnown)
            {
                bool ret = licenseChecking();
                if (!ret)
                {
                    return false;
                }
                else
                {
                    i_FunctionIndex = FunctionIndex.MainPage;
                    return true;
                }
            }
            else if (i_FunctionIndex == FunctionIndex.MainPage)
            {
                if (GlobalData.publicData.b_Start)
                {
                    DoStop();
                }
            }
            else if (i_FunctionIndex == FunctionIndex.GunTestPage)
            {
                for (int i = 0; i < Param.GunCommList.Count; i++)
                {
                    Param.GunCommList[i].Close();
                }
            }
            else if (i_FunctionIndex == FunctionIndex.TeachingPage)
            {
                if (!b_TechChange)
                {
                    if (b_tech_thread_start)
                    {
                        b_tech_thread_start = false;
                    }
                }
            }
            else if (i_FunctionIndex == FunctionIndex.ParamPage)
            {
                LoadData();

                if (GlobalData.publicData.b_Start)
                {
                    //DoStop();
                    //DoStart();         //切出参数设置界面为什么要dostart？  暂时屏蔽掉 10/18
                }
            }
            if (GlobalData.publicData.b_Start)                     //解决在monitor里把b_Start置为true后，进主界面不再做dostart问题 10/18
            {
                GlobalData.publicData.b_Start = false;
            }
            return true;
        }

        public bool isLicenseChecked()
        {
            return licenseChecked;
        }

        public string GetDLLCompileVersion()
        {
            IntPtr p = getCompileTime();

            return Marshal.PtrToStringAnsi((IntPtr)p);
        }

        public string GetUICompileVersion()
        {
            string OriginVersion = "" + System.IO.File.GetLastWriteTime(this.GetType().Assembly.Location);

            return OriginVersion;
        }

        public string GetDLLHash()
        {
            IntPtr commitPtr = GetGitCommit();
            string commit = Marshal.PtrToStringAnsi(commitPtr);
            return commit;
        }

        public bool licenseChecking()
        {
            LicenseManager LicenseManager = new LicenseManager();
            var licenseRes = LicenseManager.isLicense();
            if (licenseRes.ret != 0)
            {
                licenseChecked = false;

                LogHelper.Event_LogShow("license检查失败, 初始化失败！");
            }
            else
            {
                licenseChecked = true;
            }

            return licenseChecked;
        }

        public string GetCompileVersion()
        {
            string OriginVersion = "" + System.IO.File.GetLastWriteTime(this.GetType().Assembly.Location);

            return OriginVersion;
        }

        public bool Init()
        {
            bool ret = licenseChecking();
            if (!ret)
            {
                return false;
            }

            //加载来料偏差的Mat_offset值       
            bool bloaded = false;
            string path_offset = Path.Combine(Param.configPath, "Mat_offset.txt");
            if (File.Exists(path_offset))
            {
                string data = File.ReadAllText(path_offset, Encoding.UTF8);
                string[] dArray = data.Split(' ');
                if (dArray.Length >= 16)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            Mat_offset[i, j] = float.Parse(dArray[i * 4 + j]);
                        }
                    }
                    bloaded = true;
                }
            }
            if (bloaded == false)
            {
                for (int i = 0; i < 4; i++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        if (i == j)
                        {
                            Mat_offset[i, j] = 1;
                        }
                        else
                        {
                            Mat_offset[i, j] = 0;
                        }
                    }
                }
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
                CurrPost[i] = -1;
                SumNum[i] = 0;
                gunNotinPlaceCount[i] = 0;
                gunNotinPlaceCountEx[i] = 0;

                Param.GunCommList.Add(new GunInstance(Param.GunList[i]));
            }

            for (int i = 0; i < Param.GunList.Count; i++)
            {
                Param.GunCommList[i].SetControlFlag(!Param.NoControlGun);
            }

            if (Param.IsProjector)
            {
                DeleteTxt();
                Param.IsProjector = showOnMonitor();
            }

            setLoglevel(Convert.ToInt32(Param.LogLevel));

            StartMonitorThread();

            try
            {
                initCam();

                char[] camSN = new char[Param.CamNum * 12];

                for (int i = 0; i < Param.CamNum; i++)
                {
                    char[] sn;
                    if (!IsCameraSN(Param.CamList[i].CamSn))
                    {
                        //return false;
                        string s = "00000000000" + i;
                        sn = s.ToCharArray();
                    }
                    else
                    {
                        sn = Param.CamList[i].CamSn.ToCharArray();
                    }


                    for (int n = 0; n < 12; n++)
                    {
                        camSN[i * 12 + n] = sn[n];
                    }
                }

                LogHelper.Event_LogShow("主界面：初始化相机……", true);

                if (!Param.CheckSameSN())
                {
                    LogHelper.Event_LogShow("主界面：存在相同的相机SN，请重新配置！", true, LogLevel.Error);

                    //return false;
                }

                int init = 0;
                CallbackDelegate cb = new CallbackDelegate(Event_Callback_From_Camera);
                GCHandle.Alloc(cb);

                setFloodlightFlag(Param.IsFloodlight);
                setFloodlightCoef(Param.fps, Param.durationtime);

                setRectifyCoef(Param.rectifyCoef);
                setMarkBoardType(Param.markBoardType);

                if (Param.markBoardType == 1)
                {
                    setLocationMedianFilter(Param.locationMedianFilter);
                }

                init = openCam(camSN, Param.CamNum);
                if (init == 1001)
                {
                    LogHelper.Event_LogShow("主界面：相机型号错误！", true, LogLevel.Error);
                    init = 0;
                    b_Init = false;
                    device_offline = true;
                    preoffline = true;
                    return false;
                }
                else if (init == 1 || init == 0)
                {
                    IntPtr userdata = Marshal.AllocHGlobal(100);
                    setCamCallBack(camSN, cb, userdata);

                    LogHelper.Event_LogShow("主界面：初始化相机已完成--" + init.ToString(), true);

                    initCalib();

                    b_OpenCam = true;
                    b_Init = true;

                    for (int i = 0; i < Param.CamNum; i++)
                    {
                        setCamCoef(Param.CamList[i].GainValue, Param.CamList[i].AlogGain, Param.CamList[i].Exposure, i);
                        setColorCamCoef(Convert.ToInt32(Param.CamList[i].Color_Auto_Exp), Param.CamList[i].Color_AlogGain, Param.CamList[i].Color_R_Gain, Param.CamList[i].Color_G_Gain, Param.CamList[i].Color_B_Gain, Param.CamList[i].Color_Exp, i);
                    }

                    setPosePlaneCoef(Param.calib_Pram.ThreshValue_H_MIN, Param.calib_Pram.ThreshValue_H, Param.calib_Pram.ThreshValue_L, Param.calib_Pram.Round, Param.calib_Pram.Area, Param.calib_Pram.Radius, Param.calib_Pram.Find, Param.calib_Pram.Delta, Param.calib_Pram.Value);
                    setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis, Param.calib_Pram.FilterClosest3DPointDis,
                        Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin, Param.calib_Pram.ThetaMax,
                        Param.calib_Pram.Filter3DCulsterDis);
                    setLocationCoef(Param.markBoardHeight);
                    setDepthField(Param.markBoardDepthField);

                    //加载工程信息XML
                    bool b_temp = LoadData();
                    if (!b_temp)
                    {
                        LogHelper.Event_LogShow("主界面：加载示教数据失败！", true, LogLevel.Warn);
                        b_StartBtnEnable = false;
                        OnStartCallback?.Invoke(false, device_offline);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("主界面：加载示教数据完成！", true);
                        b_StartBtnEnable = true;
                        OnStartCallback?.Invoke(true, device_offline);
                    }
                }
                else
                {
                    LogHelper.Event_LogShow("主界面：初始化相机失败--" + init.ToString(), true, LogLevel.Error);
                    //return false;

                    bool b_temp = LoadData();//预加载模型XML数据参数
                    if (!b_temp)
                    {
                        LogHelper.ShowRXMsg("读取示教信息有问题，请检查后再进行操作");

                        b_StartBtnEnable = false;
                        OnStartCallback?.Invoke(false, device_offline);
                    }

                    b_Init = false;
                    device_offline = true;
                    preoffline = true;
                    //monitorEvent.Set();
                    AutoResetEventClass.SetEvent();
                }

                StartCam();
                StartImageThread();
                StartWorkThread();
                threadSH = new Thread(ShowPicBoxSS);
                threadSH.Start();
                //threadBH = new Thread(ShowPicBoxBS);
                //threadBH.Start();

                if (Param.i_Mode >= (int)TriggerMode.通讯控枪跳点)
                {
                    ProcessController.GetInstance().Initial(this);
                    ProcessController.GetInstance().Start();
                }

                Param.ChangeAdvanceMode += () =>
                {
                    Task.Run(() =>
                    {
                        if (Param.i_Mode >= 2)
                        {
                            ProcessController.GetInstance().Stop();
                            ProcessController.GetInstance().UnInitial();
                            ProcessController.GetInstance().Initial(this);
                            ProcessController.GetInstance().Start();
                        }
                        else
                        {
                            ProcessController.GetInstance().Stop();
                            ProcessController.GetInstance().UnInitial();
                        }

                    });
                };

                //if (Param.i_Mode >= 2 && Param.i_Mode < 5)
                //{
                //    DelegateHelper.TcpServerErrorMsg = ErrorMsgData;
                //    DelegateHelper.TcpServerReceive = ReceviedData;
                //    DelegateHelper.TcpServerStateInfo = StateInfoData;
                //    DelegateHelper.ReturnClientCountCallBack = GetClientCount;
                //    DelegateHelper.TcpServerAddClient = AddClient;
                //    DelegateHelper.TcpServerDelClient = DelClient;

                //    StartSever(Param.serviceParam.IP, Convert.ToInt32(Param.serviceParam.Port));
                //}

                //if (Param.i_Mode == 5)
                //{
                //    instancePlcHZHY = new PlcHZHY(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}



                if (Param.i_Mode == 6)
                {
                    instanceMesWHTT = new PLCAllenBrandly(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                    //instanceMesNJSBD = new PLCOmron(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                }

                //if (Param.i_Mode == 7)
                //{
                //    instancePlcCATL = new PlcCATL(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}

                //if (Param.i_Mode == 8)
                //{
                //    instancePlcHZW = new PlcHZW(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}

                if (!b_Init)
                {
                    LogHelper.Event_LogShow("主界面：启动失败！", true);
                }
                else
                {
                    LogHelper.Event_LogShow("主界面：启动完成！", true);

                    if (Param.IsDeviation)
                    {
                        LogHelper.ShowRXMsg("等待来料偏差信号……");
                    }
                }

                string errorMsg = ProcessController.GetInstance().GetError();
                if (!String.IsNullOrEmpty(errorMsg))
                {
                    LogHelper.Event_LogShow("脚本始初化失败, 请参考日志中的错误信息！", true, LogLevel.Error);
                }

                set_realfix_enum(Param.deviation.DeviationMode);
            }
            catch (Exception)
            {
                StopMonitorThread();
                StopCam();
                StopImageThread();
                StopWorkThread();

                throw;
            }

            return true;
        }

        public void UpdateMode()
        {
            try
            {
                //if (instancePlcHZHY != null)
                //{
                //    instancePlcHZHY.StopAliveThread();
                //    instancePlcHZHY.StopXMZPLCThread();
                //}

                //if (instancePlcGFLD != null)
                //{
                //    instancePlcGFLD.StopAliveThread();
                //    instancePlcGFLD.StopXMZPLCThread();
                //}

                //if (instancePlcCATL != null)
                //{
                //    instancePlcCATL.StopAliveThread();
                //    instancePlcCATL.StopXMZPLCThread();
                //}

                //if (instancePlcHZW != null)
                //{
                //    instancePlcHZW.CloseServer();
                //}
                //CloseServer();
                //if (Param.i_Mode >= 2 && Param.i_Mode < 5)
                //{
                //    DelegateHelper.TcpServerErrorMsg = ErrorMsgData;
                //    DelegateHelper.TcpServerReceive = ReceviedData;
                //    DelegateHelper.TcpServerStateInfo = StateInfoData;
                //    DelegateHelper.ReturnClientCountCallBack = GetClientCount;
                //    DelegateHelper.TcpServerAddClient = AddClient;
                //    DelegateHelper.TcpServerDelClient = DelClient;

                //    StartSever(Param.serviceParam.IP, Convert.ToInt32(Param.serviceParam.Port));
                //}
                //if (Param.i_Mode == 5)
                //{
                //    instancePlcHZHY = new PlcHZHY(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}

                //if (Param.i_Mode == 6)
                //{
                //    instancePlcGFLD = new PlcGFLD(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}

                //if (Param.i_Mode == 7)
                //{
                //    instancePlcCATL = new PlcCATL(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}

                //if (Param.i_Mode == 8)
                //{
                //    instancePlcHZW = new PlcHZW(this, Param.serviceParam.IP, int.Parse(Param.serviceParam.Port));
                //}
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("启动通讯模式失败:" + ex.Message, logLevel: LogLevel.Error);
            }
        }
        //清空callback
        private void ClearCallback()
        {
            OnTeachImagesCallback = null;
            OnCalibImagesCallback = null;
            ImageCallBack = null;
            ImageIRCallBack = null;
            LoadTechRectangleAction = null;
            OnOffSetCallback = null;
            UpdateLabelContentAction = null;
            OnStartCallback = null;
            OnMainClearCallback = null;
            OnTechCallback = null;
            OnCalibCallback = null;
            OnGunStateCallBack = null;
            OnCurrentPostTextChangedCallback = null;
            OnGunResultCallBack = null;
            OnTeachWorkCallBack = null;
            MessageBoxResult = null;
            LoadTechMarkInfoAction = null;
            AddMainPageMarkInfoAction = null;
            LoadMainPageModelImage = null;
            OnCreateProjectCallBack = null;
            OnLoadProjectCallBack = null;
            OnUpdateProductIDCallBack = null;
            OnOffSetFailedCallback = null;
            OnCameraOfflineCallback = null;
            EnableMunuItemByNameCallBack = null;
        }

        //判断相机SN是否合法
        private bool IsCameraSN()
        {
            for (int i = 0; i < Param.CamNum; i++)
            {
                if (!IsCameraSN(Param.CamList[i].CamSn))
                {
                    return false;
                }
            }
            return true;
        }

        private bool IsCameraSN(string sn)
        {
            if (sn.Length < 12)
            {
                LogHelper.Event_LogShow($"相机SN编号:{sn}，必须是12位，请重新配置", true, LogLevel.Error);
                return false;
            }
            return true;
        }

        public async Task<bool> Deinit()
        {
            try
            {
                ClearCallback();
                LogHelper.Event_LogShow("主界面关闭:清空回调");

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                    {
                        if (List_TechXMLInfo[i].GunID >= Param.GunNum)
                        {
                            LogHelper.Event_LogShow("maincontrol:已示教数据中电枪编号与当前配置不符", true, LogLevel.Error);

                            continue;
                        }

                        Param.GunCommList[List_TechXMLInfo[i].GunID].Enable();
                        Param.GunCommList[List_TechXMLInfo[i].GunID].Close();
                    }
                    else
                    {
                        //if (Param.b_sever)
                        //    Send_Msg(0, "Open," + List_TechXMLInfo[i].GunID.ToString() + ",0");
                        EnableGunEvent?.Invoke(List_TechXMLInfo[i].GunID, true);
                    }
                }
                LogHelper.Event_LogShow("主界面关闭：关闭电枪连接,打开电枪使能；");

                //if (Param.i_Mode == 5 && instancePlcHZHY != null)
                //{
                //    instancePlcHZHY.StopAliveThread();
                //    instancePlcHZHY.StopXMZPLCThread();
                //}

                //if (Param.i_Mode == 6 && instancePlcGFLD != null)
                //{
                //    instancePlcGFLD.StopAliveThread();
                //    instancePlcGFLD.StopXMZPLCThread();
                //}

                //if (Param.i_Mode == 7 && instancePlcCATL != null)
                //{
                //    instancePlcCATL.StopAliveThread();
                //    instancePlcCATL.StopXMZPLCThread();
                //}

                //if (instancePlcHZW != null)
                //{
                //    instancePlcHZW.CloseServer();
                //}
                //CloseServer();
                if (Param.i_Mode >= (int)TriggerMode.通讯控枪跳点)
                {
                    ProcessController.GetInstance().Stop();
                    ProcessController.GetInstance().UnInitial();
                }

                LogHelper.Event_LogShow("主界面关闭：关闭服务器");

                StopMonitorThread();
                LogHelper.Event_LogShow("主界面关闭：已关闭监控线程");

                StopCam();
                LogHelper.Event_LogShow("主界面关闭：已关闭相机采集线程");

                await StopImageThread();
                LogHelper.Event_LogShow("主界面关闭：已关闭图像处理线程");

                await StopWorkThread();
                LogHelper.Event_LogShow("主界面关闭：已闭工作逻辑线程");

                await StopSetoffThread();
                LogHelper.Event_LogShow("主界面关闭：已关闭来料偏差线程");

                if (Param.IsProjector)
                {
                    DeleteTxt();
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool InitMain()
        {
            bool res = true;
            res = SwitchChecking();
            if (res)
            {
                OnMainClearCallback.Invoke(true);

                i_FunctionIndex = FunctionIndex.MainPage;
                if (preoffline == false)         //解决到主界面未被置位,无法刷新图像问题
                {
                    b_image_thread_start = true;
                    b_work_thread_start = true;
                }

                Write_Txt(timePath, "--------触发主界面：");
                Stopwatch st = new Stopwatch();
                st.Start();

                for (int i = 0; i < Param.GunList.Count; i++)
                {
                    GlobalData.publicData.list_GunResult[i].b_StartWork = false;
                }

                if (Param.IsDeviation)
                {
                    GlobalData.publicData.b_Depth = true;
                    b_saveDepth = true;
                }
                else
                {
                    GlobalData.publicData.b_Depth = true;
                    b_saveDepth = true;
                }

                //i_TabNum = 0;

                xmlPath = Param.configPath + "\\Vision_Configs\\" + Param.Project + ".xml";

                if (ListPoint != null)
                {
                    ListPoint.Clear();
                }

                //timer2.Enabled = false;

                LogHelper.Event_LogShow("   已切换主界面    ");
                st.Stop();
                Write_Txt(timePath, $"主界面切换：{st.ElapsedMilliseconds}ms");

                var task = Task.Factory.StartNew(() =>
                {
                    if (b_tech_thread_start)
                    {
                        b_tech_thread_start = false;
                    }

                    //if (!b_image_thread_start)
                    //{
                    //    b_image_thread_start=true;
                    //}

                    b_Create = false;
                    st.Restart();
                    bool b_temp = LoadData();
                    st.Stop();
                    Write_Txt(timePath, $"主界面加载XML参数：{st.ElapsedMilliseconds}ms");

                    if (!b_temp)
                    {
                        LogHelper.Event_LogShow("加载示教数据失败！", true);

                        b_StartBtnEnable = false;
                        OnStartCallback?.Invoke(false, device_offline);
                    }
                    else
                    {
                        b_StartBtnEnable = true;
                        OnStartCallback?.Invoke(true, device_offline);
                        if (GlobalData.publicData.b_Login)
                        {
                            if (!GlobalData.publicData.b_Start)
                            {
                                st.Restart();
                                DoStart();
                                st.Stop();
                                Write_Txt(timePath, $"主界面启动线程：{st.ElapsedMilliseconds}ms");
                            }
                        }
                    }
                });
            }
            else
            {
                LoadModelPic();
                DoStart();
            }

            if (device_offline)
            {
                OnStartCallback?.Invoke(false, true);
            }

            return res;
        }

        public bool InitTeaching()
        {
            if (!SwitchChecking())
            {
                LogHelper.Event_LogShow("示教页面:停止线程出错", LogLevel.Error);
            }

            Write_Txt(timePath, "--------触发示教界面：");
            //b_Start = false;
            GlobalData.publicData.b_Start = false;
            Stopwatch st = new Stopwatch();
            st.Start();
            //timer1.Enabled = true;
            //timer2.Enabled = false;
            GlobalData.publicData.b_Depth = false;
            b_saveDepth = false;
            i_CurrPost = 1;

            i_FunctionIndex = FunctionIndex.TeachingPage;

            b_MarkSave = false;
            b_Mark = false;


            //TechWorkCollection?.Clear();
            OnTeachWorkCallBack?.Invoke("clear", -1, null);
            st.Stop();
            Write_Txt(timePath, "示教切换：" + st.ElapsedMilliseconds.ToString() + "ms");
            st.Restart();
            comboindex = -1;
            b_TechChange = true;
            bool b_xml = EnsureXmlExists(xmlPath);
            if (!b_xml)
                LogHelper.Event_LogShow("示教" + Param.productID + "工程目录路径不存在,请重新创建工程；", true);
            LogHelper.Event_LogShow("   已切换示教界面    ");
            st.Stop();
            Write_Txt(timePath, "示教更新参数：" + st.ElapsedMilliseconds.ToString() + "ms");
            var task = Task.Factory.StartNew(() =>
            {
                if (b_image_thread_start)
                {
                    b_image_thread_start = false;
                }

                if (b_Init)
                {
                    if (!b_tech_thread_start && !device_offline)
                    {
                        b_tech_thread_start = true;
                        st.Restart();
                        st.Stop();
                        Write_Txt(timePath, "调试相机打开：" + st.ElapsedMilliseconds.ToString() + "ms");
                    }
                }
                else
                {
                    LogHelper.Event_LogShow("相机打开失败，请检查后操作！", true, LogLevel.Error);
                }
            });
            return b_xml;
        }

        public bool InitCalibration()
        {
            bool ret = SwitchChecking();
            if (ret)
            {
                Write_Txt(timePath, "--------触发相机界面：");
                //timer1.Enabled = true;
                //timer2.Enabled = false;
                GlobalData.publicData.b_Depth = false;
                b_saveDepth = false;
                Stopwatch st = new Stopwatch();
                st.Start();

                i_FunctionIndex = FunctionIndex.CalibPage;

                st.Stop();
                Write_Txt(timePath, "按钮切换：" + st.ElapsedMilliseconds.ToString() + "ms");

                var task = Task.Factory.StartNew(() =>
                {
                    st.Restart();
                    //comboBox_Cam.Items.Clear();
                    //for (int i = 0; i < CamNum; i++)
                    //{
                    //    comboBox_Cam.Items.Add(ListCam[i].CamSn);
                    //}
                    //comboBox_Cam.SelectedIndex = 0;
                    //comboBox_ID.SelectedIndex = 0;
                    LogHelper.Event_LogShow("   已切换相机界面    ");
                    st.Stop();
                    Write_Txt(timePath, "相机界面参数更新：" + st.ElapsedMilliseconds.ToString() + "ms");

                    if (b_Init)
                    {
                        if (!b_tech_thread_start && !device_offline)
                        {
                            b_tech_thread_start = true;
                            //st.Restart();
                            //st.Stop();
                            //Write_Txt(timePath, "相机界面相机打开：" + st.ElapsedMilliseconds.ToString() + "ms");
                            LogHelper.ShowRXMsg("开始采集图像");
                        }
                        else
                        {
                            LogHelper.ShowRXMsg("已打开相机，开始采集图像！");
                        }
                    }
                    else
                    {
                        LogHelper.ShowRXMsg("打开相机失败，请检查后再操作！");
                    }
                });

                LogHelper.ShowRXMsg("请先选择标定板ID");
            }

            return true;
        }

        public bool InitParam()
        {
            bool b_if = SwitchChecking();
            if (b_if)
            {
                i_FunctionIndex = FunctionIndex.ParamPage;

                Write_Txt(timePath, "--------设置界面触发参数：");
                Stopwatch st = new Stopwatch();
                st.Start();
                //Form_Param Param = new Form_Param();

                //Param.sn_event += new MyDelegate(Form_Param_Event);

                //st.Stop();
                //Write_Txt(timePath, "设置界面参数初始化：" + st.ElapsedMilliseconds.ToString() + "ms");
                //st.Restart();
                //Param.ShowDialog();
                //st.Stop();
                //Write_Txt(timePath, "设置界面参数显示：" + st.ElapsedMilliseconds.ToString() + "ms");
                //Readini();
                //setLoglevel(i_Level);
                //initCalib();
                //toolStripButton_Set.BackColor = Color.LightBlue;
                //if (tabControl1.SelectedIndex == 0)
                //    toolStripButtonMain_Click(null, null);
                //else
                //{
                //if (b_Init)
                //    b_tech_thread_start = true;
                //}
                //str_ToolName = str_toolbtn;
                b_image_thread_start = false;
                b_tech_thread_start = false;
            }

            return true;
        }

        public bool InitSetParam()
        {
            bool b_if = SwitchChecking();
            if (b_if)
            {
                i_FunctionIndex = FunctionIndex.SetParamPage;

                b_image_thread_start = false;
                b_tech_thread_start = false;
                //b_saveDepth = false;
                LogHelper.Event_LogShow("进入调参工具界面", true);
            }

            return true;
        }

        public bool InitLoadProject()
        {
            SwitchChecking();

            i_FunctionIndex = FunctionIndex.LoadProjectPage;

            //toolStripButtonMain.BackColor = Color.LightSkyBlue;
            //Form_CreateProject fmCreateProject = new Form_CreateProject(n, lb_ProjectName);
            //fmCreateProject.ShowDialog();
            //Event_LogShow("已加载项目：" + Str_Project);
            b_Create = false;
            //str_ToolName = "toolStripBtnLoadFile";
            bool b_temp = LoadData();
            if (!b_temp)
            {
                if (i_FunctionIndex == FunctionIndex.MainPage)
                {
                    LogHelper.Event_LogShow("主界面：加载工程，读取示教数据失败！", true, LogLevel.Error);

                    OnStartCallback?.Invoke(false, device_offline);
                    b_StartBtnEnable = false;
                }
                else if (i_FunctionIndex == FunctionIndex.TeachingPage)
                {
                    LogHelper.Event_LogShow("示教界面：加载工程，读取示教数据失败！", true, LogLevel.Error);
                }
            }
            else
            {
                //if (tabControl1.SelectedIndex == 0)
                //{
                //    btn_Start.Enabled = true;
                //    if (btn_Start.Text == "启 动")
                //        btn_Start_Click(null, null);
                //}
                //else if (tabControl1.SelectedIndex == 1)
                //{
                //    SelectTechTab();
                //}

                if (i_FunctionIndex == FunctionIndex.MainPage)
                {
                    if (!GlobalData.publicData.b_Start)
                    {
                        DoStart();
                    }
                }
                else if (i_FunctionIndex == FunctionIndex.TeachingPage)
                {
                    InitTeaching();
                }
            }

            return true;
        }

        public bool InitGunTest()
        {
            if (i_FunctionIndex == FunctionIndex.MainPage || i_FunctionIndex == FunctionIndex.LoadProjectPage)
            {
                if (GlobalData.publicData.b_Start)
                {
                    DoStop();
                }
            }

            i_FunctionIndex = FunctionIndex.GunTestPage;

            return true;
        }

        public bool InitDebugPage()
        {
            bool ret = SwitchChecking();
            if (ret)
            {
                Write_Txt(timePath, "--------触发相机界面：");

                GlobalData.publicData.b_Depth = false;
                b_saveDepth = false;
                Stopwatch st = new Stopwatch();
                st.Start();

                i_FunctionIndex = FunctionIndex.DebugPage;

                st.Stop();
                Write_Txt(timePath, "按钮切换：" + st.ElapsedMilliseconds.ToString() + "ms");

                var task = Task.Factory.StartNew(() =>
                {
                    st.Restart();

                    LogHelper.Event_LogShow("   已切换相机界面    ");
                    st.Stop();
                    Write_Txt(timePath, "相机界面参数更新：" + st.ElapsedMilliseconds.ToString() + "ms");

                    if (b_Init)
                    {
                        if (!b_tech_thread_start && !device_offline)
                        {
                            b_tech_thread_start = true;

                            LogHelper.ShowRXMsg("开始采集图像");
                        }
                        else
                        {
                            LogHelper.ShowRXMsg("已打开相机，开始采集图像！");
                        }
                    }
                    else
                    {
                        LogHelper.ShowRXMsg("打开相机失败，请检查后再操作！");
                    }
                });
            }

            return true;
        }

        public bool InitComm()
        {
            bool ret = SwitchChecking();
            if (ret)
            {
                i_FunctionIndex = FunctionIndex.CommPage;
                Write_Txt(timePath, "--------触发通讯设置界面：");
            }
            return true;
        }

        public bool InitTask()
        {
            bool ret = SwitchChecking();
            if (ret)
            {
                i_FunctionIndex = FunctionIndex.TaskPage;
                Write_Txt(timePath, "--------触发任务设置界面：");
            }
            return true;
        }

        #region Offset
        public bool DoOffset()
        {
            for (int gun = 0; gun < gunNotinPlaceCountEx.Length; gun++)
            {
                gunNotinPlaceCountEx[gun] = 0;
            }

            if (Param.i_Mode == (int)TriggerMode.手动方式 && (!Param.IsBarcodeGun))
            {
                string str_temp = DateTime.Now.ToString("yyyyMMddhhmmss");
                UpdateLabelContentAction?.Invoke(str_temp, null);
            }

            string patternPath = GetFilePathByDeviationMode(Param.deviation.DeviationMode);
            if (!File.Exists(patternPath))
            {
                LogHelper.Event_LogShow("来料偏差原始数据不存在, 请在示教界面生成原始数据后再进行操作");
            }
            else
            {
                if (Param.IsDeviation)
                {
                    if (File.Exists(patternPath))
                    {
                        char[] patternPathChar = patternPath.ToCharArray();
                        bool ret = false;
                        if (Param.deviation.DeviationMode < 3)
                        {
                            ret = readPoint3d(patternPathChar);
                        }
                        else
                        {
                            ret = read_realfix(patternPathChar);
                        }

                        if (ret)
                        {
                            LogHelper.Event_LogShow("主界面：加载" + Param.Project + "模板深度信息，路径：" + new string(patternPathChar));
                        }
                    }
                }
            }

            if (GlobalData.publicData.b_Start)
            {
                LogHelper.Event_LogShow("DoOffset：prostate = " + prostate.ToString());

                if (prostate == ProState.Offset)
                {
                    LogHelper.Event_LogShow("启动来料偏差线程", true);

                    GlobalData.publicData.b_Depth = true;
                    b_saveDepth = false;
                    b_offset_result = false;
                    OnOffSetCallback?.Invoke(true, false);
                    StopSetoffThreadSynchronous();
                    StartSetoffThread();
                }
                else
                {
                    LogHelper.Event_LogShow("已经处在拧紧流程中", true);
                }
            }
            else
            {
                LogHelper.Event_LogShow("拧紧流程启动失败", true, LogLevel.Error);

                return false;
            }

            jiexu();

            return true;
        }
        /// <summary>
        /// 接续跳转点位
        /// </summary>
        /// <returns></returns>
        public bool jiexu()
        {
            try
            {
                if (Param.interruptContinue == true && Param.deviationCompleted == "1")      //暂时开放手动模式的接续跳转
                {
                    Task.Run(() =>
                    {
                        while (true)
                        {
                            if (!GlobalData.publicData.b_Depth)
                            {
                                break;
                            }
                            Thread.Sleep(10);
                        }
                        for (int i = 0; i < List_TechXMLInfo.Count; i++)
                        {

                            int currentNum = Param.preNum[i];
                            if (currentNum > 0 && currentNum <= SumNum[i])
                            {
                                //if (!GlobalData.publicData.b_Depth) //拧紧过程中
                                {
                                    //  StopTighten();
                                    bool bsuc = SwitchCurScrew(currentNum + 1, List_TechXMLInfo[i].GunID);
                                    if (bsuc)
                                    {
                                        // prevNum = currentNum;

                                        LogHelper.Event_LogShow("主界面jiexu：收到电枪" + i + "切换序号信号并切换成功，currentNum：" + currentNum.ToString());
                                    }
                                    else
                                    {
                                        LogHelper.Event_LogShow("主界面jiexu：收到电枪" + i + "切换序号信号但切换失败，currentNum：" + currentNum.ToString(),
                                            IsShowInUi: true, LogLevel.Error);
                                    }
                                }
                            }
                            if (currentNum > 0 && currentNum > SumNum[i])
                            {
                                LogHelper.Event_LogShow("hzw：收到枪0的拧紧序号" + currentNum.ToString() + "，但序号超过示教最大数目" + SumNum[0].ToString());
                            }
                        }
                        b_Restart = false;
                        LogHelper.Event_LogShow("接续成功", true);
                    });

                }

                return true;
            }
            catch
            {
                LogHelper.Event_LogShow("接续失败", true);
                return false;
            }


        }

        public bool Clearjiexu()
        {
            try
            {
                b_Restart = false;
                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    //  if (Param.interruptContinue == true)
                    {
                        Param.deviationCompleted = "0";
                        Param.IniWrite("continue", "deviationCompleted", "0");
                        ClearResToCsv();
                        int num = List_TechXMLInfo[i].GunID + 1;
                        Param.IniWrite("continue", "preNum" + num, "0"); //调用ParamLib库
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }

        }
        public bool GetOffsetStatus()
        {
            return b_setoff_start;
        }

        private bool StartSetoffThread()
        {
            try
            {
                b_setoff_thread_exit = false;
                b_setoff_start = true;

                if (OffsetThread == null)
                {
                    OffsetThread = new Thread(Set_Offset);
                    OffsetThread.Start();

                    LogHelper.Event_LogShow("主界面：来料偏差线程已开启", true);
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                LogHelper.Event_LogShow("来料偏差线程已开启：" + ex.ToString(), true);
                OnOffSetCallback?.Invoke(false, true);

                return false;
            }

            return true;
        }

        private async Task<bool> StopSetoffThread()
        {
            if (!b_setoff_thread_exit)
            {
                b_setoff_thread_exit = true;
                b_setoff_start = false;

                if (OffsetThread != null)
                {
                    if (OffsetThread.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                    {
                        await Task.Run(() =>
                        {
                            OffsetThread.Join();
                        });
                    }

                    OffsetThread = null;
                    LogHelper.Event_LogShow("主界面：已关闭来料偏差线程", true);
                }
            }
            return true;
        }

        private bool StopSetoffThreadSynchronous()
        {
            if (!b_setoff_thread_exit)
            {
                b_setoff_thread_exit = true;
                b_setoff_start = false;

                if (OffsetThread != null)
                {
                    if (OffsetThread.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                    {
                        OffsetThread.Join();
                    }

                    OffsetThread = null;
                    LogHelper.Event_LogShow("主界面：已关闭来料偏差线程", true);
                }
            }
            return true;
        }

        private float[] objRT;//变换矩阵
        private string depthFileName;//存储实时深度图的文件名称
        public void Set_Offset()
        {
            if (b_setoff_start)
            {
                for (int i = 0; i < Param.GunCommList.Count; i++)
                {
                    Param.GunCommList[i].GetCommuList().Clear();
                }
                bool b_changeCamera_Success = true;
                b_offset_result = true;
                bool bExecute = true;

                #region custom code for other trigger mode
                if (Param.IsDeviation) //如果做来料偏差
                {
                    //if (Param.i_Mode == 6) //在gfld流程下，当不是第一个工程不执行
                    //{
                    //    if (instancePlcGFLD.deviationCompleted == "1" || Param.Project != instancePlcGFLD.firstProject) //如果已经做了或者不是第一个任务，就不做来料偏差
                    //    {
                    //        bExecute = false;

                    //        string msg = "(" + Mat_offset[0, 3].ToString("0.00") + "," + Mat_offset[1, 3].ToString("0.00") + "," + Mat_offset[2, 3].ToString("0.00") + ")";
                    //        UpdateLabelContentAction?.Invoke(null, msg);
                    //    }
                    //}
                    //else
                    if (Param.interruptContinue == true && Param.deviation.DeviationMode != (int)DeviationMode.动态_标记板 && Param.deviation.DeviationMode != (int)DeviationMode.动态_彩色图)            //接续模式
                    {
                        if (Param.deviationCompleted == "1")
                        {
                            bExecute = false;

                            string msg = "(" + Mat_offset[0, 3].ToString("0.00") + "," + Mat_offset[1, 3].ToString("0.00") + "," + Mat_offset[2, 3].ToString("0.00") + ")";
                            UpdateLabelContentAction?.Invoke(null, msg);   //应该是来料偏差标签
                        }
                    }
                }
                #endregion

                if (Param.IsDeviation) //如果做来料偏差
                {
                    if (bExecute)
                    {
                        if (Param.deviation.DeviationMode < 3) //来料偏差的前3种模式
                        {
                            LogHelper.Event_LogShow("将要进入计算来料偏差, 模式：" + prostate.ToString());

                            int n = changeCamera(false, true, Param.CamList[Param.deviation.DeviationCamID].Depth_Gain, Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain, Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
                            if (n == 0)
                            {
                                LogHelper.Event_LogShow("切换到Depth相机模式", true);
                                LogHelper.Event_LogShow("启动来料偏差");

                                objRT = new float[32];
                                string direc = "D:\\Log_File\\llpcResult\\";
                                if (!Directory.Exists(direc + Param.Project))
                                {
                                    Directory.CreateDirectory(direc + Param.Project);
                                }
                                string path_file = $"{direc}{Param.Project}\\Depth-{devPointCloudFileIndex}.txt";
                                depthFileName = Path.GetFileName(path_file);

                                if (File.Exists(path_file))
                                {
                                    File.Delete(path_file);
                                }

                                string source = Param.Str_Path + "\\Depth.txt";
                                if (!File.Exists(source))
                                {
                                    LogHelper.Event_LogShow("来料偏差原始图不存在！", true, LogLevel.Error);
                                }

                                b_offset_result = true;
                                char[] file_c = path_file.ToCharArray();

                                LogHelper.Event_LogShow($"ROI区域：({roi[0]},{roi[1]},{roi[2]},{roi[3]},{roi[4]},{roi[5]})");

                                b_offset_result = objectRegist(roi, objRT, Param.deviation.DeviationSet, file_c, Param.deviation.IsPointCloud,
                                                               Param.deviation.RemoveNum, Param.deviation.FirstMethod, Param.deviation.ICPDistFirst, Param.deviation.ICPDistSecond,
                                                               Param.deviation.ICPEstimation, Param.deviation.ICPFitness, Param.deviation.ICPRmse,
                                                               Param.deviation.ICPMaxIter, Param.deviation.ICPNumber, Param.deviation.IsCluster, Param.deviation.Epsilon, Param.deviation.Minpts, 0, Param.deviation.DeviationCamID);  //lwb 当file_c不为空自动保存到D:\Log_File\PCD
                                if (b_offset_result)
                                {
                                    string msg = $"({objRT[3]:0.00},{objRT[7]:0.00},{objRT[11]:0.00})";
                                    UpdateLabelContentAction?.Invoke(null, msg);

                                    LogHelper.Event_LogShow("获得来料偏差：" + msg);

                                    string savedata = "";
                                    for (int i = 0; i < 4; i++)
                                    {
                                        for (int j = 0; j < 4; j++)
                                        {
                                            Mat_offset[i, j] = objRT[i * 4 + j];

                                            if (i * 4 + j < 15)
                                            {
                                                savedata += Mat_offset[i, j].ToString() + " ";
                                            }
                                            else
                                            {
                                                savedata += Mat_offset[i, j].ToString();
                                            }
                                        }
                                    }

                                    //保存来料偏差的Mat_offset值
                                    string path_offset = Param.configPath + "\\Mat_offset.txt";
                                    FileStream fs = new FileStream(path_offset, FileMode.OpenOrCreate);
                                    StreamWriter sw = new StreamWriter(fs, Encoding.Default);
                                    fs.Seek(0, SeekOrigin.Begin);
                                    fs.SetLength(0);
                                    sw.Write(savedata);
                                    sw.Close();
                                    fs.Close();

                                    devPointCloudFileIndex++;
                                    int m = changeCamera(true, false, Param.CamList[Param.deviation.DeviationCamID].GainValue, Param.CamList[Param.deviation.DeviationCamID].AlogGain, Param.CamList[Param.deviation.DeviationCamID].Exposure, Param.deviation.DeviationCamID);
                                    if (m == 0)
                                    {
                                        LogHelper.Event_LogShow("切换到IR相机模式！", true);
                                        DevationModifyRoi();
                                        bool ret = start_realfix(roi);
                                        if (ret)
                                        {
                                            LogHelper.Event_LogShow("设置随动模式成功！", true);

                                            prostate = ProState.Run;
                                            for (int i = 0; i < 4; i++)
                                            {
                                                Offset[i] = false;
                                            }

                                            LogHelper.Event_LogShow("已更新来料偏差进入下一工序！", true);
                                        }
                                        else
                                        {
                                            LogHelper.Event_LogShow("设置随动模式失败！", true);
                                        }
                                    }
                                    else
                                    {
                                        LogHelper.Event_LogShow("切换到IR相机失败，返回值为：" + m.ToString(), true, LogLevel.Error);
                                        b_changeCamera_Success = false;
                                    }
                                }
                                else
                                {
                                    b_changeCamera_Success = false;

                                    int m = changeCamera(true, false, Param.CamList[Param.deviation.DeviationCamID].GainValue, Param.CamList[Param.deviation.DeviationCamID].AlogGain, Param.CamList[Param.deviation.DeviationCamID].Exposure, Param.deviation.DeviationCamID);
                                    if (m == 0)
                                    {
                                        LogHelper.Event_LogShow("切换到IR相机模式！", true);
                                    }
                                    else
                                    {
                                        LogHelper.Event_LogShow("切换到IR相机失败，返回值为：" + m.ToString(), true, LogLevel.Error);
                                        b_changeCamera_Success = false;

                                    }

                                    LogHelper.Event_LogShow("计算来料偏差失败！", true, LogLevel.Error);
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("切换到Depth相机失败，返回值为：" + n.ToString(), true, LogLevel.Error);
                                b_changeCamera_Success = false;

                                //回调
                                //OnOffSetCallback?.Invoke(false, true);
                                //return;
                            }
                        }
                        // 随动模式
                        else
                        {
                            LogHelper.Event_LogShow("启动来料偏差");

                            objRT = new float[32];

                            //string path_file = Param.Str_Path + "\\Depth-" + ii.ToString() + ".txt";
                            string path_file = $"{Param.Str_Path}Depth-{devPointCloudFileIndex}.txt";
                            if (File.Exists(path_file))
                            {
                                File.Delete(path_file);
                            }

                            string source = GetFilePathByDeviationMode(Param.deviation.DeviationMode);

                            if (!File.Exists(source))
                            {
                                LogHelper.Event_LogShow("来料偏差原始图不存在！", true, LogLevel.Error);
                            }

                            char[] file_c = path_file.ToCharArray();

                            LogHelper.Event_LogShow($"ROI区域：({roi[0]},{roi[1]},{roi[2]},{roi[3]},{roi[4]},{roi[5]})");

                            try
                            {
                                b_offset_result = objectRegist(roi, objRT, Param.deviation.DeviationSet, file_c, Param.deviation.IsPointCloud,
                                                           Param.deviation.RemoveNum, Param.deviation.FirstMethod, Param.deviation.ICPDistFirst, Param.deviation.ICPDistSecond,
                                                           Param.deviation.ICPEstimation, Param.deviation.ICPFitness, Param.deviation.ICPRmse,
                                                           Param.deviation.ICPMaxIter, Param.deviation.ICPNumber, Param.deviation.IsCluster, Param.deviation.Epsilon, Param.deviation.Minpts, 2, Param.deviation.DeviationCamID); //lwb 当file_c不为空自动保存到D:\Log_File\PCD
                            }
                            catch (Exception e) { }
                            if (b_offset_result)
                            {
                                string msg = $"({objRT[3]:0.00},{objRT[7]:0.00},{objRT[11]:0.00})";
                                UpdateLabelContentAction?.Invoke(null, msg);

                                LogHelper.Event_LogShow("获得来料偏差：" + msg);


                                if (Param.deviation.DeviationMode == 3) //静态彩色图时保留结果
                                {
                                    string savedata = "";
                                    for (int i = 0; i < 4; i++)
                                    {
                                        for (int j = 0; j < 4; j++)
                                        {
                                            Mat_offset[i, j] = objRT[i * 4 + j];
                                            if (i * 4 + j < 15)
                                            {
                                                savedata += Mat_offset[i, j].ToString() + " ";
                                            }
                                            else
                                            {
                                                savedata += Mat_offset[i, j].ToString();
                                            }
                                        }
                                    }
                                    //保存来料偏差的Mat_offset值
                                    string path_offset = Param.configPath + "\\Mat_offset.txt";
                                    FileStream fs = new FileStream(path_offset, FileMode.OpenOrCreate);
                                    StreamWriter sw = new StreamWriter(fs, Encoding.Default);
                                    fs.Seek(0, SeekOrigin.Begin);
                                    fs.SetLength(0);
                                    sw.Write(savedata);
                                    sw.Close();
                                    fs.Close();
                                }
                                else
                                {
                                    for (int i = 0; i < 4; i++)
                                    {
                                        for (int j = 0; j < 4; j++)
                                        {
                                            Mat_offset[i, j] = i == j ? 1 : 0;
                                        }
                                    }
                                }

                                devPointCloudFileIndex++;

                                int m = changeCamera(true, false, Param.CamList[Param.deviation.DeviationCamID].GainValue, Param.CamList[Param.deviation.DeviationCamID].AlogGain, Param.CamList[Param.deviation.DeviationCamID].Exposure, Param.deviation.DeviationCamID);
                                if (m == 0)
                                {
                                    LogHelper.Event_LogShow("切换到IR相机模式！", true);
                                    DevationModifyRoi();
                                    bool ret = start_realfix(roi);
                                    if (ret)
                                    {
                                        LogHelper.Event_LogShow("设置随动模式成功！", true);

                                        prostate = ProState.Run;
                                        for (int i = 0; i < 4; i++)
                                        {
                                            Offset[i] = false;
                                        }

                                        LogHelper.Event_LogShow("已更新来料偏差进入下一工序！", true);
                                    }
                                    else
                                    {
                                        LogHelper.Event_LogShow("设置随动模式失败！", true);
                                    }
                                }
                                else
                                {
                                    LogHelper.Event_LogShow("切换到IR相机失败，返回值为：" + m.ToString(), true, LogLevel.Error);
                                    b_changeCamera_Success = false;
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("计算来料偏差失败！", true, LogLevel.Error);
                            }
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            Mat_offset[i, j] = i == j ? 1 : 0;
                        }
                    }

                    string msg = $"({Mat_offset[0, 3]:0.00},{Mat_offset[1, 3]:0.00},{Mat_offset[2, 3]:0.00}) 来料偏差已关闭";
                    UpdateLabelContentAction?.Invoke(null, msg);
                }

                if (b_offset_result)
                {
                    float[] objrt = new float[16];
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            objrt[i * 4 + j] = Mat_offset[i, j];
                        }
                    }

                    SaveDeviationDebugDataIfNeeded(objrt);
                    set_objRT(objrt);
                    New_PreTechList();

                    if (b_Restart)
                    {
                        b_Restart = false;
                    }
                    else
                    {
                        CleanData();
                    }

                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
                    {
                        if (State_Result[List_TechXMLInfo[i].GunID] != (int)StateResult.Wait)
                        {
                            UpdateGunPositionState(i);
                            State_Result[List_TechXMLInfo[i].GunID] = (int)StateResult.Wait;
                        }

                        if (Gun_Result[List_TechXMLInfo[i].GunID] != (int)StateResult.Wait)
                        {
                            UpdateGunState(i);
                            Gun_Result[List_TechXMLInfo[i].GunID] = (int)StateResult.Wait;
                        }

                        SelectInfo(List_TechXMLInfo[i].GunID);
                    }

                    GlobalData.publicData.b_Depth = false;
                    ShowPicBox();
                }
                else
                {
                    SaveDeviationDebugDataIfNeeded(null);
                    GlobalData.publicData.b_Depth = true;
                }

                b_setoff_start = false;
                if (!b_changeCamera_Success)
                {
                    OnOffSetFailedCallback?.Invoke();
                    OffSetEvent?.Invoke(false);
                }
                else
                {
                    OnOffSetCallback?.Invoke(true, true);
                    OffSetEvent?.Invoke(true);
                }

                isInOffset = true;

                // 来料偏差计算结束后（不论成功与否），发送消息给主界面，从而启用切换工程按钮
                WeakReferenceMessenger.Default.Send<string, string>("offset_done", "setoff");

                #region custom code for other trigger mode

                //if (Param.i_Mode == 5)
                //{
                //    instancePlcHZHY.TestResult = true;
                //    instancePlcHZHY.PLCEraseData();
                //}

                //if (Param.i_Mode == 6)
                //{
                //    instancePlcGFLD.bSetoffFirsted = true;

                //    if (bExecute)
                //    {
                //        instancePlcGFLD.PLCSendOffset();
                //    }

                //    if (instancePlcGFLD.prevNum != CurrPost[0])
                //    {
                //        instancePlcGFLD.prevNum = CurrPost[0];
                //    }
                //    if (instancePlcGFLD.prevNum2 != CurrPost[1])
                //    {
                //        instancePlcGFLD.prevNum2 = CurrPost[1];
                //    }
                //}

                if (Param.IsDeviation)
                {
                    if (b_offset_result && bExecute)
                    {
                        Param.deviationCompleted = "1";
                        Param.IniWrite("continue", "deviationCompleted", "1");  //做完来料偏差写1  是不是要写在有结果中
                        Param.IniWrite("continue", "preNum1", "0");
                    }
                }
                else if (bExecute)
                {
                    Param.deviationCompleted = "1";
                    Param.IniWrite("continue", "deviationCompleted", "1");  //做完来料偏差写1  是不是要写在有结果中
                    Param.IniWrite("continue", "preNum1", "0");
                }
                bSetoffFirsted = true;
                #endregion
            }
        }

        /// <summary>
        /// 当开启来料偏差调试时，保存当次的来料偏差结果
        /// </summary>
        /// <param name="data">如果入参不为空，表示来料偏差成功；否则为失败</param>
        private void SaveDeviationDebugDataIfNeeded(float[]? data)
        {
            if (!Param.IsDeviationDebugActive)
                return;

            // 当开启来料偏差调试时，保存模板图、实时点云图、配置文件、来料偏差计算结果
            var iniFile = Path.Combine(Param.configPath, "Setup.ini");
            var templateDepthFile = Path.Combine(Param.projectConfigPath, Param.Project, "Depth.txt");
            var llpcDir = Path.Combine(Param.logPath, "llpcResult");
            var realTimeDepthFile = Path.Combine(llpcDir, Param.Project, depthFileName);
            var tmpFolderPath = Path.Combine(llpcDir, $"tmp_{DateTime.Now:yyyyMMddHHmmss}");
            var resultFile = Path.Combine(tmpFolderPath, "Mat_offset.txt");

            try
            {
                Directory.CreateDirectory(tmpFolderPath);

                File.Copy(iniFile, Path.Combine(tmpFolderPath, "Setup.ini"));
                File.Copy(templateDepthFile, Path.Combine(tmpFolderPath, "TemplateDepth.txt"));
                File.Copy(realTimeDepthFile, Path.Combine(tmpFolderPath, "Depth.txt"));

                if (data != null)
                {
                    var resultString = string.Join(" ", data);
                    File.WriteAllText(resultFile, resultString);
                }

                var status = data == null ? "failed" : "success";
                var zipFile = Path.Combine(llpcDir, $"{Param.Project}_{DateTime.Now:yyyyMMdd-HHmmss}_{status}.zip");
                ZipFile.CreateFromDirectory(tmpFolderPath, zipFile, CompressionLevel.Optimal, false);
            }
            catch (Exception e)
            {
                LogHelper.Event_LogShow($"保存来料偏差调试数据失败：{e}", true, LogLevel.Error);
            }
            finally
            {
                if (Directory.Exists(tmpFolderPath))
                    Directory.Delete(tmpFolderPath, true);
            }
        }

        private void DevationModifyRoi()
        {
            if (Param.markBoardType == 1 && Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板)
            {
                roi[0] = Param.deviation.DeviationCamID;
            }
        }
        private void CleanData()
        {
            if (List_xiaBiao.Count > 0)
                List_xiaBiao.Clear();

            if (List_ResultInfo.Count > 0)
                List_ResultInfo.Clear();

            if (ListPoint_Prev.Count > 0)
                ListPoint_Prev.Clear();

            for (int i = 0; i < 4; i++)
            {
                Offset[i] = false;
                CurrPost[i] = 0;
            }

            //GunStateCollection?.Clear();
            OnGunStateCallBack?.Invoke("clear", 0, null);

            for (int i = 0; i < List_TechXMLInfo.Count; i++)
            {
                Xiabiao xia = new Xiabiao();
                xia.Gun_ID = List_TechXMLInfo[i].GunID;
                xia.index = 0;
                xia.b_Type = b_PreWork[List_TechXMLInfo[i].GunID];
                xia.b_Change = true;
                List_xiaBiao.Add(xia);
                State_Result[i] = (int)StateResult.Wait;
                Gun_Result[i] = (int)StateResult.Wait;
                GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].str_Result = "";
                ResultInfo resultInfo = new ResultInfo();
                resultInfo.xiab = new Xiabiao();
                resultInfo.Gun_ID = List_TechXMLInfo[i].GunID;
                resultInfo.result = -100;
                resultInfo.X = 0;
                resultInfo.Y = 0;
                resultInfo.Z = 0;
                resultInfo.Angel = 0;
                resultInfo.xiab = xia;
                List_ResultInfo.Add(resultInfo);

                ListPointInfo list_point = new ListPointInfo();
                list_point.listpoint = new List<ResultInfo>();
                list_point.listpoint.Add(resultInfo);
                list_point.GunID = List_TechXMLInfo[i].GunID;
                ListPoint_Prev.Add(list_point);
                //GunStateCollection?.Add(new GunStateViewModel(List_TechXMLInfo[i].GunID.ToString()));

                OnGunStateCallBack?.Invoke("add", 0, new GunStateViewModel(List_TechXMLInfo[i].GunID.ToString()));
            }
        }

        private readonly int[] radius = new int[4];
        public void ShowPicBox()
        {
            b_SS = false;
            b_BS = false;
            for (int n = 0; n < List_TechXMLInfo.Count; n++)
            {
                list_markInfo = new List<MarkInfo>();

                if (List_TechXMLInfo[n].SumNum < CurrPost[List_TechXMLInfo[n].GunID])
                {
                    LogHelper.Event_LogShow("ShowPicBox: List_TechXMLInfo[n].SumNum < CurrPost[List_TechXMLInfo[n].GunID]： SumNum=" +
                        List_TechXMLInfo[n].SumNum.ToString() + "; CurrPost=" + CurrPost[List_TechXMLInfo[n].GunID].ToString(),
                        IsShowInUi: true, LogLevel.Error);
                    return;
                }
                for (int i = 0; i < CurrPost[List_TechXMLInfo[n].GunID]; i++)
                {

                    if (b_PreWork[List_TechXMLInfo[n].GunID])
                    {
                        markInfo = List_TechXMLInfo[n].ListMark_PreWork[i];
                    }
                    else
                    {
                        markInfo = List_TechXMLInfo[n].ListMark_Work[i];
                    }

                    if ((i + 1) < CurrPost[List_TechXMLInfo[n].GunID])
                    {
                        markInfo.Color = "Green";
                        list_markInfo?.Add(markInfo);
                    }
                    else
                    {
                        radius[n] = markInfo.Radius;
                        markInfo.Radius = 0;
                        markInfo.Color = "Aquamarine";
                        list_markInfo?.Add(markInfo);
                    }

                }

                list_markInfoAll[n] = list_markInfo;

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    var curGunID = List_TechXMLInfo[i].GunID;
                    if (b_PreWork[curGunID])
                    {
                        if (List_TechXMLInfo[i].ListMark_PreWork.Count > 0)
                        {
                            for (int j = 0; j < List_TechXMLInfo[i].ListMark_PreWork.Count; j++)
                            {
                                var curMarkInfo = List_TechXMLInfo[i].ListMark_PreWork[j];

                                if ((j + 1) < CurrPost[curGunID])
                                {
                                    AddMainPageMarkBaInfoAction?.Invoke(curGunID, curMarkInfo, (j + 1).ToString(), curMarkInfo.Radius, 1, curMarkInfo.Radius);
                                    AddMainPageMarkInfoAction?.Invoke(curGunID, curMarkInfo, (j + 1).ToString(), curMarkInfo.Radius, curGunID, 2);
                                }
                                if (CurrPost[curGunID] == 1)
                                {
                                    AddMainPageMarkBaInfoAction?.Invoke(curGunID, curMarkInfo, (j + 1).ToString(), curMarkInfo.Radius, 0, curMarkInfo.Radius);
                                    AddMainPageMarkInfoAction?.Invoke(curGunID, curMarkInfo, (j + 1).ToString(), curMarkInfo.Radius, curGunID, 2);
                                }
                            }
                        }
                    }
                    else if (List_TechXMLInfo[i].ListMark_Work.Count > 0)
                    {
                        for (int j = 0; j < List_TechXMLInfo[i].ListMark_Work.Count; j++)
                        {
                            var curListMarkWork = List_TechXMLInfo[i].ListMark_Work[j];

                            // 无序模式下，不按照有序的方式进行着色
                            if (Param.IsDisorderMode)
                            {
                                if (gunsTechPoints[curGunID].finished.Contains(j))
                                {
                                    AddMainPageMarkBaInfoAction?.Invoke(curGunID, curListMarkWork, (j + 1).ToString(), curListMarkWork.Radius, 1, curListMarkWork.Radius);
                                    AddMainPageMarkInfoAction?.Invoke(curGunID, curListMarkWork, (j + 1).ToString(), curListMarkWork.Radius, List_TechXMLInfo[i].GunID, 2);
                                }
                            }
                            else
                            {
                                // 如果当前电枪的 CurrPost 为 1，表示初始状态，所有示教点都应为 SkyBlue
                                if (CurrPost[curGunID] == 1)
                                {
                                    // 这里的一个特殊情形是，在互锁模式下，CurrPost 与有序模式下不相符，导致有些点可能会被错误着色为 SkyBlue
                                    if (!(Param.IsMultiGunLockMode && finishedGunTechPairs.Contains((curGunID, CurrPost[curGunID])) && b_work_thread_start))
                                    {
                                        AddMainPageMarkBaInfoAction?.Invoke(curGunID, curListMarkWork, (j + 1).ToString(), curListMarkWork.Radius, 0, curListMarkWork.Radius);
                                        AddMainPageMarkInfoAction?.Invoke(curGunID, curListMarkWork, (j + 1).ToString(), curListMarkWork.Radius, curGunID, 2);
                                    }
                                }
                                // 将 CurrPost 中当前电枪记录的点之前的所有都标记为 Green
                                else if ((j + 1) < CurrPost[curGunID])
                                {
                                    AddMainPageMarkBaInfoAction?.Invoke(curGunID, curListMarkWork, (j + 1).ToString(), curListMarkWork.Radius, 1, curListMarkWork.Radius);
                                    AddMainPageMarkInfoAction?.Invoke(curGunID, curListMarkWork, (j + 1).ToString(), curListMarkWork.Radius, List_TechXMLInfo[i].GunID, 2);
                                }
                            }
                        }
                    }
                }

                if (!Param.IsDisorderMode)
                {
                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
                    {
                        if (b_PreWork[List_TechXMLInfo[i].GunID])
                        {
                            if (List_TechXMLInfo[i].ListMark_PreWork.Count > 0)
                            {
                                int j = CurrPost[List_TechXMLInfo[i].GunID] - 1;

                                AddMainPageMarkBaInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_PreWork[j], (j + 1).ToString(), List_TechXMLInfo[i].ListMark_PreWork[j].Radius, 0, List_TechXMLInfo[i].ListMark_PreWork[j].Radius);
                                AddMainPageMarkInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_PreWork[j], (j + 1).ToString(), List_TechXMLInfo[i].ListMark_PreWork[j].Radius, List_TechXMLInfo[i].GunID, 2);
                            }
                        }
                        else if (List_TechXMLInfo[i].ListMark_Work.Count > 0)
                        {
                            int j = CurrPost[List_TechXMLInfo[i].GunID] - 1;
                            var curGunID = List_TechXMLInfo[i].GunID;

                            // 这里的一个特殊情形是，在互锁模式下，CurrPost 与有序模式下不相符，导致有些点可能会被错误着色为 SkyBlue
                            try
                            {
                                if (!(Param.IsMultiGunLockMode && finishedGunTechPairs.Contains((curGunID, CurrPost[curGunID])) && b_work_thread_start))
                                {
                                    AddMainPageMarkBaInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_Work[j], (j + 1).ToString(), List_TechXMLInfo[i].ListMark_Work[j].Radius, 0, List_TechXMLInfo[i].ListMark_Work[j].Radius);
                                    AddMainPageMarkInfoAction?.Invoke(List_TechXMLInfo[i].GunID, List_TechXMLInfo[i].ListMark_Work[j], (j + 1).ToString(), List_TechXMLInfo[i].ListMark_Work[j].Radius, List_TechXMLInfo[i].GunID, 2);
                                }
                            }
                            catch
                            {

                            }
                        }
                    }
                }

                b_BS = true;
                b_SS = true;
            }
        }

        bool canShowPicBoxSS = true;
        public void ShowPicBoxSS()
        {
            while (true)
            {
                Thread.Sleep(10);
                try
                {
                    if (!b_SS || List_TechXMLInfo.Count <= 0)
                    {
                        continue;
                    }

                    if (prostate == ProState.Offset && canShowPicBoxSS)
                    {
                        LoadModelPic();

                        //LoadMainPageMarkCircleActionQC?.Invoke(0, null);
                        canShowPicBoxSS = false;
                    }
                    if (prostate != ProState.Offset && !canShowPicBoxSS)
                    {
                        canShowPicBoxSS = true;
                    }

                    // 这里的 i 作用是控制闪烁环的大小
                    for (int i = 0; i < 3; i++)
                    {
                        for (int n = 0; n < List_TechXMLInfo.Count; n++)
                        {
                            if (prostate == ProState.Run)
                            {
                                // 无序模式下，不添加示教点闪烁效果
                                if (!Param.IsDisorderMode)
                                {
                                    LoadMainPageMarkCircleActionSH?.Invoke(n, list_markInfoAll[n], 6 - 2 * i, CurrPost[List_TechXMLInfo[n].GunID] - 1, radius[n] + 6 * (i + 1), "YellowGreen");
                                }
                            }
                        }
                        Thread.Sleep(150);
                    }
                }
                catch (Exception)
                {
                    Thread.Sleep(10);
                    // return;
                }
            }
        }

        public void New_PreTechList()
        {
            if (List_NewPoint.Count > 0)
                List_NewPoint.Clear();
            else
                List_NewPoint = new List<NewPoint>();

            for (int i = 0; i < List_TechXMLInfo.Count; i++)
            {
                NewPoint newp = new NewPoint();
                newp.List_NewPreWork = new List<Point3D>();
                newp.List_NewWork = new List<Point3D>();
                newp.GunID = List_TechXMLInfo[i].GunID;

                if (List_TechXMLInfo[i].Info_PreWork.Count > 0)
                {
                    for (int n = 0; n < List_TechXMLInfo[i].Info_PreWork.Count; n++)
                    {
                        Point3D p = new Point3D();
                        Matrix<float> mat2 = new Matrix<float>(4, 1);
                        mat2[0, 0] = (float)List_TechXMLInfo[i].Info_PreWork[n].X;
                        mat2[1, 0] = (float)List_TechXMLInfo[i].Info_PreWork[n].Y;
                        mat2[2, 0] = (float)List_TechXMLInfo[i].Info_PreWork[n].Z;
                        mat2[3, 0] = (float)1;
                        Matrix<float> mat3 = Mat_offset * mat2;
                        p.X = mat3[0, 0];
                        p.Y = mat3[1, 0];
                        p.Z = mat3[2, 0];
                        newp.List_NewPreWork.Add(p);
                    }
                }

                if (List_TechXMLInfo[i].Info_Work.Count > 0)
                {
                    for (int n = 0; n < List_TechXMLInfo[i].Info_Work.Count; n++)
                    {
                        Point3D p = new Point3D();
                        Matrix<float> mat2 = new Matrix<float>(4, 1);
                        mat2[0, 0] = (float)List_TechXMLInfo[i].Info_Work[n].X;
                        mat2[1, 0] = (float)List_TechXMLInfo[i].Info_Work[n].Y;
                        mat2[2, 0] = (float)List_TechXMLInfo[i].Info_Work[n].Z;
                        mat2[3, 0] = (float)1;
                        Matrix<float> mat3 = Mat_offset * mat2;
                        p.X = mat3[0, 0];
                        p.Y = mat3[1, 0];
                        p.Z = mat3[2, 0];
                        newp.List_NewWork.Add(p);
                    }
                }

                List_NewPoint.Add(newp);
            }
        }
        #endregion

        #region StartStop

        private void doAfterScan(string code)
        {
            if (!GetOffsetStatus())
            {
                if (Param.i_Mode >= (int)TriggerMode.通讯控枪跳点)
                {
                    IDChangedEvent?.Invoke(code);
                }
                else
                {
                    UpdateLabelContentAction?.Invoke(code, null);
                }
            }
            else
            {
                LogHelper.Event_LogShow("来料偏差进行中,请等待......", IsShowInUi: true, logLevel: LogLevel.Warn);
            }
        }

        private void comm_DataReceived(byte[] readBuffer1)
        {
            if (readBuffer1.Length > 0)
            {
                string receive = ByteToHex(readBuffer1);
                try
                {
                    if (b_RevMsg)
                    {
                        doAfterScan(receive);
                    }
                }
                catch (Exception ex)
                {
                    ex.ToString();
                }
            }
        }

        private void ScannerListener_ScanerEvent(string codes)
        {
            if (codes.Length > 0)
            {
                try
                {
                    LogHelper.Event_LogShow("收到扫码枪输入: " + codes, IsShowInUi: true, logLevel: LogLevel.Info);
                    if (b_RevMsg)
                    {
                        doAfterScan(codes);
                    }
                }
                catch (Exception ex)
                {
                    ex.ToString();
                }
            }
        }

        public static string ByteToHex(byte[] byteArray)
        {
            int start = Environment.TickCount;//计时器
            Console.WriteLine("wait...");
            string s = string.Join(" ", byteArray.Select(static c => c.ToString("X")));
            Console.WriteLine(Math.Abs(Environment.TickCount - start));//在调试窗口可查用时
            return s;
        }

        private void StopTighten()
        {
            DoStop();
            prostate = ProState.Offset;
            LogHelper.Event_LogShow("main StopTighten：prostate = ProState.Offset");
            b_Clear = false;
            GlobalData.publicData.b_Depth = true;
            OnOffSetCallback?.Invoke(false, true);//来料偏差按钮可用

            if (Param.IsBarcodeGun)
            {
                b_RevMsg = true;
            }

            for (int i = 0; i < List_xiaBiao.Count; i++)
            {
                Xiabiao xia = new Xiabiao();
                xia.b_Change = true;
                xia.b_Type = List_xiaBiao[i].b_Type;
                xia.Gun_ID = List_xiaBiao[i].Gun_ID;
                xia.index = 0;  //lwb bug 不能是0，是从1开始的；0改为1
                List_xiaBiao[i] = xia;
                UpdateGunState(i); //将枪拧紧状态图标更新到wait
                UpdateGunPositionState(i); //将枪到位图像更新为wait
            }
            DoStart();
        }

        private void loadCSVnow()
        {
            try
            {
                string targetPath = Path.Combine(Param.configPath, "nowData.csv");
                if (File.Exists(targetPath))
                {
                    string[] data = File.ReadAllLines(targetPath);
                    if (data.Length == 0)
                        return;
                    string[] dArray1 = data[data.Length - 1].Split(",");
                    if (dArray1[0] == Param.Project)
                    {
                        for (int ii = 0; ii < data.Length; ii++)
                        {
                            string[] dArray = data[ii].Split(",");
                            if (dArray[0] != Param.Project)
                                continue;

                            GunResultViewModel model = new();
                            model.ID = int.Parse(dArray[4]);
                            model.GunID = dArray[3];
                            model.X = float.Parse(dArray[8]).ToString("F3");
                            model.Y = float.Parse(dArray[9]).ToString("F3");
                            model.Z = float.Parse(dArray[10]).ToString("F3");
                            model.NMContent = float.Parse(dArray[6]).ToString("F3");
                            model.DegContent = float.Parse(dArray[7]).ToString("F3");
                            model.GunResult = dArray[11];

                            OnGunResultCallBack.Invoke("add", 0, model);
                            GunResultListNum[int.Parse(dArray[3])]++;
                        }
                    }
                }
            }
            catch
            {
                LogHelper.Event_LogShow("重新来料偏差csv读取失败", true, LogLevel.Error);
            }

        }
        //重新来料偏差
        private readonly object resetOffFinishLock = new object();
        bool b_resetoff = false;
        public int[] reCurrPost = new int[4];
        public void resetoff()
        {
            lock (resetOffFinishLock)
            {
                try
                {
                    string targetPath1 = Path.Combine(Param.configPath, "lastData.csv");
                    string nowPath = Param.configPath + "\\nowData.csv";
                    if (File.Exists(targetPath1))
                    {
                        if (File.Exists(nowPath)) File.Delete(nowPath);
                        File.Copy(targetPath1, nowPath, true);
                    }
                    for (int k = 0; k < List_TechXMLInfo.Count; k++)
                    {
                        reCurrPost[k] = CurrPost[k];
                    }
                    b_resetoff = true;
                    StopTighten();
                    DoOffset();
                    if (File.Exists(nowPath))
                        File.Copy(nowPath, targetPath1, true);

                    Task.Run(() =>
                    {
                        while (true)
                        {
                            if (!GlobalData.publicData.b_Depth)
                            {
                                break;
                            }
                        }
                        LogHelper.Event_LogShow("来料偏差结束", true);
                        for (int i = 0; i < List_TechXMLInfo.Count; i++)
                        {

                            int currentNum = reCurrPost[i];
                            if (currentNum > 0 && currentNum <= SumNum[i])
                            {
                                //if (!GlobalData.publicData.b_Depth) //拧紧过程中
                                {
                                    //  StopTighten();
                                    bool bsuc = SwitchCurScrew(currentNum, List_TechXMLInfo[i].GunID);
                                    if (bsuc)
                                    {
                                        int num = List_TechXMLInfo[i].GunID + 1;
                                        Param.IniWrite("continue", "preNum" + num, (currentNum - 1).ToString()); //调用ParamLib库

                                        LogHelper.Event_LogShow("主界面电枪" + i + "切换序号信号并切换成功，currentNum：" + currentNum.ToString());
                                    }
                                    else
                                    {
                                        LogHelper.Event_LogShow("主界面电枪" + i + "切换序号信号但切换失败，currentNum：" + currentNum.ToString(),
                                            IsShowInUi: true, LogLevel.Error);
                                    }
                                }
                            }
                            if (currentNum > 0 && currentNum > SumNum[i])
                            {
                                LogHelper.Event_LogShow("跳转拧紧序号" + currentNum.ToString() + "，但序号超过示教最大数目" + SumNum[0].ToString());
                            }
                        }
                        b_Restart = false;
                        LogHelper.Event_LogShow("重新来料偏差跳转成功", true);
                    });

                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("重新来料偏差失败" + ex.ToString(), true, LogLevel.Error);
                }

            }
            //1.记录拷贝数据
            //2.dastop dostart
            //3.把数据读上来 重新来料偏差 相当于接续

        }
        private void loadCSV()
        {
            try
            {
                if (bSetoffFirsted == false && Param.interruptContinue == true && Param.deviationCompleted == "1") //如果是软件刚启动开始
                {
                    string targetPath = Path.Combine(Param.configPath, "lastData.csv");
                    if (!File.Exists(targetPath)) //刚打开软件就运行时，且当前个数大于1，将原先的数据加载到列表框，当前先只考虑1个枪的情况
                        return;

                    string[] data = File.ReadAllLines(targetPath);
                    if (data.Length == 0)
                        return;
                    string[] dArray1 = data[data.Length - 1].Split(",");
                    if (dArray1[0] != Param.Project)
                        return;

                    for (int ii = 0; ii < data.Length; ii++)
                    {
                        string[] dArray = data[ii].Split(",");
                        if (dArray[0] != Param.Project)
                            continue;

                        GunResultViewModel model = new();
                        model.ID = int.Parse(dArray[4]);
                        model.GunID = dArray[3];
                        model.X = float.Parse(dArray[8]).ToString("F3");
                        model.Y = float.Parse(dArray[9]).ToString("F3");
                        model.Z = float.Parse(dArray[10]).ToString("F3");
                        model.NMContent = float.Parse(dArray[6]).ToString("F3");
                        model.DegContent = float.Parse(dArray[7]).ToString("F3");
                        model.GunResult = dArray[11];

                        OnGunResultCallBack.Invoke("add", 0, model);
                        GunResultListNum[int.Parse(dArray[3])]++;
                    }
                }
            }
            catch
            {
                LogHelper.Event_LogShow("接续csv读取失败", true, LogLevel.Error);
            }

        }
        public bool LocationMode { get; set; } = true;

        string gunBarCodeStrLast = "";
        private void GunBarCodeHandle(string gunBarCodeStr)
        {
            if (!string.IsNullOrWhiteSpace(gunBarCodeStr) && gunBarCodeStr != gunBarCodeStrLast)
            {
                gunBarCodeStrLast = gunBarCodeStr;
                LogHelper.Event_LogShow("[条码]" + gunBarCodeStrLast + "准备来料");

                //Thread.Sleep(800);
                if (!GetOffsetStatus())
                {
                    UpdateLabelContentAction?.Invoke(gunBarCodeStrLast, null);
                    Task.Run(() =>
                    {
                        DoOffset();
                    });
                }
                else
                {
                    LogHelper.Event_LogShow("来料偏差进行中,请等待......", IsShowInUi: true, logLevel: LogLevel.Warn);
                }
            }
        }

        public bool DoStart()
        {
            if (b_Init)
            {
                try
                {
                    if (preoffline == false && i_FunctionIndex == FunctionIndex.MainPage)
                    {
                        b_image_thread_start = true;
                    }
                    if (Param.IsGunDoOffset && GlobalData.publicData.GunBarCodeAction == null)
                    {
                        GlobalData.publicData.GunBarCodeAction = GunBarCodeHandle;
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        Offset[i] = false;
                        CurrPost[i] = 0;
                    }
                    set_realfix_enum(Param.deviation.DeviationMode);
                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
                    {
                        if (List_TechXMLInfo[i].Info_PreWork.Count > 0 && Param.IsPreWorkModeActive)
                        {
                            Str_Work[List_TechXMLInfo[i].GunID] = "预拧";
                            b_PreWork[List_TechXMLInfo[i].GunID] = true;
                            SumNum[List_TechXMLInfo[i].GunID] = List_TechXMLInfo[i].Pre_SumNum;
                        }
                        else
                        {
                            Str_Work[List_TechXMLInfo[i].GunID] = "拧紧";
                            b_PreWork[List_TechXMLInfo[i].GunID] = false;
                            SumNum[List_TechXMLInfo[i].GunID] = List_TechXMLInfo[i].SumNum;
                        }
                    }
                    if (List_TechXMLInfo.Count != 0)
                    {
                        LoadModelPic();
                    }
                    
                    OnGunStateCallBack?.Invoke("clear", 0, null);
                    AddGradientBackground?.Invoke(false, 1, 0, 1);

                    if (List_TechXMLInfo.Count > Param.GunCommList.Count)
                    {
                        LogHelper.Event_LogShow($"示教数据中电枪个数: {List_TechXMLInfo.Count}，参数设置中电枪个数: {Param.GunCommList.Count}", true, LogLevel.Error);

                        return false;
                    }
                    bool GunConnected = true;
                    GlobalData.publicData.Err_Msg.Clear();
                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
                    {
                        if (List_TechXMLInfo[i].GunID >= Param.GunNum)
                        {
                            LogHelper.Event_LogShow("已示教数据中电枪编号与当前配置不符", true, LogLevel.Error);
                            continue;
                        }

                        if (!Param.NoGunMode && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                        {
                            if (Param.GunCommList[List_TechXMLInfo[i].GunID].GetStatus())
                            {
                                Param.GunCommList[List_TechXMLInfo[i].GunID].Close();
                            }

                            if (!Param.GunCommList[List_TechXMLInfo[i].GunID].GetStatus())
                            {
                                Param.GunCommList[List_TechXMLInfo[i].GunID].Open(Param.OutputGunLog);
                            }

                            if (Param.GunCommList[List_TechXMLInfo[i].GunID].GetStatus())
                            {
                                LogHelper.Event_LogShow("主界面：连接电枪" + List_TechXMLInfo[i].GunID);

                                GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].b_Rev = true;
                                if (!LocationMode)
                                {
                                    //if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                                    //{
                                    Param.GunCommList[List_TechXMLInfo[i].GunID].Enable();
                                    //}
                                    //else
                                    //{
                                    //    //if (Param.b_sever)
                                    //    //{
                                    //    //    Send_Msg(0, "Open," + List_TechXMLInfo[i].GunID.ToString() + ",0");
                                    //    //}
                                    //    EnableGunEvent?.Invoke(List_TechXMLInfo[i].GunID, true);
                                    //}
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("主界面：连接电枪" + List_TechXMLInfo[i].GunID + "出错", IsShowInUi: true, LogLevel.Error);
                                GunConnected = false;
                            }
                        }
                        else
                        {
                            if (Param.i_Mode == (int)TriggerMode.通讯控枪不跳点 || Param.i_Mode == (int)TriggerMode.通讯控枪跳点)
                            {
                                if (!LocationMode)
                                {
                                    EnableGunEvent?.Invoke(List_TechXMLInfo[i].GunID, true);
                                }
                                else
                                {
                                    EnableGunEvent?.Invoke(List_TechXMLInfo[i].GunID, false);
                                }
                            }
                        }
                    }

                    if (GlobalData.publicData.Err_Msg.Count > 0 || !GunConnected)
                    {
                        for (int i = 0; i < GlobalData.publicData.Err_Msg.Count; i++)
                        {
                            LogHelper.Event_LogShow(GlobalData.publicData.Err_Msg[i], true, LogLevel.Error);
                            //errorMessage = GlobalData.publicData.Err_Msg[i];
                            if (GlobalData.publicData.Err_Msg.Count > i)
                            {
                                GlobalData.publicData.Err_Msg.RemoveAt(i);
                            }
                        }
                        LogHelper.Event_LogShow("主界面：连接电枪出错", IsShowInUi: true, LogLevel.Error);

                        OnStartCallback?.Invoke(false, device_offline);
                        b_StartBtnEnable = false;
                        return false;
                    }
                    else
                    {
                        if (Param.NoGunMode)
                        {
                            LogHelper.Event_LogShow("主界面：无枪模式", IsShowInUi: true, LogLevel.Info, true);
                        }
                        else if (Param.i_Mode == (int)TriggerMode.通讯控枪不跳点 || Param.i_Mode == (int)TriggerMode.通讯控枪跳点)
                        {
                            LogHelper.Event_LogShow("主界面：通讯控枪模式", IsShowInUi: true, LogLevel.Info, true);
                        }
                        else
                        {
                            LogHelper.Event_LogShow("主界面：已连接电枪", IsShowInUi: true);
                            for (int n = 0; n < List_TechXMLInfo.Count; n++)
                            {
                                b_GunState[List_TechXMLInfo[n].GunID] = false;      //连接电枪以后会锁枪置为false
                            }
                        }

                        if (Param.IsBarcodeGun)
                        {
                            if (Param.barcodeGunCommuMethod == BarcodeGunCommuMethod.串口)
                            {
                                comm.init(Param.gunSerial.Serial, Param.gunSerial.BaudRate);
                                comm.Open();
                                if (comm.IsOpen)
                                {
                                    comm.DataReceived += new Comm.EventHandle(comm_DataReceived);
                                    byte[] send = { 0x16, 0x4d, 0x0d, 0x33, 0x31, 0x30, 0x31, 0x48, 0x30, 0x30, 0x30, 0x32, 0x2E };
                                    comm.WritePort(send, 0, send.Length);
                                    b_RevMsg = true;
                                }
                                else
                                {
                                    LogHelper.Event_LogShow("主界面：打开扫码枪串口通讯失败；", IsShowInUi: true, LogLevel.Error);
                                }
                            }
                            else if (Param.barcodeGunCommuMethod == BarcodeGunCommuMethod.Usb)
                            {
                                scannerListener.ScanerEvent += ScannerListener_ScanerEvent;
                                //bool ret = scannerListener.Start();
                                BarcodeScannerStartCallBack?.Invoke();

                                LogHelper.Event_LogShow("主界面：已开启扫码枪Usb接收", IsShowInUi: true);
                                b_RevMsg = true;
                            }
                        }

                        if (List_TechXMLInfo.Count == 0)
                        {
                            OnOffSetCallback?.Invoke(false, false);
                            LogHelper.Event_LogShow("主界面：加载" + Param.Project + ".xml 数据为空，请先示教后再进行操作", IsShowInUi: true, LogLevel.Error);
                            return false;
                        }

                        string path_rt = Param.configPath + "\\extrinsic_ils.txt";
                        if (File.Exists(path_rt))
                        {
                            char[] path_rt_c = path_rt.ToCharArray();
                            bool b_rt = readRT(path_rt_c, Param.CamNum);
                            if (b_rt)
                            {
                                LogHelper.Event_LogShow("主界面：加载" + Param.Project + "相机间对应RT矩阵", IsShowInUi: true);
                            }
                            else
                            {
                                LogHelper.Event_LogShow("主界面：加载" + Param.Project + "相机间对应RT矩阵出错", IsShowInUi: true);
                            }
                        }
                        else
                        {
                            LogHelper.Event_LogShow("主界面：加载相机间对应RT矩阵文件不存在");
                        }

                        bool b_test_Offset = false;


                        OnGunResultCallBack?.Invoke("clear", 0, null);
                        for (int ii = 0; ii < 4; ii++)
                        {
                            GunResultListNum[ii] = 0;
                        }
                        if (preoffline == false && i_FunctionIndex == FunctionIndex.MainPage)
                        {
                            b_image_thread_start = true;
                            b_work_thread_start = true;
                        }
                        else
                        {
                            StackTrace stackTrace = new StackTrace(1, true);
                            StackFrame frame = stackTrace.GetFrame(0); // 获取调用当前方法的帧

                            if (frame != null)
                            {
                                var method = frame.GetMethod();
                                LogHelper.Event_LogShow($"调用Dostart的方法是: {method.Name},preoffline:{preoffline},i_FunctionIndex:{i_FunctionIndex} ");
                            }
                        }
                        GlobalData.publicData.b_Start = true;

                        b_time = true;

                        prostate = ProState.Offset;
                        LogHelper.Event_LogShow("DoStart：prostate = ProState.Offset");

                        if (Param.IsDeviation)
                        {
                            string patternPath = GetFilePathByDeviationMode(Param.deviation.DeviationMode);

                            if (File.Exists(patternPath))
                            {
                                //判断是否和标记板重复
                                if (Param.markBoardType == 1 && Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板)
                                {
                                    if (!(File.Exists(Param.Str_Path + "left.jpg") && File.Exists(Param.Str_Path + "right.jpg")))
                                    {
                                        LogHelper.Event_LogShow("主界面：来料偏差原始图不存在，无法进行来料偏差计算", IsShowInUi: true, LogLevel.Error);
                                        OnOffSetCallback?.Invoke(false, false);

                                        return false;
                                    }
                                    //var trackingBoardTypeList = GeneralStaticMethod.ReadTxtLine(patternPath);
                                    // List<int> list = trackingBoardTypeList.Select(t => (int)(Enum.Parse<CalibBoardType_3_4>(t))).ToList<int>();
                                    // var commonElements = Param.CalibList.Select(x => x.color).ToList().Intersect(list);
                                    // if (commonElements.Any())
                                    // {
                                    //     LogHelper.Event_LogShow("主界面：随动板类型和标记板类型冲突，无法进行来料偏差计算", IsShowInUi: true, LogLevel.Error);
                                    //     OnOffSetCallback?.Invoke(false, false);

                                    //     return false;
                                    // }
                                    if (!CheckTrackingBoardType())
                                    {
                                        LogHelper.Event_LogShow("主界面：随动板类型和标记板类型冲突，无法进行来料偏差计算", IsShowInUi: true, LogLevel.Error);
                                        OnOffSetCallback?.Invoke(false, false);

                                        return false;
                                    }
                                }

                                char[] patternPathChar = patternPath.ToCharArray();
                                bool ret = false;
                                if (Param.deviation.DeviationMode < 3)
                                {
                                    ret = readPoint3d(patternPathChar);
                                }
                                else
                                {
                                    ret = read_realfix(patternPathChar);
                                }

                                if (ret)
                                {
                                    LogHelper.Event_LogShow("主界面：加载" + Param.Project + "模板深度信息", IsShowInUi: true);
                                }

                                GlobalData.publicData.b_Depth = true;
                                b_saveDepth = true;
                                OnOffSetCallback?.Invoke(false, true);
                                b_test_Offset = true;
                            }
                            else
                            {
                                LogHelper.Event_LogShow("主界面：来料偏差原始图不存在，无法进行来料偏差计算", IsShowInUi: true, LogLevel.Error);
                                OnOffSetCallback?.Invoke(false, false);

                                return false;
                            }
                        }
                        else
                        {
                            GlobalData.publicData.b_Depth = true;
                            b_saveDepth = true;
                            OnOffSetCallback?.Invoke(false, true);
                            b_test_Offset = true;
                        }

                        if (b_test_Offset)
                        {
                            LogHelper.Event_LogShow($"主界面：{Param.triggerMode}模式，等待开始作业信号……", IsShowInUi: true);

                            OnOnlyStartCallback?.Invoke(true);
                            //b_StartBtnEnable = true;
                        }
                    }

                    loadCSV();
                    if (b_resetoff)
                    {
                        loadCSVnow();
                        b_resetoff = false;
                    }
                    if (Param.interruptContinue == true && Param.deviationCompleted == "1")
                    {
                        DoOffset();
                    }
                }
                catch (Exception ex)
                {

                    LogHelper.Event_LogShow("主界面：主线程报错" + ex.Message);
                    return false;
                }

                GlobalData.publicData.b_Start = true;
                return true;
            }
            else
            {
                LogHelper.Event_LogShow("相机初始化未完成，请等待相机初始化完成后再进行操作！", IsShowInUi: true, LogLevel.Error);
                //monitorEvent.Set();
                AutoResetEventClass.SetEvent();
                return false;
            }
        }

        public bool CheckTrackingBoardType()
        {
            string patternPath = GetFilePathByDeviationMode(Param.deviation.DeviationMode);
            var trackingBoardTypeList = GeneralStaticMethod.ReadTxtLine(patternPath);
            List<int> list = trackingBoardTypeList.Select(t => (int)(Enum.Parse<CalibBoardType_3_4>(t))).ToList<int>();
            var commonElements = Param.CalibList.Select(x => x.color).ToList().Intersect(list);
            if (commonElements.Any())
            {
                return false;
            }
            return true;
        }


        public bool DoStop()
        {
            if (b_Init)
            {
                GlobalData.publicData.b_Start = false;

                //btn_Start.Text = "启 动";
                //if (pictureBox_Img.Image != null)
                //{
                //    pictureBox_Img.Image.Dispose();
                //    pictureBox_Img.Image = null;
                //}
                //if (pictureBox_Img1.Image != null)
                //{
                //    pictureBox_Img1.Image.Dispose();
                //    pictureBox_Img1.Image = null;
                //}
                //if (pictureBox_Model.Image != null)
                //{
                //    pictureBox_Model.Image.Dispose();
                //    pictureBox_Model.Image = null;
                //}

                //b_Start = false;
                GlobalData.publicData.b_Start = false;
                prostate = ProState.Stop;
                OnOffSetCallback?.Invoke(false, false);

                LogHelper.Event_LogShow("主界面：b_Start " + GlobalData.publicData.b_Start.ToString());

                b_image_thread_start = false;

                prostate = ProState.Reset;

                b_work_thread_start = false;

                gunBarCodeStrLast = "";
                if (GlobalData.publicData.GunBarCodeAction != null)
                {
                    GlobalData.publicData.GunBarCodeAction -= GunBarCodeHandle;
                }

                if (Param.IsMultiGunLockMode)
                {
                    finishedGunTechPairs.Clear();
                    List_Update.Clear();
                }

                if (Param.IsDeviation)
                {
                    StopSetoffThreadSynchronous();
                }

                if (Param.IsBarcodeGun)
                {

                    if (Param.barcodeGunCommuMethod == BarcodeGunCommuMethod.串口)
                    {
                        if (comm.IsOpen)
                        {
                            b_RevMsg = false;
                            comm.DataReceived -= new Comm.EventHandle(comm_DataReceived);
                            comm.Close();
                            LogHelper.Event_LogShow("主界面：已关闭扫码枪串口通讯");
                        }
                    }
                    else if (Param.barcodeGunCommuMethod == BarcodeGunCommuMethod.Usb)
                    {
                        scannerListener.ScanerEvent -= ScannerListener_ScanerEvent;
                        //bool ret = scannerListener.Stop();
                        BarcodeScannerStopCallBack?.Invoke();
                        LogHelper.Event_LogShow("主界面：已关闭扫码枪Usb接收", IsShowInUi: true);
                        b_RevMsg = false;
                    }
                }

                if (List_TechXMLInfo.Count > GlobalData.publicData.list_GunResult.Count)
                {
                    LogHelper.Event_LogShow($"示教数据中电枪个数: {List_TechXMLInfo.Count}，参数设置中电枪个数: {GlobalData.publicData.list_GunResult.Count}", true, LogLevel.Error);

                    return false;
                }

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    int gunId = List_TechXMLInfo[i].GunID;
                    GlobalData.publicData.list_GunResult[gunId].b_Rev = false;
                    if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                    {
                        //if (Param.GunCommList.Count > gunID)
                        if (Param.GunCommList.Count > gunId)
                        {
                            Param.GunCommList[gunId].Close();
                        }
                    }
                }

                LogHelper.Event_LogShow("主界面：已关闭电枪连接", IsShowInUi: true);
                //lock (Obj)
                //{
                //    List_img.Clear();
                //}

                b_time = false;
                //if (Param.interruptContinue == true)
                {
                    if (Clearjiexu())
                    {
                        LogHelper.Event_LogShow("清除接续数据成功！", IsShowInUi: true);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("清除接续数据失败！", IsShowInUi: true, logLevel: LogLevel.Error);
                    }
                }
                b_BS = false;
                b_SS = false;
                isInOffset = true;
                return true;
            }
            else
            {
                LogHelper.Event_LogShow("相机初始化未完成，请等待相机初始化完成后再进行操作！", IsShowInUi: true, LogLevel.Error);
                return false;
            }
        }


        #endregion

        public string GetFilePathByDeviationMode(int deviationMode)
        {
            switch (Param.DeviationModeList[deviationMode])
            {
                case DeviationMode.静态_点云:
                case DeviationMode.动态_点云_彩色图:
                case DeviationMode.动态_点云_标记板:
                    return Param.Str_Path + "Depth.txt";
                case DeviationMode.静态_彩色图:
                    return Param.Str_Path + "PM2D.txt";
                case DeviationMode.动态_彩色图:
                    return Param.Str_Path + "PM2D.txt";
                case DeviationMode.动态_标记板:
                    return Param.Str_Path + "Depth.txt";
                default:
                    return String.Empty;
            }
        }

        public List<string> GetPoseIDList(int id)
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Param.CalibList[id].poseInfo.poseNum; i++) //调用ParamLib库
            {
                list.Add((i + 1).ToString());
            }

            return list;
        }

        public bool SetLocationMode(bool enable)
        {
            bool flag = true;
            if (!Param.NoGunMode && Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
            {
                if (List_TechXMLInfo.Count == 0)
                {
                    LogHelper.Event_LogShow("没有示教数据(请先进行示教)或示教数据还未加载成功", true, LogLevel.Warn);
                    return false;
                }
                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    if (!Param.GunCommList[List_TechXMLInfo[i].GunID].GetStatus())
                    {
                        flag = false;
                    }

                }
            }
            if (!flag)
            {
                LogHelper.Event_LogShow("连接电枪不成功，请先检查电枪连接", true, LogLevel.Error);
                return false;
            }
            b_Mode = enable;
            if (Param.NoGunMode)
            {
                string s = b_Mode ? "关闭" : "开启";
                LogHelper.Event_LogShow($"目前为无枪模式，只{s}定位功能，不对电枪执行操作", true, LogLevel.Warn);
                return true;
            }
            if (b_Mode)
            {
                //LogHelper.Event_LogShow("------切换成定位模式", true);
                //LogHelper.Event_LogShow("定位模式，准备关闭电枪使能");

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                    {
                        if (!Param.GunCommList[List_TechXMLInfo[i].GunID].GetStatus())
                        {
                            Param.GunCommList[List_TechXMLInfo[i].GunID].Open(Param.OutputGunLog);
                        }

                        Param.GunCommList[List_TechXMLInfo[i].GunID].Disable();
                    }
                    else
                    {
                        //if (Param.b_sever)
                        //{
                        //    Send_Msg(0, "Close," + List_TechXMLInfo[i].GunID.ToString() + ",");
                        //}
                        EnableGunEvent?.Invoke(List_TechXMLInfo[i].GunID, false);
                    }

                }

                LogHelper.Event_LogShow("定位模式，已关闭电枪使能", true, LogLevel.Info, true);
                LogHelper.Event_LogShow("------已切换到定位模式，关闭电枪使能------", true, LogLevel.Info, true);
            }
            else
            {
                //LogHelper.Event_LogShow("------已切换到非定位模式，打开电枪使能", true, LogLevel.Info, true);
                //LogHelper.Event_LogShow("非定位模式，已打开电枪使能", true, LogLevel.Info, true);

                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                    {
                        if (!Param.GunCommList[List_TechXMLInfo[i].GunID].GetStatus())
                        {
                            Param.GunCommList[List_TechXMLInfo[i].GunID].Open(Param.OutputGunLog);
                        }

                        Param.GunCommList[List_TechXMLInfo[i].GunID].Enable();
                    }
                    else
                    {
                        //if (Param.b_sever)
                        //{
                        //    Send_Msg(0, "Open," + List_TechXMLInfo[i].GunID.ToString() + ",0");
                        //}
                        EnableGunEvent?.Invoke(List_TechXMLInfo[i].GunID, true);
                    }
                }

                LogHelper.Event_LogShow("非定位模式，已打开电枪使能", true, LogLevel.Info, true);
                LogHelper.Event_LogShow("------已切换非定位模式，打开电枪使能------", true, LogLevel.Info, true);
            }

            return true;
        }

        public event Action<float[], float[], float[]> show;
        public void LookllpcResult(double voxelsize, int removenum, bool isdown)
        {
            try
            {
                IntPtr srcDataPtr, p3DDataPtr;
                int srcSize, p3DSize;

                getPointCloud(out srcDataPtr, out srcSize, out p3DDataPtr, out p3DSize, voxelsize, removenum, isdown);

                float[] srcArray = new float[srcSize * 3];
                Marshal.Copy(srcDataPtr, srcArray, 0, srcSize * 3);
                Marshal.FreeCoTaskMem(srcDataPtr);

                float[] p3DArray = new float[p3DSize * 3];
                Marshal.Copy(p3DDataPtr, p3DArray, 0, p3DSize * 3);
                Marshal.FreeCoTaskMem(p3DDataPtr);
                //if (show != null && srcArray.Count() != 0 && p3DArray.Count() != 0 && objRT != null)
                show(srcArray, p3DArray, objRT);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("获取来料偏差数据异常" + ex.ToString(), LogLevel.Error);
            }
            //ShowTwoPointCloud showTwoPointCloud = new ShowTwoPointCloud();
            //showTwoPointCloud.ShowPoint(srcArray, p3DArray,objRT);
        }
        public bool ReTighten()
        {
            if (Param.Project != null && Param.Project != "")
            {
                b_Restart = true;
                if (List_xiaBiao.Count > 0)
                    List_xiaBiao.Clear();
                if (List_ResultInfo.Count > 0)
                    List_ResultInfo.Clear();
                if (ListPoint_Prev.Count > 0)
                    ListPoint_Prev.Clear();
                //GunStateCollection?.Clear();
                OnGunStateCallBack?.Invoke("clear", -1, null);
                for (int i = 0; i < 4; i++)
                {
                    Offset[i] = false;
                    CurrPost[i] = 0;
                }
                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    string SN = null, Type = null;

                    string str_Sql = "select * from Table_Info where Project = '" + Param.Project + "' and ProjectID = '" + Param.productID + "' and GunID = '" + List_TechXMLInfo[i].GunID.ToString() + "'";

                    if (!db.IsOpen)
                    {
                        LogHelper.Event_LogShow("数据库连接异常，请检查", true);
                        return false;
                    }

                    bool ret = db.Execute(str_Sql);
                    if (ret && db.sdr != null)
                    {
                        if (!db.sdr.HasRows)
                        {
                            LogHelper.Event_LogShow("没有你要查找的产品ID记录", true);


                            db.sdr.Close();
                            SN = "0";
                            if (List_TechXMLInfo[i].Info_PreWork.Count > 0)
                                Type = "预拧";
                            else
                                Type = "拧紧";
                        }
                        else
                        {
                            while (db.sdr.Read())
                            {
                                SN = db.sdr["SN"].ToString().Trim();
                                Type = db.sdr["Type"].ToString().Trim();
                            }
                            db.sdr.Close();
                        }
                    }

                    int num = 0;
                    if (SN != null)
                    {
                        num = Convert.ToInt32(SN);
                    }
                    if (Type != null)
                    {
                        if (Type == "预拧")
                            b_PreWork[List_TechXMLInfo[i].GunID] = true;
                        else
                            b_PreWork[List_TechXMLInfo[i].GunID] = false;
                    }

                    LogHelper.Event_LogShow("重启当前组，电枪" + List_TechXMLInfo[i].GunID.ToString() + "现当前的点为：" + SN + ",当前状态为：" + Type, true);

                    CurrPost[List_TechXMLInfo[i].GunID] = num;
                    Xiabiao xia = new Xiabiao();
                    xia.Gun_ID = List_TechXMLInfo[i].GunID;
                    xia.index = num;
                    xia.b_Type = b_PreWork[List_TechXMLInfo[i].GunID];
                    xia.b_Change = true;
                    List_xiaBiao.Add(xia);
                    State_Result[i] = (int)StateResult.Wait;
                    Gun_Result[i] = (int)StateResult.Wait;
                    GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].str_Result = "";
                    ResultInfo resultInfo = new ResultInfo();
                    resultInfo.xiab = new Xiabiao();
                    resultInfo.Gun_ID = List_TechXMLInfo[i].GunID;
                    resultInfo.result = -100;
                    resultInfo.X = 0;
                    resultInfo.Y = 0;
                    resultInfo.Z = 0;
                    resultInfo.Angel = 0;
                    resultInfo.xiab = xia;
                    List_ResultInfo.Add(resultInfo);

                    ListPointInfo list_point = new ListPointInfo();
                    list_point.listpoint = new List<ResultInfo>();
                    list_point.listpoint.Add(resultInfo);
                    list_point.GunID = List_TechXMLInfo[i].GunID;
                    ListPoint_Prev.Add(list_point);

                    //GunStateCollection?.Add(new GunStateViewModel(List_TechXMLInfo[i].GunID.ToString()));
                    OnGunStateCallBack?.Invoke("add", -1, new GunStateViewModel(List_TechXMLInfo[i].GunID.ToString()));
                }
                prostate = ProState.Offset;
                LogHelper.Event_LogShow("ReTighten：prostate = ProState.Offset");

                DoOffset();
            }
            else
            {
                LogHelper.Event_LogShow("产品ID数据为空，请做检查后再重试");
            }
            return true;
        }
        object SwitchCurScrewlock = new object();
        public bool SwitchCurScrew(int num, int gunid)
        {
            //if (CurrPost[gunid] == num)
            //{
            //    if (Param.i_Mode == 6 && GunResultListNum[0] == CurrPost[0])
            //    {                   
            //         ShowPicBox();
            //    }
            //    LogHelper.Event_LogShow("SwitchCurScrew: CurrPost[gunid] == num: gunid=" + gunid.ToString() + 
            //        "; CurrPost[gunid]：" + CurrPost[gunid].ToString()+ "; num：" + num.ToString());
            //    //return false;
            //}
            lock (SwitchCurScrewlock)          //为了解决不让多线程同时跳转时的未清空电枪状态框的问题
            {
                if (Param.Project != null && Param.Project != "")
                {
                    b_Restart = true;

                    bool bGunStateclear = false;
                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
                    {
                        if (List_TechXMLInfo[i].GunID == gunid)
                        {
                            if (num > List_TechXMLInfo[i].SumNum) //lwb  指定不能超过 List_TechXMLInfo[i].SumNum
                            {
                                LogHelper.Event_LogShow("SwitchCurScrew: num超过List_TechXMLInfo[i].SumNum，切换不成功；num="
                                    + num.ToString() + "；List_TechXMLInfo[i].SumNum：" + List_TechXMLInfo[i].SumNum.ToString(), true);
                                return false;
                            }

                            if (!bGunStateclear)
                            {
                                //OnGunStateCallBack?.Invoke("clear", -1, null); //清楚掉电枪状态和主界面下列表框信息
                                bGunStateclear = true;
                            }
                            Offset[gunid] = false;
                            //CurrPost[gunid] = 0;
                            gunNotinPlaceCount[gunid] = 0;
                            gunNotinPlaceCountEx[gunid] = 0;

                            b_PreWork[List_TechXMLInfo[i].GunID] = false;
                            LogHelper.Event_LogShow("重启当前组，电枪" + List_TechXMLInfo[i].GunID.ToString() + "现当前的点为：" + num.ToString(), true);

                            CurrPost[List_TechXMLInfo[i].GunID] = num;

                            Xiabiao xia = new Xiabiao();
                            xia.Gun_ID = List_TechXMLInfo[i].GunID;
                            xia.index = num;
                            xia.b_Type = b_PreWork[List_TechXMLInfo[i].GunID];
                            xia.b_Change = true;
                            List_xiaBiao[i] = xia;

                            State_Result[i] = (int)StateResult.Wait;
                            Gun_Result[i] = (int)StateResult.Wait;
                            GlobalData.publicData.list_GunResult[List_TechXMLInfo[i].GunID].str_Result = "";

                            GunStateViewModel gunStateViewModel = new(gunid.ToString())
                            {
                                SumContent = SumNum[List_xiaBiao[i].Gun_ID].ToString(),
                                WorkContent = Str_Work[List_xiaBiao[i].Gun_ID].ToString(),
                                NumContent = CurrPost[List_xiaBiao[i].Gun_ID].ToString()
                            };

                            OnGunStateCallBack?.Invoke("modify", i, gunStateViewModel); //重新添加每个电枪状态和主界面下列表框每个电枪信息

                            ShowPicBox();  //lwb 这个要放if (List_TechXMLInfo[i].GunID == gunid)里面，否则可能会更新下一个任务没有的枪，但该枪的CurrPost[List_TechXMLInfo[i].GunID]又没有更新，导致崩溃
                        }
                    }
                }
                else
                {
                    LogHelper.Event_LogShow("产品ID数据为空，请做检查后再重试");
                    return false;
                }

                return true;
            }
        }

        public bool SkipCurScrew()
        {
            if (GlobalData.publicData.b_Start == false)
            {
                LogHelper.Event_LogShow("不处于作业流程中，无法执行跳过当前点", true, LogLevel.Warn);
                return false;
            }

            for (int i = 0; i < List_TechXMLInfo.Count; i++)
            {
                GunStateViewModel gsv = new(List_TechXMLInfo[i].GunID.ToString());
                OnGunStateCallBack?.Invoke("modify", List_TechXMLInfo[i].GunID, gsv);

                State_Result[i] = (int)StateResult.Wait;

                SelectInfo(List_TechXMLInfo[i].GunID);

                ShowPicBox();
                //if(List_xiaBiao[i].index<= List_TechXMLInfo[i].SumNum)
                //SwitchCurScrew(List_xiaBiao[i].index, List_TechXMLInfo[i].GunID);
                if (prostate == ProState.Offset)
                {
                    workFinish();

                    for (int j = 0; j < List_TechXMLInfo.Count; j++)  //跳过当前点锁全部枪
                    {
                        if (b_GunState[List_TechXMLInfo[j].GunID])
                        {
                            if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                            {
                                Param.GunCommList[List_TechXMLInfo[j].GunID].Disable();
                            }
                            else
                            {
                                //if (Param.b_sever)
                                //    Send_Msg(0, "Close," + List_Update[0].GunID.ToString() + ",");
                                EnableGunEvent?.Invoke(List_TechXMLInfo[j].GunID, false);
                            }

                            b_GunState[List_TechXMLInfo[j].GunID] = false;
                        }
                    }

                }

                List_bResult.Clear();
            }

            return true;
        }

        public bool SkipCurScrewByGunID(int id)
        {
            for (int i = 0; i < List_TechXMLInfo.Count; i++)
            {
                if (List_TechXMLInfo[i].GunID != id)
                {
                    continue;
                }

                SelectInfo(List_TechXMLInfo[i].GunID);

                ShowPicBox();

                if (prostate == ProState.Offset)
                {
                    b_Clear = true;
                    GlobalData.publicData.b_Depth = true;
                    //来料偏差按钮可用
                    OnOffSetCallback?.Invoke(false, true);

                    if (Param.IsBarcodeGun)
                    {
                        b_RevMsg = true;
                    }

                    LogHelper.Event_LogShow($"主界面：{Param.triggerMode}模式，等待开始作业信号……", IsShowInUi: true);

                    if (List_Update.Count > 0)
                    {
                        if (b_GunState[List_Update[0].gunID])
                        {
                            if (Param.i_Mode != (int)TriggerMode.通讯控枪不跳点 && Param.i_Mode != (int)TriggerMode.通讯控枪跳点)
                            {
                                Param.GunCommList[List_Update[0].gunID].Disable();
                            }
                            else
                            {
                                //if (Param.b_sever)
                                //{
                                //    Send_Msg(0, "Close," + List_Update[0].GunID.ToString() + ",");
                                //}
                                EnableGunEvent?.Invoke(List_Update[0].gunID, false);
                            }
                        }

                        b_GunState[List_Update[0].gunID] = false;
                    }
                }

                List_bResult.Clear();
            }

            return true;
        }

        public bool DoTeaching()
        {
            try
            {
                bool b_temp = Judue_Info();
                if (b_temp)
                {
                    if (Thread_tech != null)
                    {
                        b_tech_thread_exit = true;
                        Thread_tech.Join();
                        Thread_tech = null;
                    }

                    ListPointAgv.Clear();
                    tempPointInfo.X = 0;
                    tempPointInfo.Y = 0;
                    tempPointInfo.Z = 0;
                    b_TechWrite = false;
                    b_Tech = true;


                    setCalibPoint(Calib_ID, Pose_ID);
                    //setCalibPoint(Calib_ID);

                    setPosePlaneCoef(Param.calib_Pram.ThreshValue_H_MIN, Param.calib_Pram.ThreshValue_H, Param.calib_Pram.ThreshValue_L, Param.calib_Pram.Round, Param.calib_Pram.Area, Param.calib_Pram.Radius, Param.calib_Pram.Find, Param.calib_Pram.Delta, Param.calib_Pram.Value);
                    setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis, Param.calib_Pram.FilterClosest3DPointDis,
                        Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin, Param.calib_Pram.ThetaMax,
                        Param.calib_Pram.Filter3DCulsterDis);

                    setLocationCoef(Param.markBoardHeight);
                    setDepthField(Param.markBoardDepthField);

                    setTechSampleFlag(b_Tech);

                    //OnTechCallback?.Invoke(false, null, null);
                    b_tech_thread_exit = false;
                    Thread_tech = new Thread(Work_Tech);
                    Thread_tech.Start();

                    LogHelper.Event_LogShow("开启示教线程：");
                }
            }
            catch (Exception ex)
            {

                LogHelper.Event_LogShow("示教报错：" + ex.ToString());
                //OnTechCallback?.Invoke(true,null,null);
            }

            return true;
        }

        public bool autofinish = false;
        public void AutoTeaching(int n)
        {
            autofinish = false;

            Task.Run(() =>
            {
                Param.publicData.Err_Msg.Clear();
                Param.GunCommList[n].Open(Param.OutputGunLog);//启动连接

                if (!Param.GunCommList[n].GetStatus())
                {
                    LogHelper.Event_LogShow("电枪连接出错,无法开始自动示教", true, logLevel: LogLevel.Error);
                    Param.publicData.Err_Msg.Clear();
                    autofinish = true;
                    OnTechCallback(true, null, null);

                    return;
                }

                Param.GunCommList[n].Enable();
                Param.publicData.list_GunResult[n].b_Rev = true;
                Param.publicData.list_GunResult[n].b_StartWork = true;

                do
                {
                    if (Param.publicData.list_GunResult.Count > 0 && Param.publicData.list_GunResult[n].b_Result && Param.publicData.list_GunResult[n].str_Result == "OK")
                    {
                        DoTeaching();
                        Param.publicData.list_GunResult[n].b_Result = false;
                    }

                    Thread.Sleep(10);

                } while (!autofinish);

                Param.publicData.list_GunResult[n].b_Rev = false; //调用ParamLib库
                Param.publicData.list_GunResult[n].b_StartWork = false; //调用ParamLib库
                Param.GunCommList[n].Close();

                Thread.Sleep(10);
            });

        }
        public void FinishMark(List<MarkInfo> list)
        {
            ListMarkTech = list;

            b_Mark = false;
            b_MarkSave = true;
        }


        public bool OnTechPageSaveDataEvent()
        {
            StringBuilder msgSb = new StringBuilder();
            if (List_TechInfo.Info_Work.Count > 0)
            {
                if (List_TechInfo.Info_Work.Count != i_SumNum)
                {
                    LogHelper.Event_LogShow($"示教的螺丝数量:{List_TechInfo.Info_Work.Count} 与保存的螺丝总数:{i_SumNum}不一致，请检查后再保存", true);
                    return false;
                }
                else
                {
                    for (int i = 0; i < List_TechInfo.Info_Work.Count; i++)
                    {
                        if (List_TechInfo.Info_Work[i].Calib_ID < 0)
                            msgSb.Append($"第{i + 1}点标定板编号未设置；");
                        if (List_TechInfo.Info_Work[i].p_set <= 0)
                            msgSb.Append($"第{i + 1}点电枪模型编号未选择；");
                        if (List_TechInfo.Info_Work[i].screw.ToString() == "" || List_TechInfo.Info_Work[i].screw.ToString() == null)
                            msgSb.Append($"第{i + 1}点螺丝型号未设置；");
                        if (List_TechInfo.Info_Work[i].MaxToruqe <= 0)
                            msgSb.Append($"第{i + 1}点螺丝拧紧扭矩范围未设置；");
                        if (List_TechInfo.Info_Work[i].MaxAngle < 0)
                            msgSb.Append($"第{i + 1}点螺丝拧紧角度范围未设置；");
                        if (List_TechInfo.Info_Work[i].OffSet < 2 && List_TechInfo.Info_Work[i].OffSet != 0)
                            msgSb.Append($"第{i + 1}点允许偏差值未设置；");
                        if (List_TechInfo.Info_Work[i].Index < 0 || List_TechInfo.Info_Work[i].Index > List_TechInfo.Info_Work.Count)
                            msgSb.Append($"第{i + 1}点示教点ID设置有问题；");
                        if (List_TechInfo.Info_Work[i].X == 0 && List_TechInfo.Info_Work[i].Y == 0 && List_TechInfo.Info_Work[i].Z == 0)
                            msgSb.Append($"第{i + 1}点示教坐标信息全为0；");
                    }
                }
            }
            else
            {
                LogHelper.Event_LogShow("示教点的信息为空，请检查设置后再保存", true);
                return false;
            }

            if (List_TechInfo.ListMark_Work.Count > 0)
            {
                if (List_TechInfo.ListMark_Work.Count != i_SumNum)
                {
                    LogHelper.Event_LogShow($"示教图像标记的螺丝数量:{List_TechInfo.ListMark_Work.Count} 与保存的螺丝总数:{i_SumNum}不一致，请检查后再保存", true);
                    return false;
                }
                else
                {
                    for (int i = 0; i < List_TechInfo.ListMark_Work.Count; i++)
                    {
                        if (List_TechInfo.ListMark_Work[i].Radius <= 0)
                            msgSb.Append($"第{i + 1}点螺丝示意图画圆半径未设置；");
                        if (List_TechInfo.ListMark_Work[i].X == 0 && List_TechInfo.ListMark_Work[i].Y == 0)
                            msgSb.Append($"第{i + 1}点螺丝示意图中坐标值未设置，全为0");
                    }
                }
            }
            else
            {
                LogHelper.Event_LogShow("标记螺丝示意图中保存的位置信息为空，请检查设置后再保存", true);
                return false;
            }

            if (Param.IsDeviation && !(Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板 && Param.markBoardType == 1))
            {
                if (ROIRect.Height == 0 && ROIRect.Width == 0)
                {
                    msgSb.Append("示教未设置ROI区域，全为0");
                }
            }

            if (msgSb.Length > 0)
            {
                var result = MessageBoxResult?.Invoke(msgSb.ToString());
                if (result is null)
                    return false;
            }

            var doc = XDocument.Load(xmlPath);
            var gun = doc.XPathSelectElement($"//Project//Gun[@ID='{gunID}']");
            if (gun is null)
            {
                gun = new XElement("Gun", new XAttribute("ID", gunID));
                doc.Root!.Add(gun);
            }

            var tech = gun.XPathSelectElement(".//Tech[@Type='Work']");
            if (tech is null)
            {
                tech = new XElement("Tech", new XAttribute("Type", "Work"));
                gun.Add(tech);
            }

            var sum = tech.Element("Sum");
            if (sum is null)
            {
                sum = new XElement("Sum", new XAttribute("Num", List_TechInfo.SumNum));
                tech.Add(sum);
            }
            else
            {
                var i_Num = (int)sum.Attribute("Num");
                for (int i = List_TechInfo.Info_Work.Count + 1; i <= i_Num; i++)
                {
                    tech.XPathSelectElement($"NO.[@ID='{i}']")?.Remove();
                }
                sum.SetAttributeValue("Num", List_TechInfo.SumNum);
            }
            doc.Save(xmlPath);

            WriteXMLInfo();
            b_Complete = true;
            b_TechChange = true;
            LogHelper.Event_LogShow("提交保存示教信息成功！", true);

            if (!IsMarkLocationEquals())
            {
                LogHelper.Event_LogShow("注意：重新示教后请重新设置预拧", true, LogLevel.Info, true);
            }

            bool b_New = true;
            if (List_TechXMLInfo.Count > 0)
            {
                for (int i = 0; i < List_TechXMLInfo.Count; i++)
                {
                    if (List_TechXMLInfo[i].GunID == gunID)
                    {
                        List_TechXMLInfo[i] = List_TechInfo;
                        b_New = false;
                    }
                }
            }

            if (b_New)
            {
                List_TechXMLInfo.Add(List_TechInfo);
            }

            ////判断是否有预拧设置
            ////预拧设置中螺丝位置跟当前示教中螺丝位置是否对应
            //if (List_TechXMLInfo.Count > 0)
            //{
            //    if (!IsMarkLocationEquals(List_TechXMLInfo.Where(t => t.GunID == gunID).FirstOrDefault()))
            //    {
            //        LogHelper.Event_LogShow("提示：预拧设置中螺丝位置跟当前示教中螺丝位置不对应，请重新设置预拧顺序", true, LogLevel.Error);
            //    }
            //}

            return true;
        }

        public bool IsMarkLocationEquals()
        {
            bool isMarkLocationValid = true;
            try
            {
                List<XMLInfo> techInfoList = ReadXml();

                var xmlInfo = techInfoList.Where(t => t.GunID == gunID).FirstOrDefault();

                if (xmlInfo.Info_Work == null || xmlInfo.Info_Work.Count <= 0 || xmlInfo.ListMark_Work == null || xmlInfo.ListMark_Work.Count <= 0)
                {
                    return true;
                }

                //预拧数量大于拧紧数量
                if (xmlInfo.Info_Work.Count < xmlInfo.Info_PreWork.Count || xmlInfo.ListMark_Work.Count < xmlInfo.ListMark_PreWork.Count)
                {
                    return false;
                }

                for (int i = 0; i < xmlInfo.Info_PreWork.Count; i++)
                {
                    for (int j = 0; j < xmlInfo.Info_Work.Count; j++)
                    {
                        if (CheckTeachEquals(xmlInfo.Info_PreWork[i], xmlInfo.Info_Work[j]) && CheckMarkEquals(xmlInfo.ListMark_PreWork[i], xmlInfo.ListMark_Work[j]))
                        {
                            isMarkLocationValid = true;

                            break;
                        }
                        else
                        {
                            isMarkLocationValid = false;
                        }
                    }

                    if (!isMarkLocationValid)
                    {
                        return isMarkLocationValid;
                    }
                }
            }
            catch (Exception ex)
            {
                isMarkLocationValid = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return isMarkLocationValid;

        }

        private static bool CheckMarkEquals(MarkInfo A, MarkInfo B)
        {
            return A.X == B.X && A.Y == B.Y && A.Radius == B.Radius;
        }

        private static bool CheckTeachEquals(Tech_Info A, Tech_Info B)
        {
            return A.screw.Equals(B.screw)
                && A.p_set.Equals(B.p_set)
                && A.MinToruqe.Equals(B.MinToruqe)
                && A.MaxToruqe.Equals(B.MaxToruqe)
                && A.MinAngle.Equals(B.MinAngle)
                && A.MaxAngle.Equals(B.MaxAngle)
                && A.Calib_ID.Equals(B.Calib_ID)
                && A.X.Equals(B.X)
                && A.Y.Equals(B.Y)
                && A.Z.Equals(B.Z)
                && A.CamX.Equals(B.CamX)
                && A.CamY.Equals(B.CamY)
                && A.CamZ.Equals(B.CamZ)
                && A.OffsetAngel.Equals(B.OffsetAngel)
                && A.OffSet.Equals(B.OffSet);
        }

        public string RedoTeaching()
        {
            if (i_CurrPost > 1)
            {
                i_CurrPost = i_CurrPost - 1;
            }
            else if (i_CurrPost == 1)
            {
                i_CurrPost = i_SumNum;
            }
            else
            {
                i_CurrPost = 1;
            }

            LogHelper.Event_LogShow("示教界面：重新示教当前点", true);
            return i_CurrPost.ToString();
        }

        public void SetRoiFlag(bool flag)
        {
            setRoiFlag(flag);
        }

        public bool ChangeCameraMode(bool open_ir, bool open_depth)
        {
            int n = changeCamera(open_ir, open_depth, Param.CamList[Param.deviation.DeviationCamID].Depth_Gain, Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain, Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
            if (n == 0)
            {
                LogHelper.Event_LogShow("示教：切换相机模式成功", true);
                return true;
            }
            else
            {
                LogHelper.Event_LogShow("示教：切换到相机模式失败，返回值为：" + n.ToString(), true, LogLevel.Error);
                return false;
            }
        }

        public bool ChangeCameraToIR()
        {
            try
            {
                if (Param.IsDeviation)
                {

                    int k = changeCamera(
                        true,
                        false,
                        Param.CamList[Param.deviation.DeviationCamID].GainValue,
                        Param.CamList[Param.deviation.DeviationCamID].AlogGain,
                        Param.CamList[Param.deviation.DeviationCamID].Exposure,
                        Param.deviation.DeviationCamID);
                    if (k == 0)
                    {
                        LogHelper.Event_LogShow("示教：切换到IR相机模式", true);
                        b_saveDepth = false;
                        return true;
                    }
                    else
                    {
                        LogHelper.Event_LogShow("示教：切换到IR相机失败", true, LogLevel.Error);
                        return false;
                    }
                }
            }
            catch
            {
                LogHelper.Event_LogShow("示教：切换到IR相机报错", true, LogLevel.Error);
            }
            return false;
        }

        public void SavePointModel(Rectangle rect)
        {
            if (rect.Height != 0 && rect.Width != 0)
            {
                ROIRect.X = rect.X;
                ROIRect.Y = rect.Y;
                ROIRect.Width = rect.Width;
                ROIRect.Height = rect.Height;
                bool b_Judge = true;
                if ((ROIRect.X + ROIRect.Width) > 1280)
                {
                    if (ROIRect.X > 1280)
                    {
                        b_Judge = false;
                        LogHelper.Event_LogShow("示教界面：画ROI区域超出图像范围，请重新设置；", true);
                    }
                    else
                    {
                        ROIRect.Width = 1280 - ROIRect.X;
                    }
                }
                if ((ROIRect.Y + ROIRect.Height) > 960)
                {
                    if (ROIRect.Y > 960)
                    {
                        b_Judge = false;
                        LogHelper.Event_LogShow("示教界面：画ROI区域超出图像范围，请重新设置；", true);
                    }
                    else
                    {
                        ROIRect.Height = 960 - ROIRect.Y;
                    }
                }
                if (b_Judge)
                {
                    string str = "//Project//ROI[@Num='1']";
                    bool b_temp = XMLProcess.FindXmlNode(xmlPath, str);
                    if (!b_temp)
                    {
                        XMLProcess.Insert(xmlPath, "/Project", "ROI", "Num", "1");
                        XMLProcess.Insert(xmlPath, str, "X", ROIRect.X.ToString());
                        XMLProcess.Insert(xmlPath, str, "Y", ROIRect.Y.ToString());
                        XMLProcess.Insert(xmlPath, str, "Width", ROIRect.Width.ToString());
                        XMLProcess.Insert(xmlPath, str, "Height", ROIRect.Height.ToString());
                    }
                    else
                    {
                        XMLProcess.Update(xmlPath, str, "X", ROIRect.X.ToString(), false);
                        XMLProcess.Update(xmlPath, str, "Y", ROIRect.Y.ToString(), false);
                        XMLProcess.Update(xmlPath, str, "Width", ROIRect.Width.ToString(), false);
                        XMLProcess.Update(xmlPath, str, "Height", ROIRect.Height.ToString(), false);
                    }

                    LogHelper.Event_LogShow("示教界面：保存ROI", true);
                    if (Param.IsDeviation)
                    {
                        LogHelper.Event_LogShow("示教界面：保存深度点云信息完成", true);

                        b_saveDepth = true;
                        b_temp = false;

                        int n = changeCamera(false, true, Param.CamList[Param.deviation.DeviationCamID].Depth_Gain, Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain, Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
                        if (n == 0)
                        {
                            b_temp = true;
                            LogHelper.Event_LogShow("示教：切换到Depth相机模式", true);
                        }
                        else
                        {
                            LogHelper.Event_LogShow("示教：切换到Depth相机失败，返回值为：" + n.ToString(), true, LogLevel.Error);
                            return;
                        }

                        if (b_temp)
                        {

                            string path_file = Param.Str_Path + "\\Depth.txt";

                            if (File.Exists(path_file))
                            {
                                File.Delete(path_file);
                            }

                            if (ROIRect.Height == 0 && ROIRect.Width == 0)
                            {
                                roi[0] = 0;
                                roi[1] = 1280;
                                roi[2] = 0;
                                roi[3] = 960;
                            }
                            else
                            {
                                roi[0] = ROIRect.X;
                                roi[1] = ROIRect.X + ROIRect.Width;
                                roi[2] = ROIRect.Y;
                                roi[3] = ROIRect.Y + ROIRect.Height;
                            }

                            roi[4] = (int)(Param.deviation.MinHeight * 1000);
                            roi[5] = (int)(Param.deviation.MaxHeight * 1000);

                            LogHelper.Event_LogShow("示教：ROI 区域：(" + roi[0].ToString() + "," + roi[1].ToString() + "," + roi[2].ToString() + "," + roi[3].ToString() + "," + roi[4].ToString() + "," + roi[5].ToString() + ")");

                            char[] file_c = path_file.ToCharArray();

                            int m = fetchFilterP3d(roi, file_c, 0, Param.deviation.DeviationCamID); //lwb 1改为0，通过file_c是否为空来控制是否保存点云，flag控制是否离线还是在线加载
                            if (m == 0)
                            {
                                LogHelper.Event_LogShow("示教：保存Depth信息完成;");

                                if (!Param.IsDeviation)
                                    return;

                                int k = changeCamera(true, false, Param.CamList[Param.deviation.DeviationCamID].GainValue, Param.CamList[Param.deviation.DeviationCamID].AlogGain, Param.CamList[Param.deviation.DeviationCamID].Exposure, Param.deviation.DeviationCamID);
                                if (k == 0)
                                {
                                    LogHelper.Event_LogShow("示教：切换到IR相机模式", true);
                                    b_saveDepth = false;

                                    //判断文件大小
                                    FileInfo fi = new FileInfo(Param.Str_Path + "Depth.txt");
                                    if (fi.Length == 0)
                                    {
                                        //为空
                                        LogHelper.Event_LogShow("保存深度图信息数据为空，请检查ROI设置后再保存", true, LogLevel.Error);
                                    }
                                }
                                else
                                {
                                    LogHelper.Event_LogShow("示教：切换到IR相机失败，返回值为：" + k.ToString(), true, LogLevel.Error);
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("示教：获取Depth信息失败;", true, LogLevel.Error);
                            }
                        }
                    }
                    else
                    {
                        LogHelper.ShowRXMsg("示教：未设置来料偏差模式，请重新设置后再试");
                    }

                }
            }
            else
            {
                LogHelper.Event_LogShow("示教界面：未设置ROI，请重新进行操作", true, LogLevel.Error);
            }
        }

        public void SaveRealfixModel(Rectangle rect)
        {
            if (rect.Height != 0 && rect.Width != 0)
            {
                ROIRect.X = rect.X;
                ROIRect.Y = rect.Y;
                ROIRect.Width = rect.Width;
                ROIRect.Height = rect.Height;
                bool b_Judge = true;
                if ((ROIRect.X + ROIRect.Width) > 1280)
                {
                    if (ROIRect.X > 1280)
                    {
                        b_Judge = false;
                        LogHelper.Event_LogShow("示教界面：画ROI区域超出图像范围，请重新设置；", true);
                    }
                    else
                    {
                        ROIRect.Width = 1280 - ROIRect.X;
                    }
                }
                if ((ROIRect.Y + ROIRect.Height) > 960)
                {
                    if (ROIRect.Y > 960)
                    {
                        b_Judge = false;
                        LogHelper.Event_LogShow("示教界面：画ROI区域超出图像范围，请重新设置；", true);
                    }
                    else
                    {
                        ROIRect.Height = 960 - ROIRect.Y;
                    }
                }
                if (b_Judge)
                {
                    string str = "//Project//ROI[@Num='1']";
                    bool b_temp = XMLProcess.FindXmlNode(xmlPath, str);
                    if (!b_temp)
                    {
                        XMLProcess.Insert(xmlPath, "/Project", "ROI", "Num", "1");
                        XMLProcess.Insert(xmlPath, str, "X", ROIRect.X.ToString());
                        XMLProcess.Insert(xmlPath, str, "Y", ROIRect.Y.ToString());
                        XMLProcess.Insert(xmlPath, str, "Width", ROIRect.Width.ToString());
                        XMLProcess.Insert(xmlPath, str, "Height", ROIRect.Height.ToString());
                    }
                    else
                    {
                        XMLProcess.Update(xmlPath, str, "X", ROIRect.X.ToString(), false);
                        XMLProcess.Update(xmlPath, str, "Y", ROIRect.Y.ToString(), false);
                        XMLProcess.Update(xmlPath, str, "Width", ROIRect.Width.ToString(), false);
                        XMLProcess.Update(xmlPath, str, "Height", ROIRect.Height.ToString(), false);
                    }

                    LogHelper.Event_LogShow("示教界面：保存ROI", true);
                }
            }

            string patternFile = GetFilePathByDeviationMode(Param.deviation.DeviationMode);

            if (File.Exists(patternFile) && !(Param.markBoardType == 1 && Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板))
            {
                File.Delete(patternFile);
            }

            if (ROIRect.Height == 0 && ROIRect.Width == 0)
            {
                roi[0] = 0;
                roi[1] = 1280;
                roi[2] = 0;
                roi[3] = 960;
            }
            else
            {
                roi[0] = ROIRect.X;
                roi[1] = ROIRect.X + ROIRect.Width;
                roi[2] = ROIRect.Y;
                roi[3] = ROIRect.Y + ROIRect.Height;
            }
            roi[4] = (int)(Param.deviation.MinHeight * 1000);
            roi[5] = (int)(Param.deviation.MaxHeight * 1000);

            char[] patternFileChar = patternFile.ToCharArray();
            DevationModifyRoi();
            bool ret = save_realfix(patternFileChar, roi);
            if (!ret)
            {
                LogHelper.Event_LogShow("保存realfix模板失败!", true);
            }
        }

        public void SavePositonBox()
        {
            string str = "//Project//PositonBox[@Num='1']";
            bool b_temp = XMLProcess.FindXmlNode(xmlPath, str);
            if (!b_temp)
            {
                XMLProcess.Insert(xmlPath, "/Project", "PositonBox", "Num", "1");
                XMLProcess.Insert(xmlPath, str, "X", PositionBoxRect.X.ToString());
                XMLProcess.Insert(xmlPath, str, "Y", PositionBoxRect.Y.ToString());
                XMLProcess.Insert(xmlPath, str, "Width", PositionBoxRect.Width.ToString());
                XMLProcess.Insert(xmlPath, str, "Height", PositionBoxRect.Height.ToString());
                XMLProcess.Insert(xmlPath, str, "id", PositionBoxCameraId.ToString());
            }
            else
            {
                XMLProcess.Update(xmlPath, str, "X", PositionBoxRect.X.ToString(), false);
                XMLProcess.Update(xmlPath, str, "Y", PositionBoxRect.Y.ToString(), false);
                XMLProcess.Update(xmlPath, str, "Width", PositionBoxRect.Width.ToString(), false);
                XMLProcess.Update(xmlPath, str, "Height", PositionBoxRect.Height.ToString(), false);
                XMLProcess.Update(xmlPath, str, "id", PositionBoxCameraId.ToString(), false);
            }

            LogHelper.Event_LogShow("示教界面：保存工件位置框完成", true);
        }

        #region 标定

        public bool DoCalibration(int calibIndex, int poseIndex)
        {
            if (Thread_Calib != null)
            {
                b_Calib = false;

                if (Thread_Calib.ThreadState != System.Threading.ThreadState.WaitSleepJoin)
                {
                    Thread_Calib.Join();
                }

                Thread_Calib = null;
            }

            setCalibPoint(calibIndex, poseIndex);
            setCalibCamID(Param.CamID);

            setPosePlaneCoef(Param.calib_Pram.ThreshValue_H_MIN, Param.calib_Pram.ThreshValue_H, Param.calib_Pram.ThreshValue_L, Param.calib_Pram.Round, Param.calib_Pram.Area, Param.calib_Pram.Radius, Param.calib_Pram.Find, Param.calib_Pram.Delta, Param.calib_Pram.Value);
            setLocationCoef(Param.markBoardHeight);
            setDepthField(Param.markBoardDepthField);

            setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis, Param.calib_Pram.FilterClosest3DPointDis,
                        Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin, Param.calib_Pram.ThetaMax,
                        Param.calib_Pram.Filter3DCulsterDis);

            b_Calib = true;
            LogHelper.Event_LogShow("标定页面：设置Calib参数", true);
            setCalibFlag(b_Calib, 200);

            LogHelper.Event_LogShow("> 开始标定", IsShowInUi: true);

            StringBuilder errorinfo = new StringBuilder(150);
            if (Param.markBoardType == 0)
            {
                byte[] data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
                //ushort[] data_depth = new ushort[640 * 480];
                byte[] data_IR_L = new byte[1280 * 960 * Param.CamNum];
                byte[] data_IR_R = new byte[1280 * 960 * Param.CamNum];
                int[] classs = new int[8];
                //byte[] errorinfo=new byte[126];

                int error = fetch_comp(data_IR_L, data_IR_R, data_rgb, new float[24], classs, errorinfo);
                if (error < 0)
                {
                    //string errormessage= System.Text.Encoding.Default.GetString(errorinfo);
                    //errormessage = System.Text.Encoding.ASCII.GetString(errorinfo);
                    OnCalibCallback?.Invoke(true, false, "标定失败");
                    string errorstr = errorinfo.ToString();
                    if (errorstr.Contains("拍照失败"))
                    {
                        LogHelper.Event_LogShow(errorstr, IsShowInUi: true, LogLevel.Error);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("标记板识别出错，请先在调参工具中调试识别参数", IsShowInUi: true, LogLevel.Error);
                        LogHelper.Event_LogShow(errorstr, LogLevel.Error);
                    }
                    b_Calib = false;
                    return false;
                }
                else
                {

                    if (classs[1] != -1 && classs.Where(x => x != -1).Distinct().ToArray().Length > 1)
                    {
                        OnCalibCallback?.Invoke(true, false, "标定失败");
                        LogHelper.Event_LogShow("有多种类型标记板在视野中", IsShowInUi: true, LogLevel.Error);
                        b_Calib = false;
                        return false;
                    }
                    if (classs[0] == -1)
                    {
                        OnCalibCallback?.Invoke(true, false, "标定失败");
                        LogHelper.Event_LogShow("没有标记板在视野中", IsShowInUi: true, LogLevel.Error);
                        b_Calib = false;
                        return false;
                    }
                    else
                    {
                        if (Param.CalibList[calibIndex].color != classs[0])
                        {
                            OnCalibCallback?.Invoke(true, false, "标定失败");
                            LogHelper.Event_LogShow("标记板类型错误", IsShowInUi: true, LogLevel.Error);
                            b_Calib = false;
                            return false;
                        }
                    }
                }
            }
            else if (Param.markBoardType == 1)
            {
                int[] classs = new int[24];
                int error = fetch_comp_3_4(classs, errorinfo);
                if (error != 0)
                {
                    OnCalibCallback?.Invoke(true, false, "标定失败");
                    string errorstr = errorinfo.ToString();
                    if (errorstr.Contains("拍照失败"))
                    {
                        LogHelper.Event_LogShow(errorstr, IsShowInUi: true, LogLevel.Error);
                    }
                    else if (errorstr.Contains("non-existent Marker"))
                    {
                        LogHelper.Event_LogShow("无标定板方式，没有标记板在视野中", IsShowInUi: true, LogLevel.Error);
                    }
                    else if (errorstr.Contains("same ID"))
                    {
                        LogHelper.Event_LogShow("无标定板方式，有相同类型标记板在视野中", IsShowInUi: true, LogLevel.Error);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("无标定板方式，标记板识别出错，请先修改识别参数", IsShowInUi: true, LogLevel.Error);
                    }
                    LogHelper.Event_LogShow(errorstr, LogLevel.Error);
                    b_Calib = false;
                    return false;
                }
                else
                {

                    if (classs[1] != -1 && classs.Where(x => x != -1).Distinct().ToArray().Length > 1)
                    {
                        OnCalibCallback?.Invoke(true, false, "标定失败");
                        LogHelper.Event_LogShow("无标定板方式，有多种类型标记板在视野中", IsShowInUi: true, LogLevel.Error);
                        b_Calib = false;
                        return false;
                    }
                    if (classs[0] == -1)
                    {
                        OnCalibCallback?.Invoke(true, false, "标定失败");
                        LogHelper.Event_LogShow("无标定板方式，没有标记板在视野中", IsShowInUi: true, LogLevel.Error);
                        b_Calib = false;
                        return false;
                    }
                    else
                    {
                        if (Param.CalibList[calibIndex].color != classs[0])
                        {
                            OnCalibCallback?.Invoke(true, false, "标定失败");
                            LogHelper.Event_LogShow($"无标定板方式，标记板类型错误，需要的标记板类型：{(CalibBoardType_3_4)(Param.CalibList[calibIndex].color)},视野中的标记板类型：{(CalibBoardType_3_4)(classs[0])}", IsShowInUi: true, LogLevel.Error);
                            b_Calib = false;
                            return false;
                        }
                    }
                }
            }

            int calibID = Param.CalibList[calibIndex].Calib_ID;
            Thread_Calib = new Thread(() => Calib_Work(calibID, poseIndex));
            Thread_Calib.Start();

            return true;
        }

        public bool DoCalibByBoard(int calibIndex, int poseIndex)
        {
            if (Param.calibBoardType == Param.CalibList[calibIndex].color)
            {
                LogHelper.Event_LogShow("选择的标定板类型和标记板类型冲突，请检查标定设置！", IsShowInUi: true, LogLevel.Error);
                OnCalibCallback?.Invoke(true, false, "标定失败");
                return false;
            }

            setCalibPoint(calibIndex, poseIndex);
            setCalibCamID(Param.CamID);
            StringBuilder errorinfo = new StringBuilder(150);
            if (Param.markBoardType == 1)
            {
                setDepthField(300);
                float[] outPoint1 = new float[3];
                float[] inPoint1 = new float[3] { Param.headData[Param.headType][1] + 90, Param.headData[Param.headType][0], Param.headData[Param.headType][2] };

                int ret1 = calibByBoard(inPoint1, outPoint1, Param.calibBoardType, Param.CamID, errorinfo);
                if (ret1 == 0)
                {
                    if (Param.CalibList.Count > Param.CalibList[calibIndex].Calib_ID)
                    {
                        Calib_Info calib = Param.CalibList[calibIndex];
                        if (poseIndex < calib.poseInfo.poseNum)
                        {
                            PoseData poseData = new PoseData();
                            poseData.x = outPoint1[0];
                            poseData.y = outPoint1[1];
                            poseData.z = outPoint1[2];
                            calib.poseInfo.poseDatas[poseIndex] = poseData;
                        }
                        else
                        {
                            LogHelper.Event_LogShow("非法的poseIndex", IsShowInUi: true);
                        }

                        //calib.PoseX = outPoint[0];
                        //calib.PoseY = outPoint[1];
                        //calib.PoseZ = outPoint[2];

                        Param.CalibList[calibIndex] = calib;

                        //修改配置文件
                        Param.SaveCalibInfo(calibIndex, calib, poseIndex);

                        LogHelper.Event_LogShow("标定成功", IsShowInUi: true);
                        OnCalibCallback?.Invoke(true, true, "标定成功");
                        setDepthField(Param.markBoardDepthField);
                        return true;
                    }
                    else
                    {
                        LogHelper.Event_LogShow("有标定板方式，找不到标记板", IsShowInUi: true, LogLevel.Error);
                        OnCalibCallback?.Invoke(true, false, "标定失败，请重新标定！");
                    }
                }
                else if (errorinfo.ToString().Contains("same ID"))
                {
                    Match match = Regex.Match(errorinfo.ToString(), @"same ID\s+(\d+)");

                    if (Param.calibBoardType.ToString() == match.Groups[1].Value)
                    {
                        LogHelper.Event_LogShow("有标定板方式，视野中存在重复的标定板！", IsShowInUi: true, LogLevel.Error);
                        OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                    }
                    else
                    {
                        LogHelper.Event_LogShow($"有标定板方式，视野中存在重复的标记板{(CalibBoardType_3_4)(Convert.ToInt32(match.Groups[1].Value))}！", IsShowInUi: true, LogLevel.Error);
                        OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                    }
                    
                }
                else if (errorinfo.ToString() == "NULL id in fixture's board!" || errorinfo.ToString() == "NULL id in gun's and fixture's board!")
                {
                    LogHelper.Event_LogShow("有标定板方式，标定板不存在，请检查标定设置！", IsShowInUi: true, LogLevel.Error);
                    OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                }
                else if (errorinfo.ToString() == "NULL id in gun's board!")
                {
                    LogHelper.Event_LogShow($"有标定板方式，标记板{(CalibBoardType_3_4)(Param.CalibList[calibIndex].color)}不存在，请检查标定设置！", IsShowInUi: true, LogLevel.Error);
                    OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                }
                else if (errorinfo.ToString().Contains("large"))
                {
                    LogHelper.Event_LogShow("有标定板方式，标定板和标记板高度差太大，请重新标定！", IsShowInUi: true, LogLevel.Error);
                    OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                }
                else
                {
                    LogHelper.Event_LogShow("有标定板方式，标定失败，请重新标定！", IsShowInUi: true, LogLevel.Error);
                    OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                }
                setDepthField(Param.markBoardDepthField);
                return false;
            }

            int idx = Param.CamID;
            float[] outPoint = new float[3];

            int ret = calibByBoard(Param.headData[Param.headType], outPoint, Param.calibBoardType, idx, errorinfo);
            if (ret == 0)
            {
                if (Param.CalibList.Count > Param.CalibList[calibIndex].Calib_ID)
                {
                    Calib_Info calib = Param.CalibList[calibIndex];
                    if (poseIndex < calib.poseInfo.poseNum)
                    {
                        PoseData poseData = new PoseData();
                        poseData.x = outPoint[0];
                        poseData.y = outPoint[1];
                        poseData.z = outPoint[2];
                        calib.poseInfo.poseDatas[poseIndex] = poseData;
                    }
                    else
                    {
                        LogHelper.Event_LogShow("非法的poseIndex", IsShowInUi: true);
                    }

                    //calib.PoseX = outPoint[0];
                    //calib.PoseY = outPoint[1];
                    //calib.PoseZ = outPoint[2];

                    Param.CalibList[calibIndex] = calib;

                    //修改配置文件
                    Param.SaveCalibInfo(calibIndex, calib, poseIndex);

                    LogHelper.Event_LogShow("标定成功", IsShowInUi: true);
                    OnCalibCallback?.Invoke(true, true, "标定成功");
                }
                else
                {
                    LogHelper.Event_LogShow("找不到标记板", IsShowInUi: true, LogLevel.Error);
                    OnCalibCallback?.Invoke(true, false, "找不到标记板,请重新标定！");
                }
            }
            else if (ret == -601)
            {
                LogHelper.Event_LogShow("标定板不存在，请检查标定设置！", IsShowInUi: true, LogLevel.Error);
                OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
            }
            else if (ret == -701)
            {
                LogHelper.Event_LogShow("标记板不存在，请检查标定设置！", IsShowInUi: true, LogLevel.Error);
                OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
            }
            else
            {
                LogHelper.Event_LogShow("标定失败，请重新标定！", IsShowInUi: true, LogLevel.Error);
                OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
            }

            return (ret == 0) ? true : false;
        }

        void Calib_Work(int calibId, int poseIndex)
        {
            try
            {
                //OnCalibCallback?.Invoke(false, false,"");
                while (b_Calib)
                {
                    Thread.Sleep(10);
                    bool b_t = getCalibFlag();
                    if (!b_t)
                        continue;

                    //b_saveDepth = true;
                    LogHelper.Event_LogShow("标定界面：标定已完成");
                    float[] pointf = new float[3];
                    bool b_temp = calibByCenter(pointf);
                    if (b_temp)
                    {
                        if (Param.CalibList.Count > calibId)
                        {
                            Calib_Info calib = Param.CalibList[calibId];
                            if (poseIndex < calib.poseInfo.poseNum)
                            {
                                PoseData poseData = new PoseData();
                                poseData.x = pointf[0];
                                poseData.y = pointf[1];
                                poseData.z = pointf[2];
                                calib.poseInfo.poseDatas[poseIndex] = poseData;
                            }
                            else
                            {
                                LogHelper.Event_LogShow("非法的poseIndex", IsShowInUi: true);
                            }

                            Param.CalibList[calibId] = calib;

                            //修改配置文件
                            Param.SaveCalibInfo(calibId, calib, poseIndex);

                            LogHelper.Event_LogShow("> 标定成功", IsShowInUi: true);
                            OnCalibCallback?.Invoke(true, true, "标定成功");
                        }
                        else
                        {
                            LogHelper.Event_LogShow("> 找不到标记板", IsShowInUi: true, LogLevel.Error);
                            OnCalibCallback?.Invoke(true, false, "找不到标记板,请重新标定！");
                        }
                    }
                    else
                    {
                        LogHelper.Event_LogShow("> 标定失败，请重新标定！", IsShowInUi: true, LogLevel.Error);
                        OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                    }
                    b_Calib = false;
                }
            }
            catch (ThreadInterruptedException)
            {
                LogHelper.Event_LogShow("> 标定失败，请重新标定！", IsShowInUi: true, LogLevel.Error);
                OnCalibCallback?.Invoke(true, false, "标定失败,请重新标定！");
                b_Calib = false;
            }
        }

        #endregion

        public void UpdateProjectId(string text)
        {
            if (!String.IsNullOrEmpty(text))
            {
                if (Param.i_Mode >= 2)
                {
                    Param.productID = text;
                }
                else
                {
                    if (!String.Equals(Param.productID, text))
                    {
                        Param.productID = text;
                        //if (Param.i_Mode == 1)
                        {
                            if (GlobalData.publicData.b_Depth)
                            {
                                if (prostate == ProState.Offset && isInOffset)
                                {
                                    isInOffset = false;
                                    //扫码枪模式
                                    if (Param.IsBarcodeGun)
                                    {
                                        b_Restart = false;
                                        if (DoOffset())
                                        {
                                            OnCameraOfflineCallback?.Invoke();
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public void UpdateProjectName(string text)
        {
            Param.Project = text;
            if (!String.IsNullOrEmpty(Param.Project))
            {

                if (!Directory.Exists(Param.Str_Path))
                {
                    Directory.CreateDirectory(Param.Str_Path);
                }
            }
            Param.IniWrite("Config", "project", Param.Project);
        }

        public void Curr_TextChangedHandler(string text)
        {
            if (text != i_CurrPost.ToString())
            {
                var _text = "当前位置";
                bool _btemp = Param.Estimate("int", ref _text, text, 0, 100);
                if (_btemp)
                {
                    i_CurrPost = Convert.ToInt32(text);

                    if (i_CurrPost > 1 && i_CurrPost < i_SumNum)
                        LogHelper.Event_LogShow("示教界面：进入" + i_CurrPost.ToString() + "位置示教", true);

                }
            }

            if (b_Create)
            {
                if (List_WorkLimit.Count > 0)
                {
                    if (i_CurrPost <= i_SumNum)
                    {
                        Min_Angle = List_WorkLimit[i_CurrPost - 1].MinAngle;
                        Max_Angle = List_WorkLimit[i_CurrPost - 1].MaxAngle;
                        Min_Torque = List_WorkLimit[i_CurrPost - 1].MinToruqe;
                        Max_Torque = List_WorkLimit[i_CurrPost - 1].MaxToruqe;
                    }
                }
                OnCurrentPostTextChangedCallback?.Invoke(b_Create, Max_Angle.ToString(), Min_Angle.ToString(), Min_Torque.ToString(), Max_Torque.ToString(),
                    Angel_OffSet.ToString(), i_OffSet.ToString(), i_Radius.ToString(), null, null, null, null);
            }
            else
            {
                if (List_TechInfo.Info_Work.Count >= i_CurrPost)
                {
                    i_OffSet = List_TechInfo.Info_Work[i_CurrPost - 1].OffSet;
                    i_Radius = List_TechInfo.ListMark_Work[i_CurrPost - 1].Radius;
                    str_Model = List_TechInfo.Info_Work[i_CurrPost - 1].p_set.ToString();
                    str_Type = List_TechInfo.Info_Work[i_CurrPost - 1].screw.ToString();
                    Min_Angle = List_TechInfo.Info_Work[i_CurrPost - 1].MinAngle;
                    Max_Angle = List_TechInfo.Info_Work[i_CurrPost - 1].MaxAngle;
                    Min_Torque = List_TechInfo.Info_Work[i_CurrPost - 1].MinToruqe;
                    Max_Torque = List_TechInfo.Info_Work[i_CurrPost - 1].MaxToruqe;
                    Angel_OffSet = (float)List_TechInfo.Info_Work[i_CurrPost - 1].OffsetAngel;
                    Calib_ID = List_TechInfo.Info_Work[i_CurrPost - 1].Calib_ID;
                    Pose_ID = List_TechInfo.Info_Work[i_CurrPost - 1].poseID;

                    OnCurrentPostTextChangedCallback?.Invoke(b_Create, Max_Angle.ToString(), Min_Angle.ToString(), Min_Torque.ToString(), Max_Torque.ToString(),
         Angel_OffSet.ToString(), i_OffSet.ToString(), i_Radius.ToString(), str_Model, str_Type, Calib_ID.ToString(), Pose_ID.ToString());
                }
            }
        }

        public string MarkCacheXmlPath => Path.Combine(Param.Str_Path, "Cache.xml");
        public string MarkCacheJPGPath => Path.Combine(Param.Str_Path, "Model-1.jpg");

        public void ListInfoWorkShow()
        {
            try
            {
                OnTeachWorkCallBack.Invoke("clear", -1, null);
                ListMarkTech.Clear();
                for (int i = 0; i < List_TechInfo.Info_Work.Count; i++)
                {
                    MarkInfo newMark = new MarkInfo();
                    newMark.X = (int)(List_TechInfo.ListMark_Work[i].X);
                    newMark.Y = (int)(List_TechInfo.ListMark_Work[i].Y);
                    newMark.Radius = List_TechInfo.ListMark_Work[i].Radius;
                    ListMarkTech.Add(newMark);

                    var vm = TechWorkViewModel.CreateFrom(List_TechInfo.Info_Work[i], List_TechInfo.ListMark_Work[i]);
                    OnTeachWorkCallBack?.Invoke("add", -1, vm);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), true, LogLevel.Error);
            }

        }

        public void ListInfoWorkShow1()
        {
            try
            {
                OnTeachWorkCallBack.Invoke("clear", -1, null);
                //ListMarkTech.Clear();
                if (List_TechInfo.Info_Work.Count != 0)
                {
                    for (int i = 0; i < List_TechInfo.Info_Work.Count; i++)
                    {
                        //MarkInfo newMark = new MarkInfo();
                        //newMark.X = (int)(List_TechInfo.ListMark_Work[i].X);
                        //newMark.Y = (int)(List_TechInfo.ListMark_Work[i].Y);
                        //newMark.Radius = List_TechInfo.ListMark_Work[i].Radius;
                        //ListMarkTech.Add(newMark);

                        var vm = TechWorkViewModel.CreateFrom(List_TechInfo.Info_Work[i], List_TechInfo.ListMark_Work[i]);
                        OnTeachWorkCallBack?.Invoke("add", -1, vm);
                    }
                }
                else
                {
                    //for (int i = 0; i < List_TechInfo.ListMark_Work.Count; i++)
                    //{
                    //    MarkInfo newMark = new MarkInfo();
                    //    newMark.X = (int)(List_TechInfo.ListMark_Work[i].X);
                    //    newMark.Y = (int)(List_TechInfo.ListMark_Work[i].Y);
                    //    newMark.Radius = List_TechInfo.ListMark_Work[i].Radius;
                    //    ListMarkTech.Add(newMark);
                    //}
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), true, LogLevel.Error);
            }

        }

        private List<XMLInfo> ReadXmlMark()
        {
            List<XMLInfo> listTeachInfo = new List<XMLInfo>();
            try
            {
                string xmlPath = MarkCacheXmlPath;
                XMLProcess XMLhelp = new XMLProcess(xmlPath);

                if (!EnsureXmlExists(xmlPath))
                    return listTeachInfo;

                var doc = XDocument.Load(xmlPath);
                var project = doc.Root;

                if (!project.Elements().Any())
                    return listTeachInfo;

                foreach (var gun in project.Elements("Gun"))
                {
                    var xmlInfo = new XMLInfo
                    {
                        Info_Work = new(),
                        Info_PreWork = new(),
                        ListMark_PreWork = new(),
                        ListMark_Work = new(),
                        GunID = Convert.ToInt32(gun.Attribute("ID").Value)
                    };

                    // Work
                    var work = gun.Elements("Tech").First(x => x.Attribute("Type").Value == "Work");
                    xmlInfo.SumNum = Convert.ToInt32(work.Element("Sum").Attribute("Num").Value);
                    foreach (var pt in work.Elements("NO."))
                    {
                        var markInfo = MarkInfo.Parse(pt);
                        xmlInfo.ListMark_Work.Add(markInfo);
                    }
                    // PreWork
                    var prework = gun.Elements("Tech").FirstOrDefault(x => x.Attribute("Type").Value == "Pre-Work");
                    if (Param.IsPreWorkModeActive && prework != null)
                    {
                        xmlInfo.Pre_SumNum = Convert.ToInt32(prework.Element("Sum").Attribute("Num").Value);
                        foreach (var pt in prework.Elements("NO."))
                        {
                            var markInfo = MarkInfo.Parse(pt);
                            xmlInfo.ListMark_PreWork.Add(markInfo);
                        }
                    }

                    listTeachInfo.Add(xmlInfo);
                }
            }
            catch (Exception ex)
            {
                LogHelper.ShowRXMsg(ex.ToString(), LogLevel.Error);
            }

            return listTeachInfo;
        }

        public string GetMarkCacheXmlPath()
        {
            return Param.Str_Path + "\\" + "Cache.xml";
        }
        public string GetMarkCacheJPGPath()
        {
            return Param.Str_Path + "\\Model-1.jpg";
        }
        public bool GunIndex_SelectedIndexChangedHandler(int index, string? id)
        {
            if (!String.IsNullOrEmpty(id))
            {
                gunID = Convert.ToInt32(id);
                comboindex = index;
                b_Change = false;
                b_Complete = false;
                OnTeachWorkCallBack?.Invoke("clear", -1, null);
                ListMarkTech.Clear();
                ListTechPoint.Clear();

                if (List_TechInfo.Info_Work != null)
                {
                    List_TechInfo.Info_Work = new List<Tech_Info>();
                    List_TechInfo.ListMark_Work = new List<MarkInfo>();
                    List_TechInfo.Info_PreWork = new List<Tech_Info>();
                    List_TechInfo.ListMark_PreWork = new List<MarkInfo>();
                    List_TechInfo.GunID = -1;
                    List_TechInfo.SumNum = -1;
                    List_TechInfo.Pre_SumNum = -1;
                }
                else
                {
                    List_TechInfo.Info_Work = new List<Tech_Info>();
                    List_TechInfo.ListMark_Work = new List<MarkInfo>();
                    List_TechInfo.ListMark_PreWork = new List<MarkInfo>();
                    List_TechInfo.Info_PreWork = new List<Tech_Info>();
                }

                if (List_TechXMLInfo.Count > 0)
                {
                    bool b_is = false;

                    for (int i = 0; i < List_TechXMLInfo.Count; i++)
                    {
                        if (gunID == List_TechXMLInfo[i].GunID)
                        {
                            List_TechInfo = List_TechXMLInfo[i];
                            b_is = true;
                        }
                    }

                    if (!b_is)
                        b_Create = true;
                    else
                        b_Create = false;
                }
                else
                {
                    //var list = ReadXmlMark();
                    //ListMarkTech.Clear();
                    //for (int i = 0; i < list.Count; i++)
                    //{
                    //    if (gunID == list[i].GunID)
                    //    {
                    //        //List_TechInfo = list[i];
                    //        for (int j = 0; j < list[i].ListMark_Work.Count(); j++)
                    //        {
                    //            MarkInfo newMark = new MarkInfo();
                    //            newMark.X = (int)(list[i].ListMark_Work[j].X);
                    //            newMark.Y = (int)(list[i].ListMark_Work[j].Y);
                    //            newMark.Radius = list[i].ListMark_Work[j].Radius;
                    //            ListMarkTech.Add(newMark);
                    //        }
                    //        List_TechInfo.SumNum = ListMarkTech.Count();
                    //    }
                    //}
                }


                List_TechInfo.GunID = gunID;
                if (b_Create)
                {
                    b_Change = false;
                    if (List_TechInfo.Info_Work.Count > 0)
                    {
                        i_SumNum = List_TechInfo.SumNum;
                    }
                    else
                    {
                        i_SumNum = 1;
                        //i_SumNum = ListMarkTech.Count();
                        LogHelper.Event_LogShow($"注意：新建电枪{gunID}示教信息，请先设置螺丝总数", true, LogLevel.Debug);
                    }
                }
                else
                {
                    if (List_TechInfo.Info_Work.Count > 0)
                    {
                        i_SumNum = List_TechInfo.SumNum;
                    }
                    else
                    {
                        i_SumNum = 1;
                        //i_SumNum = ListMarkTech.Count();
                        LogHelper.Event_LogShow("注意：请设置螺丝总数", true);
                    }

                    if (List_TechInfo.Info_Work.Count == List_TechInfo.SumNum && List_TechInfo.Info_Work.Count > 0)
                    {
                        b_Change = true;
                    }
                    else
                    {
                        b_Change = false;
                    }
                }

                string str1 = GetMarkCacheJPGPath();
                string str2 = GetMarkCacheXmlPath();
                bool normal = true;
                if (File.Exists(str1) && File.Exists(str2) && Param.AutoSaveMark)
                {
                    string str = "//Project//Gun[@ID='" + gunID.ToString() + "']";
                    bool b_temp = XMLProcess.FindXmlNode(str2, str);
                    if (b_temp)
                    {
                        {
                            bool select = TechMarkMessageboxCallBack.Invoke();
                            if (select)
                            {
                                normal = false;
                                LogHelper.Event_LogShow("加载缓存的模板", true);
                                var list = ReadXmlMark();
                                ListMarkTech.Clear();
                                for (int i = 0; i < list.Count; i++)
                                {
                                    if (gunID == list[i].GunID)
                                    {
                                        //List_TechInfo = list[i];
                                        for (int j = 0; j < list[i].ListMark_Work.Count(); j++)
                                        {
                                            MarkInfo newMark = new MarkInfo();
                                            newMark.X = (int)(list[i].ListMark_Work[j].X);
                                            newMark.Y = (int)(list[i].ListMark_Work[j].Y);
                                            newMark.Radius = list[i].ListMark_Work[j].Radius;
                                            ListMarkTech.Add(newMark);
                                        }
                                        List_TechInfo.SumNum = ListMarkTech.Count();
                                    }
                                }
                                ListInfoWorkShow1();//示教页面显示

                                SunText_LeaveHandler(ListMarkTech.Count.ToString());
                                if (File.Exists(str1) && ListMarkTech != null && ListMarkTech.Count > 0)
                                {
                                    LoadTechMarkInfoAction?.Invoke(ListMarkTech, str1);
                                    b_MarkSave = true;
                                    //ImgTemp.Dispose();
                                }
                            }
                            else
                            {
                                normal = true;
                                b_MarkSave = false;
                            }
                        }
                    }

                }
                else
                {
                    normal = true;
                }
                if (List_TechInfo.Info_Work.Count == List_TechInfo.SumNum && List_TechInfo.Info_Work.Count > 0 && normal)
                {

                    string str = Param.Str_Path + "\\Model.jpg";
                    if (File.Exists(str))
                    {
                        //Img_Load = new Image<Bgr, byte>(str);
                    }
                    else
                    {
                        LogHelper.Event_LogShow($"电枪{gunID}的模板图片未找到, 请重新示教", true);
                        return false;
                    }

                    //Image<Bgr, byte> ImgTemp = new Image<Bgr, byte>(str);
                    ListInfoWorkShow();//示教页面显示


                    if (File.Exists(str) && ListMarkTech != null && ListMarkTech.Count > 0)
                    {
                        LoadTechMarkInfoAction?.Invoke(ListMarkTech, str);

                        //ImgTemp.Dispose();
                    }
                    LogHelper.Event_LogShow($"已加载电枪{gunID}的示教信息", true);
                }
                //else if(List_TechInfo.ListMark_Work.Count>0|| ListMarkTech.Count>0)
                //{
                //    string str = Param.Str_Path + "\\Model.jpg";
                //    if (File.Exists(str))
                //    {
                //        //Img_Load = new Image<Bgr, byte>(str);
                //    }
                //    else
                //    {
                //        LogHelper.Event_LogShow("电枪" + gunID.ToString() + "的模板图片未找到, 请重新示教", true);
                //        return false;
                //    }

                //    //Image<Bgr, byte> ImgTemp = new Image<Bgr, byte>(str);
                //    ListInfoWorkShow1();//示教页面显示

                //    SunText_LeaveHandler(ListMarkTech.Count.ToString());
                //    if (File.Exists(str) && ListMarkTech != null && ListMarkTech.Count > 0)
                //    {
                //        LoadTechMarkInfoAction?.Invoke(ListMarkTech, str);

                //        //ImgTemp.Dispose();
                //    }
                //    LogHelper.Event_LogShow("已加载电枪" + gunID.ToString() + "的示教信息", true);
                //}


                b_TechChange = true;
            }
            return true;
        }

        public void WorkComboBox_SelectedIndexChangedHandler(int index)
        {
            if (index >= 0)
            {
                if (index != i_workType)
                {
                    i_workType = index;
                }
            }
        }

        public void ModelComboBox_SelectedIndexChangedHandler(string? model)
        {
            if (!string.IsNullOrEmpty(model) && model.Trim() != str_Model)
            {
                str_Model = model.Trim();
            }
        }

        public void TypeComboBox_SelectedIndexChangedHandler(string? type)
        {
            if (!String.IsNullOrEmpty(type) && type.Trim() != str_Type)
            {
                str_Type = type.Trim();
            }
        }
        public void CalibIDComboBox_SelectedIndexChangedHandler(string? id)
        {
            if (!String.IsNullOrEmpty(id) && id != Calib_ID.ToString())
            {
                var text = "标定板ID";
                bool _btemp = Param.Estimate("int", ref text, id, 0, 8);
                if (_btemp)
                {
                    Calib_ID = Convert.ToInt32(id);
                }
            }
        }

        public void PoseIDComboBox_SelectedIndexChangedHandler(string? id)
        {
            if (!String.IsNullOrEmpty(id) && id != Pose_ID.ToString())
            {
                var text = "标定ID";
                bool _btemp = Param.Estimate("int", ref text, id, 0, 8);
                if (_btemp)
                {
                    Pose_ID = Convert.ToInt32(id);
                }
            }
        }

        public void CamIDComboBox_SelectedIndexChangedHandler(int index)
        {
            if (index >= 0)
            {
                Param.CamID = index;
            }
        }

        //螺丝总数
        public (bool isSuccess, string text) SumText_TextChangedHandler(string? text)
        {
            if (!String.Equals(text, i_Sum.ToString()))
            {
                var t = "螺丝总数";
                bool _btemp = Param.Estimate("int", ref t, text, 1, 200);
                if (_btemp)
                {
                    i_Sum = Convert.ToInt32(text);
                }
                return (_btemp, i_Sum.ToString());
            }
            return (false, i_Sum.ToString());
        }

        public (bool isSuccess, string text) RadiusText_TextChangedHandler(string? text)
        {
            if (!String.Equals(text, i_Radius.ToString()))
            {
                var t = "画圆半径";

                bool _btemp = Param.Estimate("int", ref t, text, 10, 50);
                if (_btemp)
                {
                    i_Radius = Convert.ToInt32(text);
                }

                return (_btemp, i_Radius.ToString());
            }

            return (false, i_Radius.ToString());
        }

        public (bool isSuccess, string text) OffsetText_TextChangedHandler(string? text)
        {
            if (!String.Equals(text, i_OffSet.ToString()))
            {
                var t = "允许偏差";
                bool _btemp = Param.Estimate("int", ref t, text, 0, 1000);
                if (_btemp)
                {
                    i_OffSet = Convert.ToInt32(text);
                }
                return (_btemp, i_OffSet.ToString());

            }
            return (false, i_OffSet.ToString());

        }
        public (bool isSuccess, string text) AngelText_TextChangedHandler(string? text)
        {
            if (!String.IsNullOrEmpty(text) && !String.Equals(text, Angel_OffSet.ToString()))
            {
                var t = "最大扭矩";
                bool _btemp = Param.Estimate("float", ref t, text, 0, 100);
                if (_btemp)
                {
                    Angel_OffSet = Convert.ToSingle(text);
                }
                return (_btemp, Angel_OffSet.ToString());

            }
            return (false, Angel_OffSet.ToString());

        }
        public (bool isSuccess, string text) MinToruqeText_TextChangedHandler(string? text)
        {
            if (!String.IsNullOrEmpty(text) && !String.Equals(text, Min_Torque.ToString()))
            {
                var t = "最小扭矩";
                bool _btemp = Param.Estimate("float", ref t, text, 0, 100);
                if (_btemp)
                {
                    Min_Torque = Convert.ToSingle(text);
                }
                return (_btemp, Min_Torque.ToString());

            }
            return (false, Min_Torque.ToString());

        }
        public (bool isSuccess, string text) MaxToruqeText_TextChangedHandler(string? text)
        {
            if (!String.IsNullOrEmpty(text) && !String.Equals(text, Max_Torque.ToString()))
            {
                var t = "最大扭矩";
                bool _btemp = Param.Estimate("float", ref t, text, 0, 100);
                if (_btemp)
                {
                    Max_Torque = Convert.ToSingle(text);
                }
                return (_btemp, Max_Torque.ToString());

            }
            return (false, Max_Torque.ToString());

        }
        public (bool isSuccess, string text) MinAngleText_TextChangedHandler(string? text)
        {
            if (!String.IsNullOrEmpty(text) && !String.Equals(text, Min_Angle.ToString()))
            {
                var t = "最小角度";
                bool _btemp = Param.Estimate("float", ref t, text, 0, 100);
                if (_btemp)
                {
                    Min_Angle = Convert.ToSingle(text);
                }
                return (_btemp, Min_Angle.ToString());

            }
            return (false, Min_Angle.ToString());

        }
        public (bool isSuccess, string text) MaxAngleText_TextChangedHandler(string? text)
        {
            if (!String.IsNullOrEmpty(text) && !String.Equals(text, Max_Angle.ToString()))
            {
                var t = "最大角度";
                bool _btemp = Param.Estimate("float", ref t, text, 0, 100);
                if (_btemp)
                {
                    Max_Angle = Convert.ToSingle(text);
                }
                return (_btemp, Max_Angle.ToString());

            }
            return (false, Max_Angle.ToString());

        }

        //起始位置
        public (bool isSuccess, string text) IStart_TextChangedHandler(string? text)
        {
            if (!String.Equals(text, i_Start.ToString()))
            {
                var t = "起始位置";
                bool _btemp = Param.EstimateInt(ref t, text);
                if (_btemp)
                {
                    i_Start = Convert.ToInt32(text);
                }
                return (_btemp, i_Start.ToString());

            }
            return (false, i_Start.ToString());

        }

        //终止位置
        public (bool isSuccess, string text) IEnd_TextChangedHandler(string? text)
        {
            if (!String.Equals(text, i_End.ToString()))
            {
                var t = "终止位置";
                bool _btemp = Param.EstimateInt(ref t, text);
                if (_btemp)
                {
                    i_End = Convert.ToInt32(text);
                }
                return (_btemp, i_End.ToString());

            }
            return (false, i_End.ToString());
        }


        public string? ModifyButton_ClickHandler(bool b_start)
        {
            //if(b_start)
            //{
            //    b_Modify = true;
            //    i_Start = Convert.ToInt32(Param.CurrentPost);
            //    i_End = Convert.ToInt32(Param.TechSum);
            //}
            //else
            //{
            //b_Modify = false;

            if (List_TechInfo.Info_Work.Count <= 0)
            {
                LogHelper.Event_LogShow("示教信息未生成前不能修改起始和终止位置", true, LogLevel.Error);
                return null;
            }

            if (i_End <= 0 || i_Start <= 0)
            {

                LogHelper.Event_LogShow("起始和终止位置不能为空或者小于等于0", true, LogLevel.Error);
                return null;
            }


            if (i_Start > i_End)
            {
                LogHelper.Event_LogShow("起始位置不能大于终止位置", true, LogLevel.Error);
                return null;
            }


            if (List_TechInfo.Info_Work.Count < i_End || ListMarkTech.Count < i_End)
            {
                LogHelper.Event_LogShow("示教信息中，终止位置不能大于螺丝点总数", true, LogLevel.Error);
                return null;
            }

            for (int i = i_Start - 1; i <= i_End - 1; i++)
            {
                //Tech_Info tech_Temp = new Tech_Info();
                //tech_Temp.p_set = Convert.ToInt32(str_Model);
                //tech_Temp.screw = (Screw)Enum.Parse(typeof(Screw), str_Type, true);
                //tech_Temp.i_type = i_workType;
                //tech_Temp.Index = i + 1;
                //tech_Temp.MinToruqe = Min_Torque;
                //tech_Temp.MaxToruqe = Max_Torque;
                //tech_Temp.MinAngle = Min_Angle;
                //tech_Temp.MaxAngle = Max_Angle;
                //tech_Temp.Calib_ID = Calib_ID;
                //tech_Temp.poseID = Pose_ID;
                //tech_Temp.X = List_TechInfo.Info_Work[i].X;
                //tech_Temp.Y = List_TechInfo.Info_Work[i].Y;
                //tech_Temp.Z = List_TechInfo.Info_Work[i].Z;
                //tech_Temp.CamX = List_TechInfo.Info_Work[i].CamX;
                //tech_Temp.CamY = List_TechInfo.Info_Work[i].CamY;
                //tech_Temp.CamZ = List_TechInfo.Info_Work[i].CamZ;
                //tech_Temp.OffSet = i_OffSet;
                //tech_Temp.OffsetAngel = Angel_OffSet;

                //List_TechInfo.Info_Work[i] = tech_Temp;
                var list1 = List_TechInfo.Info_Work[i];
                list1.OffSet = i_OffSet;
                List_TechInfo.Info_Work[i] = list1;

                MarkInfo markInfo = List_TechInfo.ListMark_Work[i];
                markInfo.Radius = i_Radius;

                List_TechInfo.ListMark_Work[i] = markInfo;

                //ListMarkTech[i].Radius = i_Radius;

                MarkInfo markInfoTeach = ListMarkTech[i];
                markInfoTeach.Radius = i_Radius;
                ListMarkTech[i] = markInfoTeach;

                //修改反馈信息列表
                TechWorkViewModel tc = new TechWorkViewModel();
                tc.OffSet = i_OffSet.ToString();
                tc.Radius = i_Radius.ToString();
                OnTeachWorkCallBack.Invoke("modify", i, tc);
            }

            WriteXMLInfo();

            LoadTechMarkInfoAction?.Invoke(ListMarkTech, null);
            var curText = List_TechInfo.SumNum.ToString();
            return curText;
            //}
            //return null;
        }

        public bool ModifyTeachWork()
        {
            try
            {
                lisIndex?.Clear();
                for (int k = 0; k < TechWorkCollection?.Count; k++)
                {
                    lisIndex?.Add(TechWorkCollection[k].ID);
                }
                List<string> lisIndex2 = lisIndex.GroupBy(x => x).Where(x => x.Count() > 1).Select(x => x.Key).ToList();

                if (lisIndex2.Count > 0)
                {
                    LogHelper.Event_LogShow("ID重复,请重新更改！", true, LogLevel.Error);
                    return false;
                }

                for (int i = 0; i < TechWorkCollection?.Count; i++)
                {
                    if (!int.TryParse(TechWorkCollection[i].ID, out int i1))
                    {
                        LogHelper.Event_LogShow("ID格式不正确", true, LogLevel.Error);
                        return false;
                    }
                    if (i1 < 1 || i1 > TechWorkCollection?.Count)
                    {
                        LogHelper.Event_LogShow("ID范围不正确", true, LogLevel.Error);
                        return false;
                    }

                    if (!double.TryParse(TechWorkCollection?[i].X, out double d1) || !double.TryParse(TechWorkCollection[i].Y, out double d2) || !double.TryParse(TechWorkCollection[i].Z, out double d3))
                    {
                        LogHelper.Event_LogShow("X，Y,Z 格式不正确", true, LogLevel.Error);
                        return false;
                    }
                    if (!int.TryParse(TechWorkCollection[i].ImgX, out int i11) || !int.TryParse(TechWorkCollection[i].ImgY, out int i12))
                    {
                        LogHelper.Event_LogShow("ImgX,ImgY 格式不正确", true, LogLevel.Error);
                        return false;
                    }
                    if (!int.TryParse(TechWorkCollection[i].OffSet, out int i111) || !int.TryParse(TechWorkCollection[i].Radius, out int i112))
                    {
                        LogHelper.Event_LogShow("OffSet,Radius 格式不正确", true, LogLevel.Error);
                        return false;
                    }
                    if (!int.TryParse(TechWorkCollection[i].CalibID, out int i1111) || !int.TryParse(TechWorkCollection[i].CalibDataID, out int i1112) || i1111 < 0 || i1112 < 0 || i1111 > TechWorkCollection.Count || i1112 > TechWorkCollection.Count)
                    {
                        LogHelper.Event_LogShow("CalibID,CalibDataID 格式不正确", true, LogLevel.Error);
                        return false;
                    }
                    if (!int.TryParse(TechWorkCollection[i].GunNotinMax, out int i111111))
                    {
                        LogHelper.Event_LogShow("GunNotinMax格式不正确", true, LogLevel.Error);
                        return false;
                    }
                    if (i111111 < 0)
                    {
                        LogHelper.Event_LogShow("GunNotinMax范围不正确", true, LogLevel.Error);
                        return false;
                    }

                    Tech_Info tech_Temp = new Tech_Info();
                    tech_Temp.p_set = Convert.ToInt32(str_Model);
                    tech_Temp.screw = (Screw)Enum.Parse(typeof(Screw), str_Type, true);
                    tech_Temp.i_type = i_workType;
                    tech_Temp.MinToruqe = Min_Torque;
                    tech_Temp.MaxToruqe = Max_Torque;
                    tech_Temp.MinAngle = Min_Angle;
                    tech_Temp.MaxAngle = Max_Angle;
                    tech_Temp.CamX = List_TechInfo.Info_Work[i].CamX;
                    tech_Temp.CamY = List_TechInfo.Info_Work[i].CamY;
                    tech_Temp.CamZ = List_TechInfo.Info_Work[i].CamZ;
                    tech_Temp.OffsetAngel = Angel_OffSet;

                    tech_Temp.Index = Convert.ToInt32(TechWorkCollection[i].ID);
                    tech_Temp.X = Convert.ToDouble(TechWorkCollection[i].X);
                    tech_Temp.Y = Convert.ToDouble(TechWorkCollection[i].Y);
                    tech_Temp.Z = Convert.ToDouble(TechWorkCollection[i].Z);
                    tech_Temp.Calib_ID = Convert.ToInt32(TechWorkCollection[i].CalibID);
                    tech_Temp.poseID = Convert.ToInt32(TechWorkCollection[i].CalibDataID);

                    tech_Temp.OffSet = Convert.ToInt32(TechWorkCollection[i].OffSet);
                    tech_Temp.GunNotinMax = Convert.ToInt32(TechWorkCollection[i].GunNotinMax);

                    MarkInfo markInfoTeach = new MarkInfo();
                    markInfoTeach.X = Convert.ToInt32(TechWorkCollection[i].ImgX);
                    markInfoTeach.Y = Convert.ToInt32(TechWorkCollection[i].ImgY);
                    markInfoTeach.Radius = Convert.ToInt32(TechWorkCollection[i].Radius);

                    List_TechInfo.Info_Work[i] = tech_Temp;
                    List_TechInfo.ListMark_Work[i] = markInfoTeach;
                    ListMarkTech[i] = markInfoTeach;
                }

                //List_TechInfo.Info_Work = Tech_list;

                for (int j = 0; j < TechWorkCollection?.Count; j++)
                {
                    TechWorkViewModel tc = new TechWorkViewModel();
                    tc.ID = List_TechInfo.Info_Work[j].Index.ToString();
                    tc.X = List_TechInfo.Info_Work[j].X.ToString();
                    tc.Y = List_TechInfo.Info_Work[j].Y.ToString();
                    tc.Z = List_TechInfo.Info_Work[j].Z.ToString();
                    tc.ImgX = List_TechInfo.ListMark_Work[j].X.ToString();
                    tc.ImgY = List_TechInfo.ListMark_Work[j].Y.ToString();
                    tc.OffSet = List_TechInfo.Info_Work[j].OffSet.ToString();
                    tc.Radius = List_TechInfo.ListMark_Work[j].Radius.ToString();
                    tc.CalibID = List_TechInfo.Info_Work[j].Calib_ID.ToString();
                    tc.CalibDataID = List_TechInfo.Info_Work[j].poseID.ToString();
                    tc.GunNotinMax = List_TechInfo.Info_Work[j].GunNotinMax.ToString();

                    OnTeachWorkCallBack.Invoke("modify", j, tc);
                }

                WriteXMLInfo();
                return true;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), true, LogLevel.Error);
                return false;
            }
        }

        public void ReloadTeachPage()
        {
            try
            {
                OnTeachWorkCallBackNG?.Invoke(null);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), true, LogLevel.Error);
            }
        }

        public void SunText_LeaveHandler(string? text)
        {
            if (!String.IsNullOrEmpty(text))
            {
                if (Convert.ToInt32(text) < i_SumNum)
                {
                    for (int i = Convert.ToInt32(text) + 1; i <= i_SumNum; i++)
                    {
                        for (int n = 0; n < List_TechInfo.Info_Work.Count; n++)
                        {
                            if (i == List_TechInfo.Info_Work[n].Index)
                            {
                                List_TechInfo.ListMark_Work.RemoveAt(n);
                                List_TechInfo.Info_Work.RemoveAt(n);
                            }
                        }
                        //var models = TechWorkCollection?.Where(x => String.Equals(x.ID, i.ToString()));
                        //if (models != null && models.FirstOrDefault() != null)
                        //{
                        //    var model = models.FirstOrDefault();
                        //    if (model != null)
                        //    {
                        //        TechWorkCollection?.Remove(model);

                        //    }
                        //}

                        OnTeachWorkCallBack?.Invoke("remove", i, null);

                    }
                    if (ListMarkTech.Count > Convert.ToInt32(text))
                    {
                        var list = ListMarkTech.GetRange(0, Convert.ToInt32(text));
                        LoadTechMarkInfoAction?.Invoke(list, null);
                    }


                }
                //else if (Convert.ToInt32(text) > i_SumNum)
                //{
                //    LogHelper.Event_LogShow( "请添加标记板点数目到" + text + "个；",true);
                //}
                i_SumNum = Convert.ToInt32(text);
                List_TechInfo.SumNum = i_SumNum;
            }
        }
    }
}
