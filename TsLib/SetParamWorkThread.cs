using Org.BouncyCastle.Utilities;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TsLib.DataTemplates.ViewModels;
using System.IO;
using NPOI.OpenXmlFormats.Spreadsheet;

namespace TsLib
{
    public class SetParamWorkThread
    {
        [DllImport(@"pose_multi.dll", EntryPoint = "objectRegist", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        extern public static bool objectRegist(int[] roi, float[] objRT, double voxel_size, string path, bool flag,
            int remove_num, int first_method, double icp_dist_first, double icp_dist_second, int icp_Estimation_method, double icp_relatie_fitness,
            double icp_relative_rmse, int icp_max_iteration, int icp_num, bool cluster, double epsilon, int minpts, int bLoad, int idx);
        
        [DllImport(@"pose_multi.dll", EntryPoint = "readPoint3d")]
        [return: MarshalAs(UnmanagedType.I1)]
        extern public static bool readPoint3d(char[] path);

        [DllImport(@"pose_multi.dll", EntryPoint = "changeCamera")]
        extern public static int changeCamera(bool open_ir, bool open_depth, int gain, int analog, int exposure, int idx);

        [DllImport(@"pose_multi.dll", EntryPoint = "set_realfix_enum")]
        extern public static int set_realfix_enum(int type);

        [DllImport(@"pose_multi.dll", EntryPoint = "arrayToAngle")]
        extern public static void arrayToAngle(float[] objRT, float[] angle);

        [DllImport(@"pose_multi.dll", EntryPoint = "fetch_data2")]
        extern public static int fetch_data2([MarshalAs(UnmanagedType.I1)] bool replay, byte[] rgb, byte[] leftIR, byte[] rightIR, float[] _mp,
    int[] classes, byte[] threshold_L, byte[] threshold_R, byte[] thresholdLow_L,
    byte[] thresholdLow_R, float[] rejitter, [MarshalAs(UnmanagedType.LPStr)] StringBuilder errorInfo , int cameraindex);

        public SetParamWorkThread() 
        {
            tread_start = true;
            setParamThread = new Thread(Run);
            setParamThread.Start();
        }
        Thread setParamThread;
        public bool tread_start;

        private bool depth_llpc_start;
        private bool locate_start;
        private bool locate_is_online=true;
        private bool locate_depth_image_start;

        //public bool llpc_result;

        //private int llpc_is_online=2;
        public LocateParamData3_4 locateParamData3_4;

        TemplateDeviationViewModel m_templateDeviationViewModel;

        TemplateCalibPramViewModel m_templateCalibPramViewModel;

        MainControl m_mainControl;

        

        private int blood = 2;                      //点云匹配自动模式

        private bool isDepthCamera = false;


        private setParamModel m_model;

        public setParamModel Model
        {
            get { return m_model; }
        }

        public bool inInit;//初始化时不切换相机

        public float[] objRT { get; set; } = new float[32];

        public string offlinePath { get; set; } = "";                //点云离线计算地址
        public  Action finishWork { get; set; } //完成动作回调

        private bool firstStart;
        public Action finishFirst { get; set; } //由于进入页面切换相机改到点击开始以后才切换，需要开始来料偏差以后，回调再去enble停止按钮，避免不执行fiishwork
        public Action finishLocateSingleWork { get; set; }
        public Action<string,string,string,string> finishOnce { get; set; } //每次定位识别动作回调

        public Action<bool,bool> changeInputState { get; set; }

        public bool isDownSampleShow { get; set; }         //是否后处理显示

        //locate
        public ImageLevel imageShowLevel { get; set; }     //src，gray，lowgray
        public int saveImageLevel { get; set; }             //不保存，all，bad，good
        public string locateLoadDerectory { get; set; } = "";   //导入文件夹
        public string locateSavedDerectory { get; set; } = "";  //保存文件夹
        public bool isMutiOfflineCal { get; set; } = true;
        public int locateOfflineSumCount { get; set; } = 0;

        public bool isfinishsinglelocate { get; set; }

        private bool _deviceoffline;

        public bool deviceoffline
        {
            get { 
                if(!_deviceoffline&& m_mainControl!=null)
                {
                    _deviceoffline = m_mainControl.preoffline||m_mainControl.checkFlag;
                }
                return _deviceoffline; }
            set { _deviceoffline = value; }
        }


        public void Unload()
        {
            if (!deviceoffline)
            {
                int err = changeCamera(true, false, Param.CamList[Param.deviation.DeviationCamID].GainValue,
                Param.CamList[Param.deviation.DeviationCamID].AlogGain, Param.CamList[Param.deviation.DeviationCamID].Exposure,
                Param.deviation.DeviationCamID);
                if (err == 0)
                {
                    LogHelper.Event_LogShow("切换到IR相机模式成功", true);
                    isDepthCamera = false;
                }
            }
        }

        public void SetDevationParam(TemplateDeviationViewModel templateDeviationViewModel,MainControl mc)
        {
            m_templateDeviationViewModel=templateDeviationViewModel;

            m_mainControl = mc;
        }

        public void SetLocateParam(TemplateCalibPramViewModel templateCalibPramViewModel, MainControl mc)
        {
            m_templateCalibPramViewModel = templateCalibPramViewModel;

            m_mainControl = mc;
        }

        public enum setParamModel
        { 
           onlinellpc=0,
           offlinellpc=1,
           onlineLocate=2,
           offlineLocateSingle=3,
            onlineDepthImage=4,
            //offlineLocateMulti=4,
            //Locate=5,
        }

        public enum ImageLevel
        {
            src,
            highgray,
            lowgray,
        }

        public void changeStateButton(bool online,bool llpcpage)
        {
            if (llpcpage)
            {
                m_templateDeviationViewModel.IsOnlineEnable = online;
                m_templateDeviationViewModel.IsOfflineEnable = !online;
                m_templateDeviationViewModel.IsNormalEnable = true;
            }
            else
            {
                m_templateCalibPramViewModel.IsOnlineEnable = online;
                m_templateCalibPramViewModel.IsOfflineEnable = !online;
                m_templateCalibPramViewModel.IsNormalEnable = true;
            }
            changeInputState?.Invoke(online,llpcpage);
        }

        public bool swithModel(setParamModel model)
        {
            m_model = model;
            switch (model)
            {
                case setParamModel.onlinellpc:
                    {
                        string patternPath = m_mainControl.GetFilePathByDeviationMode(0);
                        char[] patternPathChar = patternPath.ToCharArray();
                        if (!File.Exists(patternPath))
                        {
                            LogHelper.Event_LogShow("来料偏差原始数据不存在, 请在示教界面生成原始数据后再进行操作",true,LogLevel.Error);
                        }
                        else
                        {
                            bool ret = readPoint3d(patternPathChar);
                        }
                        //llpc_is_online = 2;

                        if (!isDepthCamera)
                        {
                            if(!inInit)
                            {
                                int err = changeCamera(false, true, m_templateDeviationViewModel.Depth_Gain,
                                                            m_templateDeviationViewModel.Depth_AlogGain, m_templateDeviationViewModel.Depth_Exp,
                                                            Param.deviation.DeviationCamID);
                                if (err == 0)
                                {
                                    LogHelper.Event_LogShow("切换到深度相机模式成功", true);
                                    isDepthCamera = true;
                                }
                            }
                            
                        }
                        else
                        {
                            MainControl.setCamCoef(m_templateDeviationViewModel.Depth_Gain, m_templateDeviationViewModel.Depth_AlogGain, m_templateDeviationViewModel.Depth_Exp, Param.deviation.DeviationCamID);
                        }
                        set_realfix_enum(Param.deviation.DeviationMode);
                        blood = 2;
                        break;
                    }
                case setParamModel.offlinellpc:
                    {
                        string patternPath = m_mainControl.GetFilePathByDeviationMode(0);
                        char[] patternPathChar = patternPath.ToCharArray();
                        if (!File.Exists(patternPath))
                        {
                            LogHelper.Event_LogShow("来料偏差原始数据不存在, 请在示教界面生成原始数据后再进行操作",true,LogLevel.Error);
                        }
                        else
                        {
                            bool ret = readPoint3d(patternPathChar);
                        }
                        
                        set_realfix_enum(Param.deviation.DeviationMode);
                        blood = 1;
                        break;
                    }
                case setParamModel.onlineLocate:
                    {
                        if (Param.markBoardType == 1)
                        {
                            //MainControl.setLocationCoef(locateParamData3_4.MarkBoardHeight);
                            //MainControl.setDepthField(locateParamData3_4.MarkBoardDepthField);
                        }
                        else
                        {
                            MainControl.setPosePlaneCoef(m_templateCalibPramViewModel.ThreshValue_H_MIN, m_templateCalibPramViewModel.ThreshValue_H,
                            m_templateCalibPramViewModel.ThreshValue_L, m_templateCalibPramViewModel.Round, m_templateCalibPramViewModel.Area,
                            m_templateCalibPramViewModel.Radius, m_templateCalibPramViewModel.Find, m_templateCalibPramViewModel.Delta,
                            m_templateCalibPramViewModel.Value);
                            MainControl.setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis,
                                Param.calib_Pram.FilterClosest3DPointDis, Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin,
                                Param.calib_Pram.ThetaMax, Param.calib_Pram.Filter3DCulsterDis);
                        }
                        if (isDepthCamera)
                        {
                            if(!inInit)
                            {
                                int err = changeCamera(true, false, m_templateCalibPramViewModel.GainValue,
                            m_templateCalibPramViewModel.AlogGain, m_templateCalibPramViewModel.Exposure,
                            TemplateCalibPramViewModel.selectedCameraID);
                                if (err == 0)
                                {
                                    LogHelper.Event_LogShow("切换到IR相机模式成功", true);
                                    isDepthCamera = false;
                                }
                            }
                            
                        }
                        else
                        {
                            if(Param.markBoardType==1)
                                MainControl.setCamCoef(locateParamData3_4.GainValue,
                            locateParamData3_4.AlogGain, locateParamData3_4.Exposure,
                            locateParamData3_4.SelectedID);
                            else
                            MainControl.setCamCoef(m_templateCalibPramViewModel.GainValue,
                            m_templateCalibPramViewModel.AlogGain, m_templateCalibPramViewModel.Exposure,
                            TemplateCalibPramViewModel.selectedCameraID);
                        }
                        if(rgb==null)
                        {
                            rgb = new byte[1280 * 960 * 3];
                            leftir = new byte[1280 * 960];
                            rightir = new byte[1280 * 960];
                            threshold_L = new byte[1280 * 960];
                            threshold_R = new byte[1280 * 960];
                            thresholdlow_L = new byte[1280 * 960];
                            thresholdlow_R = new byte[1280 * 960];
                        }
                        else
                        {
                            Array.Clear(rgb, 0, rgb.Length);
                            Array.Clear(leftir, 0, leftir.Length);
                            Array.Clear(rightir, 0, rightir.Length);
                            Array.Clear(threshold_L, 0, threshold_L.Length);
                            Array.Clear(threshold_R, 0, threshold_R.Length);
                            Array.Clear(thresholdlow_L, 0, thresholdlow_L.Length);
                            Array.Clear(thresholdlow_R, 0, thresholdlow_R.Length);
                        }
                        break;
                    }
                case setParamModel.offlineLocateSingle:
                    {
                        if (Param.markBoardType == 1)
                        {
                            //MainControl.setLocationCoef(Param.markBoardHeight);
                            //MainControl.setDepthField(Param.markBoardDepthField);
                        }
                        else
                        {
                            MainControl.setPosePlaneCoef(m_templateCalibPramViewModel.ThreshValue_H_MIN, m_templateCalibPramViewModel.ThreshValue_H,
                            m_templateCalibPramViewModel.ThreshValue_L, m_templateCalibPramViewModel.Round, m_templateCalibPramViewModel.Area,
                            m_templateCalibPramViewModel.Radius, m_templateCalibPramViewModel.Find, m_templateCalibPramViewModel.Delta,
                            m_templateCalibPramViewModel.Value);
                            MainControl.setPosePlaneCoefAdvanced(Param.calib_Pram.CornerYDis, Param.calib_Pram.FilterFarthest3DPointDis,
                                Param.calib_Pram.FilterClosest3DPointDis, Param.calib_Pram.Cluster3DPointDis, Param.calib_Pram.ThetaMin,
                                Param.calib_Pram.ThetaMax, Param.calib_Pram.Filter3DCulsterDis);
                        }
                        
                        if (rgb == null)
                        {
                            rgb = new byte[1280 * 960 * 3];
                            leftir = new byte[1280 * 960];
                            rightir = new byte[1280 * 960];
                            threshold_L = new byte[1280 * 960];
                            threshold_R = new byte[1280 * 960];
                            thresholdlow_L = new byte[1280 * 960];
                            thresholdlow_R = new byte[1280 * 960];
                        }
                        else
                        {
                            Array.Clear(rgb, 0, rgb.Length);
                            Array.Clear(leftir, 0, leftir.Length);
                            Array.Clear(rightir, 0, rightir.Length);
                            Array.Clear(threshold_L, 0, threshold_L.Length);
                            Array.Clear(threshold_R, 0, threshold_R.Length);
                            Array.Clear(thresholdlow_L, 0, thresholdlow_L.Length);
                            Array.Clear(thresholdlow_R, 0, thresholdlow_R.Length);
                        }
                        if(deviceoffline == true)
                        {
                            Param.ResetCalib();
                            MainControl.setCalibPoint(0, 0);
                            String directory = "D:\\Log_File\\Debug";
                            if (!Directory.Exists(directory))
                            {
                                Directory.CreateDirectory(directory);
                            }
                            string path = directory + "\\Q.txt";
                            if (!File.Exists(path))
                            {
                                File.Copy(System.Environment.CurrentDirectory + "\\Q.txt", path);
                            }
                        }

                        break;
                    }
                case setParamModel.onlineDepthImage:
                    {
                        

                        if (!isDepthCamera)
                        {
                            //int err = changeCamera(false, true, Param.CamList[Param.deviation.DeviationCamID].Depth_Gain,
                            //    Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain, 
                            //    Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
                            if(!inInit)
                            {
                                int err = changeCamera(false, true, Param.CamList[Param.deviation.DeviationCamID].Depth_Gain, Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain, Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
                                if (err == 0)
                                {
                                    LogHelper.Event_LogShow("切换到深度相机模式成功", true);
                                    isDepthCamera = true;
                                }
                            }
                        }
                        else
                        {
                            MainControl.setCamCoef(Param.CamList[Param.deviation.DeviationCamID].Depth_Gain,
                                Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain,
                                Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
                        }
                        if(data_rgb==null)
                        {
                             data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
                           
                             data_IR_L = new byte[1280 * 960 * Param.CamNum];
                             data_IR_R = new byte[1280 * 960 * Param.CamNum];
                             data_Depth = new byte[1280 * 960 * 3 * Param.CamNum];
                             data_Depth16 = new byte[1280 * 960 * 2 * Param.CamNum];
                        }
                        else
                        {
                            Array.Clear(data_rgb, 0, data_rgb.Length);
                            Array.Clear(data_IR_L, 0, data_IR_L.Length);
                            Array.Clear(data_IR_R, 0, data_IR_R.Length);
                            Array.Clear(data_Depth, 0, data_Depth.Length);
                            Array.Clear(data_Depth16, 0, data_Depth16.Length);
                        }
                        
                        break;
                    }
                default:break;
            }
            return true;
        }

        public void StartOrStop(setParamModel model,bool start)
        {
            switch (model)
            {
                case setParamModel.onlinellpc:
                    {
                        if(start)
                        {
                            firstStart = true;
                            depth_llpc_start = true;
                            m_templateDeviationViewModel.IsNormalEnable = false;
                            //m_templateDeviationViewModel.IsOnlineEnable = false;
                        }
                        else
                        {
                            depth_llpc_start = false;
                            m_templateDeviationViewModel.IsNormalEnable = true;
                            //m_templateDeviationViewModel.IsOnlineEnable = true;
                        }
                        break;
                    }
                case setParamModel.offlinellpc:
                    {
                        if (start)
                        {
                            depth_llpc_start = true;
                            m_templateDeviationViewModel.IsNormalEnable = false;
                            //m_templateDeviationViewModel.IsOfflineEnable = false;
                        }
                        else
                        {
                            depth_llpc_start = false;
                            m_templateDeviationViewModel.IsNormalEnable = true;
                            //m_templateDeviationViewModel.IsOfflineEnable = false;
                        }
                        break;
                    }
                case setParamModel.onlineLocate:
                    {
                        if (start)
                        {
                            if(saveImageLevel>0)
                            {
                                num = 0;
                                num_right = 0;
                                num_wrong = 0;
                            }
                            locate_is_online = true;
                            locate_start = true;
                            m_templateCalibPramViewModel.IsNormalEnable = false;
                            //m_templateCalibPramViewModel.IsOnlineEnable = false;
                        }
                        else 
                        {
                            locate_start = false;
                            m_templateCalibPramViewModel.IsNormalEnable = true;
                            //m_templateCalibPramViewModel.IsOnlineEnable = true;
                        }
                        if(Param.markBoardType==1)
                            locateParamData3_4.IsNormalEnable = !start;
                        break;
                    }
                case setParamModel.offlineLocateSingle:
                    {
                        if (start)
                        {
                            if(isMutiOfflineCal)
                            {
                                num = 0;
                                num_right = 0;
                                num_wrong = 0;
                            }
                            locate_is_online = false;
                            locate_start = true;
                            m_templateCalibPramViewModel.IsNormalEnable = false;
                            //m_templateCalibPramViewModel.IsOfflineEnable = false;

                        }
                        else
                        {
                            locate_start = false;
                            m_templateCalibPramViewModel.IsNormalEnable = true;
                            //m_templateCalibPramViewModel.IsOfflineEnable = true;
                        }
                        //m_templateCalibPramViewModel.IsOnlineEnable = false;
                        break;
                    }
                case setParamModel.onlineDepthImage:
                    {
                        if (start)
                        locate_depth_image_start = true;
                        else
                            locate_depth_image_start = false;
                        break;
                    }
                default: break;
            }

        }

        public int GetCountDirectory()
        {
            try
            {
                string directoryPath = locateLoadDerectory + "\\RGB";
                string searchPattern = "rgb_*.jpg";
                locateOfflineSumCount = Directory.EnumerateFiles(directoryPath, searchPattern, SearchOption.AllDirectories).Count();
                return locateOfflineSumCount;
            }
            catch(Exception ex)
            {
                return 0;
            }
        }

        byte[] rgb ;
        byte[] leftir ;
        byte[] rightir ;
        byte[] threshold_L ;
        byte[] threshold_R ;
        byte[] thresholdlow_L ;
        byte[] thresholdlow_R ;
        byte[] data_rgb;
        //ushort[] data_
        byte[] data_IR_L;
        byte[] data_IR_R;
        byte[] data_Depth;
        public byte[] data_Depth16;
        public int num = 0, num_right = 0, num_wrong = 0;
        void Run()
        {
            bool finshstart = false;
            while (tread_start)
            {
                if (depth_llpc_start)
                {

                    Stopwatch sw = new Stopwatch();
                    sw.Start();
                    bool llpc_result = objectRegist(m_mainControl.roi, objRT, m_templateDeviationViewModel.DeviationSet, offlinePath, false, m_templateDeviationViewModel.RemoveNum,
                        m_templateDeviationViewModel.FirstMethod, m_templateDeviationViewModel.ICPDistFirst, m_templateDeviationViewModel.ICPDistSecond,
                        m_templateDeviationViewModel.ICPEstimation, m_templateDeviationViewModel.ICPFitness, m_templateDeviationViewModel.ICPRmse,
                        m_templateDeviationViewModel.ICPMaxIter, m_templateDeviationViewModel.ICPNumber, m_templateDeviationViewModel.IsCluster,
                        m_templateDeviationViewModel.Epsilon, m_templateDeviationViewModel.Minpts, blood, Param.deviation.DeviationCamID); //blood 1是本地，2是在线
                    sw.Stop();
                    double time = sw.Elapsed.TotalSeconds;
                    float[] firstmatrix = new float[16] {
                     objRT[0 + 16], objRT[1 + 16], objRT[2 + 16], objRT[3 + 16] ,
                     objRT[4 + 16], objRT[5 + 16], objRT[6 + 16], objRT[7 + 16] ,
                     objRT[8 + 16], objRT[9 + 16], objRT[10 + 16], objRT[11 + 16] ,
                     objRT[12 + 16], objRT[13 + 16], objRT[14 + 16], objRT[15 + 16]
                    };
                    string strOut1 = "";
                    strOut1 += $"{objRT[3 + 16].ToString("F3")} "; 
                    strOut1 += $"{objRT[7 + 16].ToString("F3").PadLeft(15)} "; 
                    strOut1 += $"{objRT[11 + 16].ToString("F3").PadLeft(15)} ";
                    float[] firstangle = new float[3];
                    arrayToAngle(firstmatrix, firstangle);
                    for (int ii = 0; ii < 3; ii++)
                    {
                        strOut1 += $"{firstangle[ii].ToString("F3").PadLeft(15)} "; 
                    }
                    

                    if (llpc_result)
                    {
                        float[] secondmatrix = new float[16] {
                    objRT[0], objRT[1], objRT[2], objRT[3],
                    objRT[4], objRT[5], objRT[6], objRT[7],
                    objRT[8], objRT[9], objRT[10], objRT[11],
                    objRT[12], objRT[13], objRT[14], objRT[15]
                };
                        string strOut = "";
                        strOut += $"{objRT[3].ToString("F3")} ";
                        strOut += $"{objRT[7].ToString("F3").PadLeft(15)} ";
                        strOut += $"{objRT[11].ToString("F3").PadLeft(15)} ";
                        float[] secondangle = new float[3];
                        arrayToAngle(secondmatrix, secondangle);
                        for (int ii = 0; ii < 3; ii++)
                        {
                            strOut += $"{secondangle[ii].ToString("F3").PadLeft(15)} ";
                        }
                        strOut += time.ToString("F3").PadLeft(14) + 's';
                        LogHelper.Event_LogShow("匹配成功！ [粗配准结果：" + strOut1 + "]  [ICP配准结果：" + strOut + "]", true);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("匹配失败！ [粗配准结果：" + strOut1 + "]", true);
                    }
                    
                     m_mainControl.LookllpcResult(m_templateDeviationViewModel.DeviationSet, m_templateDeviationViewModel.RemoveNum, isDownSampleShow);
                  
                    
                    if(blood == 1)
                    {
                        depth_llpc_start = false;
                        m_templateDeviationViewModel.IsNormalEnable = true;
                        finshstart = false;
                    }
                   
                    finshstart = true;
                    if(firstStart)
                    {
                        firstStart = false;
                        finishFirst?.Invoke();
                    }
                }
                else if(locate_start)
                {
                    Stopwatch sw = new Stopwatch();
                    sw.Start();
                    float[] _mp;
                    int[] classes;
                    if(Param.markBoardType==1)
                    {
                         _mp = new float[72];
                        classes = new int[24];
                    }
                    else
                    {
                         _mp = new float[24];
                         classes = new int[8];
                    }
                    Array.Fill(classes, -1);
                    float[] rejitter = new float[8];  //方差
                    StringBuilder errorInfo = new StringBuilder(150);
                    int ret;
                    if (locate_is_online)
                    {
                        ret = fetch_data2(false, rgb, leftir, rightir, _mp, classes, threshold_L, threshold_R, thresholdlow_L, thresholdlow_R, rejitter, errorInfo, TemplateCalibPramViewModel.selectedCameraID);
                    }
                    else
                    {
                        LoadImg();
                        ret = fetch_data2(true, rgb, leftir, rightir, _mp, classes, threshold_L, threshold_R, thresholdlow_L, thresholdlow_R, rejitter, errorInfo, TemplateCalibPramViewModel.selectedCameraID);
                    }
                    
                    sw.Stop();
                    double time = sw.Elapsed.TotalSeconds;


#region 显示
                    if (imageShowLevel==ImageLevel.src)
                        m_mainControl.OnSetParamLocateImagesCallback?.Invoke(rgb, leftir, rightir);
                    else if (imageShowLevel == ImageLevel.highgray)
                        m_mainControl.OnSetParamLocateImagesCallback?.Invoke(rgb, threshold_L, threshold_R);
                    else if (imageShowLevel == ImageLevel.lowgray)
                        m_mainControl.OnSetParamLocateImagesCallback?.Invoke(rgb, thresholdlow_L, thresholdlow_R);

                    string strType="", strPrecision="", label_CamParasState = "";
                    List<int> classesList= classes.Where(x => x != -1).ToList();
                    for (int i = 0; i < classesList.Count; i++)
                    {
                        if(Param.markBoardType==1)
                        {
                            strType += ((CalibBoardType_3_4)classesList[i] + "    ");
                        }
                        else
                        {
                            strType += (classesList[i] + "    ");
                            if (i < rejitter.Length)
                                strPrecision += (rejitter[i] + "    ");
                        }
                    }
                    
                    if (Param.markBoardType==1)
                    {
                        label_CamParasState = "标记板类型：" + strType;
                    }
                    else
                    {
                        label_CamParasState = "识别结果RMS：" + strPrecision + "      标记板类型：" + strType;
                    }
                    

                    string text = "";
                    for (int i = 0; i < _mp.Length / 3; i++)
                    {
                        if (_mp[i * 3] == 0 && _mp[i * 3 + 1] == 0 && _mp[i * 3 + 2] == 0)
                            break;
                        text += $"板{i + 1}识别结果:{_mp[i*3].ToString("f2")},{_mp[i*3+1].ToString("f2")},{_mp[i*3+2].ToString("f2")}   ";
                    }
                    num++;
                    bool res;
                    if (ret >= 0)
                    {
                        res = true;
                        num_right++;
                        LogHelper.Event_LogShow($"第{num}次识别，耗时{time}秒，{text}",true);
                    }
                    else
                    {
                        res = false;
                        num_wrong++;
                        string errlog = errorInfo.ToString();
                        if (Param.markBoardType==1)
                        {
                            LogHelper.Event_LogShow($"第{num}次识别，耗时{time}秒，{errlog}", LogLevel.Debug);
                            if (errlog.Contains("拍照失败"))
                            {
                            }
                            else if (errlog.Contains("non-existent Marker"))
                            {
                                errlog="未识别到标记板";
                            }
                            else if (errlog.Contains("same ID"))
                            {
                                errlog="有相同类型标记版在视野中";
                            }
                            else
                            {
                                errlog = "标记版识别出错，请先修改识别参数";
                            }
                        }
                        LogHelper.Event_LogShow($"第{num}次识别，耗时{time}秒，{errlog}",true);
                    }
                    #endregion

                    if (locate_is_online)
                    {
                        SaveImg(res);
                    }
                    
                    finishOnce?.Invoke(label_CamParasState, num_right.ToString(),num_wrong.ToString(), num.ToString());

                    if (locate_is_online == false&& !isMutiOfflineCal) //单词运行
                    {
                        locate_start = false;
                        //m_templateDeviationViewModel.IsNormalEnable = true;
                        if (num == locateOfflineSumCount)
                        {
                            finishLocateSingleWork?.Invoke();
                            num = 0;
                            num_right = 0;
                            num_wrong = 0;
                        }
                    }
                    else if (!locate_is_online)
                    {
                        if (num==locateOfflineSumCount)
                        {
                            locate_start = false;
                            //m_templateDeviationViewModel.IsNormalEnable = true;
                            LogHelper.Event_LogShow("导入全部遍历完成", true);
                        }
                    }
                    finshstart = true;
                }
                else if(locate_depth_image_start)
                {
                   
                    float[] pointJXB = new float[7];
                    int[] out_i = new int[Param.CamNum];
                    int i = MainControl.fetch_all(data_IR_L, data_IR_R, data_rgb, data_Depth, pointJXB, out_i, data_Depth16);
                    List<byte[]> List_byte =MainControl.SplitList(data_Depth, 1280 * 960 * 3);
                    m_mainControl.OnSetParamLocateImagesCallback?.Invoke(List_byte[Param.deviation.DeviationCamID],null,null);
                    finshstart = true;
                }
                else if(finshstart)
                {
                    finishWork();
                    finshstart = false;
                }
                else
                {
                    Thread.Sleep(100);
                }
                
            }
            tread_start = false;
        }

        void SaveImg(bool ret)
        {
            string filePath_color = "", filePath_left = "", filePath_right="";
            if (saveImageLevel == 0|| string.IsNullOrEmpty(locateSavedDerectory))
            {
                return;
            }
            //else if (saveImageLevel == 1)
            {
                filePath_color = locateSavedDerectory+"\\RGB\\rgb_" + num + ".jpg";
                filePath_left = locateSavedDerectory + "\\Right\\right_ir_" + num + ".jpg";
                filePath_right = locateSavedDerectory + "\\Left\\left_ir_" + num + ".jpg";
            }
            if (saveImageLevel == 2)
            {
                if(ret) { return; }
            }
            if (saveImageLevel == 3)
            {
                if (!ret) { return; }
            }
            string directory = Path.GetDirectoryName(filePath_color);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
             directory = Path.GetDirectoryName(filePath_left);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
             directory = Path.GetDirectoryName(filePath_right);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            SaveRawImageData(rgb, 1280, 960, PixelFormat.Format24bppRgb, filePath_color);
            SaveRawImageData(leftir, 1280, 960, PixelFormat.Format8bppIndexed, filePath_left);
            SaveRawImageData(rightir, 1280, 960, PixelFormat.Format8bppIndexed, filePath_right);
        }

        void LoadImg()
        {
            string filePath_color = "", filePath_left = "", filePath_right = "";
            if (!string.IsNullOrEmpty(locateLoadDerectory))
            {
                filePath_color = locateLoadDerectory + "\\RGB\\rgb_" + (num+1)+ ".jpg";
                filePath_left = locateLoadDerectory + "\\Right\\right_ir_" + (num + 1) + ".jpg";
                filePath_right = locateLoadDerectory + "\\Left\\left_ir_" + (num + 1) + ".jpg";
                rgb= LoadImageToByteArray(filePath_color, PixelFormat.Format24bppRgb);
                leftir=LoadImageToByteArray(filePath_left, PixelFormat.Format8bppIndexed);
                rightir=LoadImageToByteArray(filePath_right, PixelFormat.Format8bppIndexed);
            }
        }
        public static void SaveRawImageData(byte[] imageData, int width, int height,PixelFormat pixelFormat, string filePath)
        {
            // 创建一个Bitmap对象，其大小与原始图像数据匹配  
            using (Bitmap bitmap = new Bitmap(width, height, pixelFormat)) 
            {
                BitmapData bitmapData = null;
               if (pixelFormat== PixelFormat.Format8bppIndexed)
                {
                    ColorPalette palette = bitmap.Palette;
                    for (int i = 0; i < 256; i++)
                    {
                        palette.Entries[i] = Color.FromArgb(i, i, i); // 灰度值映射到RGB  
                    }
                    bitmap.Palette = palette;
                     bitmapData = bitmap.LockBits(
            new Rectangle(0, 0, width, height),
            ImageLockMode.WriteOnly,
            bitmap.PixelFormat);
                }
                else
                {

                     bitmapData = bitmap.LockBits(
                        new Rectangle(0, 0, width, height),
                        ImageLockMode.WriteOnly,
                        pixelFormat);
                }

                Marshal.Copy(imageData, 0, bitmapData.Scan0, imageData.Length);

                
                bitmap.UnlockBits(bitmapData);

                
                bitmap.Save(filePath, ImageFormat.Png);
            }
        }

        public static byte[] LoadImageToByteArray(string filePath,PixelFormat pixelFormat)
        {
            using (Bitmap bitmap = new Bitmap(filePath))
            {
                BitmapData bitmapData = bitmap.LockBits(
                    new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                    ImageLockMode.ReadOnly, pixelFormat);

                // 获取图片数据的指针和步长  
                IntPtr ptr = bitmapData.Scan0;
                int bytes = bitmapData.Stride * bitmap.Height;
                byte[] rgbValues = new byte[bytes];
                System.Runtime.InteropServices.Marshal.Copy(ptr, rgbValues, 0, bytes);

                bitmap.UnlockBits(bitmapData);
                return rgbValues;
            }

        }
    }
}
