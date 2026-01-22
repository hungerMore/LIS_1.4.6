using System.Runtime.InteropServices;
using System.Text;

namespace TsLib;

public partial class MainControl
{
    #region load algorithm dll-New

    [DllImport(@"pose_multi.dll", EntryPoint = "GetGitCommit", CallingConvention = CallingConvention.Cdecl)]
    extern public static IntPtr GetGitCommit();

    [DllImport(@"pose_multi.dll", EntryPoint = "initCam")]
    extern public static int initCam();

    [DllImport(@"pose_multi.dll", EntryPoint = "deinitCam")]
    extern public static int deinitCam();

    [DllImport(@"pose_multi.dll", EntryPoint = "openCam")]
    extern public static int openCam(char[] sn1, int size);

    [DllImport(@"pose_multi.dll", EntryPoint = "closeCam")]
    extern public static int closeCam();

    [DllImport(@"pose_multi.dll", EntryPoint = "setCamCallBack")]
    extern public static int setCamCallBack(char[] sn, CallbackDelegate callback, IntPtr userdata);

    [DllImport(@"pose_multi.dll", EntryPoint = "setPosePlaneCoef")]
    extern public static void setPosePlaneCoef(int contourThresholdMin, float high, int low, float round, int countSize, float radius, int err_range, int delta, int color_r);

    [DllImport(@"pose_multi.dll", EntryPoint = "setPosePlaneCoefAdvanced")]
    extern public static void setPosePlaneCoefAdvanced(float cornerYDis, int filterFarthest3DPointDis,
    int filterClosest3DPointDis, int cluster3DPointDis,
    int thetaMin, int thetaMax,
    float filter3DCulsterDis);

    [DllImport(@"pose_multi.dll", EntryPoint = "setLocationCoef")]
    extern public static void setLocationCoef(int height);

    [DllImport(@"pose_multi.dll", EntryPoint = "setDepthField")]
    extern public static void setDepthField(int value);

    [DllImport(@"pose_multi.dll", EntryPoint = "setCamCoef")]
    extern public static void setCamCoef(int gain, int analog, int exposure, int idx);

    [DllImport(@"pose_multi.dll", EntryPoint = "setColorCamCoef")]
    extern public static int setColorCamCoef(int autoex, int analog, int R, int G, int B, int exposure, int idx);

    [DllImport(@"pose_multi.dll", EntryPoint = "setCalibPoint")]
    extern public static void setCalibPoint(int calibIdx, int poseID);

    [DllImport(@"pose_multi.dll", EntryPoint = "setCalibCamID")]
    extern public static void setCalibCamID(int id);

    [DllImport(@"pose_multi.dll", EntryPoint = "setCalibFlag")]
    extern public static void setCalibFlag(bool calib, int imageSize);

    [DllImport(@"pose_multi.dll", EntryPoint = "getCalibFlag")]
    extern public static bool getCalibFlag();

    [DllImport(@"pose_multi.dll", EntryPoint = "getBoardHeight")]
    extern public static int getBoardHeight();

    [DllImport(@"pose_multi.dll", EntryPoint = "fetch_all")]
    extern public static int fetch_all(byte[] leftIR, byte[] rightIR, byte[] color, byte[] depth, float[] pointJXB, int[] i_out, byte[] depth16);

    [DllImport(@"pose_multi.dll", EntryPoint = "fetch_comp_3_4")]
    extern public static int fetch_comp_3_4(int[] classes, [MarshalAs(UnmanagedType.LPStr)] StringBuilder errorInfo);

    [DllImport(@"pose_multi.dll", EntryPoint = "fetch_comp")]
    extern public static int fetch_comp(byte[] leftIR, byte[] rightIR, byte[] color, float[] pointJXB, int[] classes, [MarshalAs(UnmanagedType.LPStr)] StringBuilder errorInfo);

    [DllImport(@"pose_multi.dll", EntryPoint = "setTechSampleFlag")]
    extern public static void setTechSampleFlag(bool techSample);

    [DllImport(@"pose_multi.dll", EntryPoint = "setRoiFlag")]
    extern public static void setRoiFlag(bool roi);

    [DllImport(@"pose_multi.dll", EntryPoint = "getRoiFlag")]
    [return: MarshalAs(UnmanagedType.I1)]
    extern public static bool getRoiFlag();

    [DllImport(@"pose_multi.dll", EntryPoint = "calibByCenter")]
    extern public static bool calibByCenter(float[] point);

    [DllImport(@"pose_multi.dll", EntryPoint = "readRT")]
    extern public static bool readRT(char[] pathname, int idx);

    [DllImport(@"pose_multi.dll", EntryPoint = "readPoint3d")]
    extern public static bool readPoint3d(char[] path);

    [DllImport(@"pose_multi.dll", EntryPoint = "fetchFilterP3d")]
    extern public static int fetchFilterP3d(int[] roi, char[] path, int flag, int idx);

    [DllImport(@"pose_multi.dll", EntryPoint = "changeCamera")]
    extern public static int changeCamera(bool open_ir, bool open_depth, int gain, int analog, int exposure, int idx);

    [DllImport(@"pose_multi.dll", EntryPoint = "objectRegist")]
    [return: MarshalAs(UnmanagedType.I1)]
    extern public static bool objectRegist(int[] roi, float[] objRT, double voxel_size, char[] path, bool flag,
        int remove_num, int first_method, double icp_dist_first, double icp_dist_second, int icp_Estimation_method, double icp_relatie_fitness,
        double icp_relative_rmse, int icp_max_iteration, int icp_num, bool cluster, double epsilon, int minpts, int bLoad, int idx);

    [DllImport(@"pose_multi.dll", EntryPoint = "getPointCloud")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool getPointCloud(out IntPtr srcData, out int srcSize, out IntPtr p3DData, out int p3DSize, double Voxelsize, int Removenum, bool isDownSample);

    [DllImport(@"pose_multi.dll", EntryPoint = "fetch_color")]
    extern public static int fetch_color(byte[] color, int idx = 0);

    [DllImport(@"pose_multi.dll", EntryPoint = "Daowei")]
    extern public static int Daowei(int[] xiabiao, int length, byte[] RGBdata, byte[] L_IRdata, byte[] R_IRdata, bool deviationFlag, bool disorderFlag, double[] result, int[] outErr);

    [DllImport(@"pose_multi.dll", EntryPoint = "initCalibInfo")]
    extern public static int initCalibInfo(double[] calibinfo, int length);

    [DllImport(@"pose_multi.dll", EntryPoint = "initTechInfo")]
    extern public static int initTechInfo(double[] TechInfo, int length, int Gun_ID);

    [DllImport(@"pose_multi.dll", EntryPoint = "clearCalibInfo")]
    extern public static int clearCalibInfo();

    [DllImport(@"pose_multi.dll", EntryPoint = "clearTechInfo")]
    extern public static int clearTechInfo();

    [DllImport(@"pose_multi.dll", EntryPoint = "setLoglevel")]
    extern public static int setLoglevel(int level);

    [DllImport(@"pose_multi.dll", EntryPoint = "searchDeviceList")]
    extern public static int searchDeviceList(byte[] SNs, int[] count, bool checkStatus, int[] camStatus);

    [DllImport(@"pose_multi.dll", EntryPoint = "set_realfix_enum")]
    extern public static int set_realfix_enum(int type);

    [DllImport(@"pose_multi.dll", EntryPoint = "start_realfix")]
    extern public static bool start_realfix(int[] roi);

    [DllImport(@"pose_multi.dll", EntryPoint = "read_realfix")]
    extern public static bool read_realfix(char[] path);

    [DllImport(@"pose_multi.dll", EntryPoint = "save_realfix")]
    extern public static bool save_realfix(char[] path, int[] roi);

    [DllImport(@"pose_multi.dll", EntryPoint = "getCompileTime")]
    extern public static IntPtr getCompileTime();

    [DllImport(@"pose_multi.dll", EntryPoint = "setFloodlightFlag")]
    extern public static void setFloodlightFlag(bool openFloodlight);

    [DllImport(@"pose_multi.dll", EntryPoint = "setFloodlightCoef")]
    extern public static void setFloodlightCoef(int fps, int durationtime);

    [DllImport(@"pose_multi.dll", EntryPoint = "calibByBoard")]
    extern public static int calibByBoard(float[] pointIn, float[] pointOut, int boardType, int idx, [MarshalAs(UnmanagedType.LPStr)] StringBuilder errorInfo);

    [DllImport(@"pose_multi.dll", EntryPoint = "joinImages")]
    extern public static int joinImages(char[] leftImgPath, char[] rightImgPath, char[] newImgPath);

    [DllImport(@"pose_multi.dll", EntryPoint = "set_objRT")]
    extern public static void set_objRT(float[] objRT);

    [DllImport(@"pose_multi.dll", EntryPoint = "setRectifyCoef")]
    extern public static void setRectifyCoef(float val);

    [DllImport(@"pose_multi.dll", EntryPoint = "setMarkBoardType")]
    extern public static void setMarkBoardType(int val);

    [DllImport(@"pose_multi.dll", EntryPoint = "setLocationMedianFilter")]
    extern public static void setLocationMedianFilter(bool val);

    [DllImport(@"pose_multi.dll", EntryPoint = "setFinishIdList")]
    extern public static void setFinishIdList(int[] idList, int length, int gunId);

    [DllImport(@"pose_multi.dll", EntryPoint = "clearFinishIdList")]
    extern public static void clearFinishIdList();

    [DllImport(@"pose_multi.dll", EntryPoint = "multiCamCalib")]
    extern public static int multiCamCalib(string imgPath, int calibType, double[] resultRT, double[] errorCeof);

    #endregion load algorithm dll-New
}
