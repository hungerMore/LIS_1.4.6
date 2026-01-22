using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace ParamLib;

//配置文件修改信息
public struct ModifyInfo
{
    public string Section { get; set; }

    public string Key { get; set; }

    public string Value { get; set; }
}

public struct MenuInfo
{
    public string Key { get; set; }

    public bool isChecked { get; set; }
}

public struct GunStateShow
{
    public string Key { get; set; }

    public bool isChecked { get; set; }
}

public enum CalibType
{
    有标定板,
    无标定板
}

public enum CalibBoardType
{
    b_b_b,
    b_b_w,
    b_w_b,
    b_w_w,
    w_b_b,
    w_b_w,
    w_w_b,
    w_w_w
}

public enum CalibBoardType_3_4
{
    AX5001_1111_1111_1110 = 4094,
    AX5002_1111_1111_1101 = 4093,
    AX5003_1111_1111_1100 = 4092,
    AX5004_1111_1111_1011 = 4091,
    AX5005_1111_1111_1010 = 4090,
    AX5006_1111_1111_1001 = 4089,
    AX5007_1111_1111_0111 = 4087,
    AX5008_1111_1111_0101 = 4085,
    AX5009_1111_1111_0011 = 4083,
    AX5010_1111_1110_1101 = 4077,
    AX5011_1111_1110_1011 = 4075,
    AX5012_1111_1110_0111 = 4071,
    AX5013_1111_1101_1110 = 4062,
    AX5014_1111_1101_1101 = 4061,
    AX5015_1111_1101_1011 = 4059,
    AX5016_1111_1101_0111 = 4055,
    AX5017_1111_1011_1110 = 4030,
    AX5018_1111_1011_1101 = 4029,
    AX5019_1111_1011_1011 = 4027,
    AX5020_1111_1011_0111 = 4023,
    AX5021_1111_0111_1110 = 3966,
    AX5022_1111_0111_1101 = 3965,
    AX5023_1111_0111_1011 = 3963,
}

public enum HeadType
{
    卧式,
    立式,
    顶针,
    加长立式
}

//来料偏差模式
public enum DeviationMode
{
    静态_点云,
    动态_点云_彩色图,
    动态_点云_标记板,
    静态_彩色图,
    动态_彩色图,
    动态_标记板
}

//点云第一次匹配方式
public enum FirstMethod
{
    基于特征,
    基于主轴,
    基于包围盒2,
    不做粗匹配
}

//点云匹配评估方式
public enum EstimationMethod
{
    点对点,
    点对面
}

//触发模式
public enum TriggerMode
{
    手动方式,
    扫码枪方式,
    通讯控枪跳点,
    通讯不控枪跳点,
    通讯控枪不跳点,
    通讯不控枪不跳点,
    //芜湖3D,
    武汉铁滕AB,
    //扫码枪脚本方式,
}

//触发模式
public enum BoardType
{
    主动,
    被动
}

//串口号
public enum SerialPort
{
    COM1,
    COM2,
    COM3,
    COM4,
    COM5,
    COM6,
    COM7,
    COM8
}

//通讯方式
public enum CommuMethod
{
    [Display(Name = "Net-LAN")]
    Net_LAN,

    Com_IO
}

//结果信息结构体
public struct ResultInfo
{
    public int Gun_ID;
    public int result;
    public double X;
    public double Y;
    public double Z;
    public double Angel;
    public double offset;
    public Xiabiao xiab;

    /// <summary>
    /// 将 Daowei 方法返回的 f_result[] 解析成 ResultInfo 结构体
    /// </summary>
    /// <param name="f_result"></param>
    /// <returns></returns>
    public static ResultInfo Parse(double[] f_result, int i, Xiabiao? xia = null)
    {
        ResultInfo resultinfo = new ResultInfo
        {
            Gun_ID = (int)f_result[i * 8],
            result = (int)f_result[i * 8 + 1],
            X = f_result[i * 8 + 2],
            Y = f_result[i * 8 + 3],
            Z = f_result[i * 8 + 4],
            Angel = f_result[i * 8 + 5],
            offset = f_result[i * 8 + 6], //修复了一个bug，在双枪或多枪会显现，6改成7
            xiab = xia ?? new()
        };
        return resultinfo;
    }
}

public struct Xiabiao
{
    public int Gun_ID;
    public int index;
    public bool b_Type;
    public bool b_Change;
}

public struct UpdateInfo
{
    public int gunID;
    public int currentPos;
    public string tightenResult;
    public double resultTorque;
    public double resultAngle;
    public double resultX;
    public double resultY;
    public double resultZ;
    public double resultA;
    public DateTime time;
}

//
public enum Screw
{
    M3,
    M4,
    M5,
    M6,
    M7,
    M8,
    M9,
    M10,
    M11,
    M12,
    M13,
    M14
}

//标记板灯珠信息
public struct Led_Info
{
    public int LedNum; //数量
    public List<int> List_Space; //间距
}

public struct PoseData
{
    public double x;
    public double y;
    public double z;
}

public struct PoseInfo
{
    public int poseNum;
    public List<PoseData> poseDatas;
}

//到位状态信息
public enum StateResult
{
    OK,
    NG,
    Wait
}

//判定标准--标记版
public enum Limit
{
    b_XY,
    b_XYZ
    //b_YZ,
    //b_XZ,
    //b_XYZ,
    //b_XYA,
    //b_YZA,
    //b_XZA,
    //b_XYZA
}

//标记版颜色
public enum CalibColor
{
    b_b_b,
    b_b_w,
    b_w_b,
    b_w_w,
    w_b_b,
    w_b_w,
    w_w_b,
    w_w_w
}

//标记板参数
public struct Calib_Info
{
    public int Calib_ID; //标定板的编号，支持一个枪带两个标定板
    public int GunID;
    public int color;
    public Limit limit;
    public PoseInfo poseInfo;

    //public double PoseX;
    //public double PoseY;
    //public double PoseZ;
    public Led_Info led;
}

//相机参数
public struct CamInfo
{
    public string CamSn; //SN

    //定位识别模式
    public int Exposure; //曝光时间

    public int GainValue; //增益
    public int AlogGain; //模拟增益

    //来料偏差模式
    public int Depth_Exp; //曝光时间

    public int Depth_Gain; //增益
    public int Depth_AlogGain; //模拟增益

    //Color图像
    public bool Color_Auto_Exp; //曝光时间

    public int Color_Exp; //曝光时间
    public int Color_R_Gain; //R增益
    public int Color_G_Gain; //G增益
    public int Color_B_Gain; //B增益
    public int Color_AlogGain; //模拟增益
}

//定位识别参数
public struct Calib_Pram
{
    public int ThreshValue_H_MIN { get; set; } //最小轮廓阈值
    public float ThreshValue_H { get; set; } //轮廓阈值系数
    public int ThreshValue_L { get; set; } //低阈值
    public float Round { get; set; } //圆度
    public int Area { get; set; } //轮廓面积
    public float Radius { get; set; } //拟合误差
    public int Delta { get; set; } //灰度差值
    public int Value { get; set; } //查询范围
    public int Find { get; set; } //查询误差

    public float CornerYDis { get; set; }
    public int FilterFarthest3DPointDis { get; set; }
    public int FilterClosest3DPointDis { get; set; }
    public int Cluster3DPointDis { get; set; }
    public int ThetaMin { get; set; }
    public int ThetaMax { get; set; }
    public float Filter3DCulsterDis { get; set; }
}

public enum BarcodeGunCommuMethod
{
    串口,
    Usb
}

//扫码枪串口参数
public struct GunSerial
{
    public string Serial { get; set; } //串口号 Com
    public int BaudRate { get; set; } //波特率 baud
}

//系统参数
public struct SysParam
{
    public int StationName { get; set; } //站点名称
    public bool SaveLog { get; set; } //是否保存日志
    public bool IsDeviation { get; set; } //是否来料偏差
    public int TriggerMode { get; set; } //触发模式
    public bool IsProjector { get; set; } //是否打开投影仪
    public string LogLevel { get; set; } //日志等级
    public bool IsBarcodeGun { get; set; } //是否打开扫码枪
}

//来料偏差参数 Limit
public struct Deviation
{
    public int DeviationSet { get; set; } //来料参数
    public int RemoveNum { get; set; } //异常过滤点数
    public int FirstMethod { get; set; } //点云第一次匹配方式
    public int ICPDistFirst { get; set; } //ICP配置点对距离1
    public int ICPDistSecond { get; set; } //ICP配置点对距离2
    public int ICPEstimation { get; set; } //ICP匹配评估方式
    public double ICPFitness { get; set; } //ICP匹配健壮分数
    public double ICPRmse { get; set; } //ICP匹配RMSE分数
    public int ICPMaxIter { get; set; } //ICP最大迭代次数
    public int ICPNumber { get; set; } //ICP匹配次数
    public bool IsPointCloud { get; set; } //是否打开点云图
    public float MaxHeight { get; set; } //最大高度
    public float MinHeight { get; set; } //最小高度
    public int DeviationMode { get; set; } //来料参数模式
    public int DeviationCamID { get; set; } //计算来料偏差的相机
    public bool IsDownSampleShow { get; set; } //查看来料偏差时是否显示处理后的图
    public bool IsCluster { get; set; } //是否进行点云聚类
    public int Epsilon { get; set; } //聚类的邻域距离
    public int Minpts { get; set; } //聚类的最小点数
}

//服务器参数
public struct ServiceParam
{
    public string IP { get; set; } //
    public string Port { get; set; }
}

public enum ProState
{
    Run,
    Offset,
    Reset,
    Stop
}

//一组枪示教点信息结构体
public struct XMLInfo
{
    public int GunID;
    public int SumNum;
    public int Pre_SumNum;
    public List<Tech_Info> Info_Work; //示教点信息列表
    public List<MarkInfo> ListMark_Work; //加载项目后从XML中获取的标记位置信息列表
    public List<Tech_Info> Info_PreWork; //示教预拧点信息列表
    public List<MarkInfo> ListMark_PreWork; //加载项目后从XML中获取的预拧标记位置信息列表
}

public struct Tech_Info
{
    public int Index;
    public int i_type; //预拧或者拧紧
    public int Calib_ID; //标定板的编号，支持一个枪带两个标定板
    public int poseID;
    public int camID;
    public double X;
    public double Y;
    public double Z; //统一在cam0坐标系下
    public double CamX;
    public double CamY;
    public double CamZ;
    public float OffsetAngel;
    public int OffSet;
    public int p_set;
    public Screw screw;
    public float MinToruqe;
    public float MaxToruqe;
    public float MinAngle;
    public float MaxAngle;
    public int GunNotinMax;
    public int BoardHeight;

    public static Tech_Info Parse(XElement node)
    {
#pragma warning disable CS8602 // 解引用可能出现空引用。
        var elements = node.Elements().Select(x => x.Value).ToArray();
        if (elements.Length < 22) // Work 有 22 个元素，PreWork 有 23 个元素（多一个 Sequence）
            throw new FormatException("XML 文件格式有误。");
        return new Tech_Info
        {
            Index = Convert.ToInt32(node.Attribute("ID").Value),
            p_set = Convert.ToInt32(elements[0]),
            screw = Enum.Parse<Screw>(elements[1]),
            i_type = Convert.ToInt32(elements[2]),
            MinToruqe = Convert.ToInt32(elements[3]),
            MaxToruqe = Convert.ToInt32(elements[4]),
            MinAngle = Convert.ToInt32(elements[5]),
            MaxAngle = Convert.ToInt32(elements[6]),
            Calib_ID = Convert.ToInt32(elements[7]),
            camID = Convert.ToInt32(elements[8]),
            X = Convert.ToDouble(elements[9]),
            Y = Convert.ToDouble(elements[10]),
            Z = Convert.ToDouble(elements[11]),
            CamX = Convert.ToDouble(elements[12]),
            CamY = Convert.ToDouble(elements[13]),
            CamZ = Convert.ToDouble(elements[14]),
            OffSet = Convert.ToInt32(elements[15]),
            OffsetAngel = Convert.ToSingle(elements[16]),
            poseID = Convert.ToInt32(elements[20]),
            GunNotinMax = Convert.ToInt32(elements[21]),
            BoardHeight= Convert.ToInt32(elements[22])
        };
#pragma warning restore CS8602 // 解引用可能出现空引用。
    }
}

//标记点信息结构体
public struct MarkInfo
{
    public int X;
    public int Y;
    public int Radius;
    public string Color;

    public static MarkInfo Parse(XElement node)
    {
#pragma warning disable CS8602 // 解引用可能出现空引用。
        return new MarkInfo
        {
            X = Convert.ToInt32(node.Element("ImgX").Value),
            Y = Convert.ToInt32(node.Element("ImgY").Value),
            Radius = Convert.ToInt32(node.Element("Radiu").Value),
        };
#pragma warning restore CS8602 // 解引用可能出现空引用。
    }
}

public  class SaveTighteningImage
{
    public bool IsAutoSave;
    public int SaveDays=3;

}
