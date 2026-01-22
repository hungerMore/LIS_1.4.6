using System.Drawing;
using System.Xml.Linq;
using Emgu.CV;
using Emgu.CV.Structure;
using ParamLib;

namespace TsLib;

public struct ListPointInfo
{
    public int GunID;
    public List<ResultInfo> listpoint;
}

//示教点信息结构体
public struct Limit_Info
{
    public int Index;
    public string Type;
    public float MinToruqe;
    public float MaxToruqe;
    public float MinAngle;
    public float MaxAngle;
}

public struct PointInfo
{
    public int GunID;
    public int Index;
    public int CamID;
    public double X;
    public double Y;
    public double Z;
    public double CamX;
    public double CamY;
    public double CamZ;
    public double Angel;
    public int BoardHeight;
}

//相机采集图像结构体
public struct Struct_img
{
    public Image<Bgr, byte> img_RGB;
    public byte[] img_Depth;
    public Image<Gray, byte> img_IR_Left;
    public Image<Gray, byte> img_IR_Right;
}

public struct NewPoint
{
    public int GunID;
    public List<Point3D> List_NewWork;
    public List<Point3D> List_NewPreWork;
}

enum FunctionIndex
{
    MainPage,
    TeachingPage,
    CalibPage,
    LoadProjectPage,
    GunTestPage,
    ParamPage,
    DebugPage,
    CommPage,
    TaskPage,
    SetParamPage,
    UnKnown
}

//enum Lailiao_addcheckenum
//{
//    Liaoliao_addcheckenum_null = 0,
//    Liaoliao_addcheckenum_color = 1,
//    Liaoliao_addcheckenum_led = 2,
//    Liaoliao_addcheckenum_aruco = 3,
//    Liaoliao_addcheckenum_end = 4
//}

//
// 摘要:
//     表示三维 (3D) 数据点的坐标。 用三维图表执行自定义绘图时使用此类。
public class Point3D
{
    public Point3D() { }

    public Point3D(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public float X { get; set; }

    public float Y { get; set; }

    public float Z { get; set; }

    public PointF PointF { get; set; }
}

/// <summary>
/// 用于多枪互锁模式的同步规则
/// </summary>
public class SyncGroup
{
    public IList<SyncRule>? Rules { get; init; }

    public bool IsActive { get; init; }

    public SyncGroup(XElement? projectNode)
    {
        var syncGroupNode = projectNode?.Element("SyncGroup");
        if (syncGroupNode != null)
        {
            Rules = syncGroupNode.Elements("Rule").Select(x => new SyncRule(x)).ToList();
            IsActive = Convert.ToBoolean(syncGroupNode.Attribute("IsActive")!.Value);
        }
    }

    /// <summary>
    /// 给定螺丝是否拥有同步规则
    /// </summary>
    public bool HasRule(int gunId, int id)
    {
        if (Rules == null)
        {
            return false;
        }

        return Rules.Any(rule => rule.Items.Contains((gunId, id)));
    }

    /// <summary>
    /// 获取给定螺丝所在同步规则中的其他所有螺丝
    /// </summary>
    public IEnumerable<(int GunId, int Id)> GetOtherRuleItems(int gunId, int id)
    {
        var rule = Rules?.Where(r => r.Contains(gunId, id)).FirstOrDefault();
        if (rule == null)
            return Enumerable.Empty<(int GunId, int ID)>();
        return rule.Items.Where(x => x.GunId != gunId || x.Id != id);
    }

    public class SyncRule
    {
        public IList<(int GunId, int Id)> Items { get; init; }

        public SyncRule(XElement ruleNode)
        {
            Items = ruleNode
                .Elements("NO.")
                .Select(x =>
                    (int.Parse(x.Attribute("GunID")!.Value), int.Parse(x.Attribute("ID")!.Value))
                )
                .ToList();
        }

        public bool Contains(int gunId, int id)
        {
            return Items.Contains((gunId, id));
        }
    }
}
