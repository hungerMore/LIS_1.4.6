using System.Runtime.InteropServices;

namespace ParamLib;

static partial class Param
{
    [DllImport(@"pose_multi.dll", EntryPoint = "initCam")]
    public static extern unsafe int initCam();

    [DllImport(@"pose_multi.dll", EntryPoint = "searchDeviceList")]
    public static extern unsafe int searchDeviceList(byte[] SNs, int[] count, bool checkStatus, int[] camStatus);

    [DllImport(@"pose_multi.dll", EntryPoint = "setLoglevel")]
    public static extern unsafe int setLoglevel(int level);

    [DllImport(@"pose_multi.dll", EntryPoint = "initCalibInfo")]
    public static extern int initCalibInfo(double[] calibinfo, int length);

    [DllImport(@"pose_multi.dll", EntryPoint = "clearCalibInfo")]
    public static extern int clearCalibInfo();

    [DllImport(@"pose_multi.dll", EntryPoint = "set_realfix_enum")]
    public static extern int set_realfix_enum(int type);

    [DllImport(@"pose_multi.dll", EntryPoint = "setFloodlightFlag")]
    public static extern void setFloodlightFlag(bool openFloodlight);

    [DllImport(@"pose_multi.dll", EntryPoint = "setFloodlightCoef")]
    public static extern void setFloodlightCoef(int fps, int durationtime);

    [DllImport(@"pose_multi.dll", EntryPoint = "setPosePlaneCoef")]
    public static extern void setPosePlaneCoef(
        int contourThresholdMin,
        float high,
        int low,
        float round,
        int countSize,
        float radius,
        int err_range,
        int delta,
        int color_r
    );

    [DllImport(@"pose_multi.dll", EntryPoint = "setPosePlaneCoefAdvanced")]
    public static extern void setPosePlaneCoefAdvanced(
        float cornerYDis,
        int filterFarthest3DPointDis,
        int filterClosest3DPointDis,
        int cluster3DPointDis,
        int thetaMin,
        int thetaMax,
        float filter3DCulsterDis
    );

    [DllImport(@"pose_multi.dll", EntryPoint = "setDepthField")]
    public static extern void setDepthField(int value);

    [DllImport(@"pose_multi.dll", EntryPoint = "setLocationCoef")]
    public static extern void setLocationCoef(int height);

    [DllImport(@"pose_multi.dll", EntryPoint = "setMarkBoardType")]
    public static extern void setMarkBoardType(int val);

    [DllImport(@"pose_multi.dll", EntryPoint = "setLocationMedianFilter")]
    public static extern void setLocationMedianFilter(bool val);
}
