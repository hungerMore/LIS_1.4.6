#pragma warning disable IDE1006 // 命名样式
#pragma warning disable CS8618 // 在退出构造函数时，不可为 null 的字段必须包含非 null 值。请考虑声明为可以为 null。

namespace TsLib;

public sealed class PublicData
{
    #region 单例模式

    internal static PublicData Instance { get; } = new();

    // 拒绝外部实例化
    private PublicData() { }

    #endregion

    public List<Gun_Result> list_GunResult { get; set; } = new List<Gun_Result>();
    public List<string> Send_Msg { get; set; } = new List<string>();
    public List<string> Rev_Msg { get; set; } = new List<string>();
    public List<string> Err_Msg { get; set; } = new List<string>();
    public int P_set { get; set; }
    public int Pset_current { get; set; }
    public int i_enable { get; set; }
    public bool b_enable { get; set; }
    public int i_unable { get; set; }
    public bool b_unable { get; set; }
    public int i_OK { get; set; }
    public bool b_OK { get; set; }
    public int i_NG { get; set; }
    public bool b_NG { get; set; }
    public bool b_Depth { get; set; }
    public string? m_StrRole { get; set; }
    public string m_StrName { get; set; }
    public bool b_Login { get; set; }
    public bool b_Start { get; set; }
    public bool b_Set { get; set; }
    public bool b_Root { get; set; }
    public int GunReceiveTimeout { get; set; }
    public int GunSendTimeout { get; set; }
    public bool OutPositionReceive { get; set; }
    //public string GunBarCodeStr { get; set; }
    public Action<string> GunBarCodeAction { get; set; }
    public Action<string> GunDisconnectAction { get; set; }
}
