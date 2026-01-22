using CommunityToolkit.Mvvm.ComponentModel;
using ParamLib;

namespace TsLib;

public class GunResultViewModel : TsLib.Mvvm.ObservableObject
{
    public GunResultViewModel()
    {
        X = "0";
        Y = "0";
        Z = "0";
    }

    private string? gunID;

    public string? GunID
    {
        get => gunID;
        set => SetProperty(ref gunID, value);
    }

    private string? x;

    public string? X
    {
        get => x;
        set => SetProperty(ref x, value);
    }

    private string? y;

    public string? Y
    {
        get => y;
        set => SetProperty(ref y, value);
    }

    private string? z;

    public string? Z
    {
        get => z;
        set => SetProperty(ref z, value);
    }

    private string? toruqe;

    public string? Toruqe
    {
        get => toruqe;
        set => SetProperty(ref toruqe, value);
    }

    private string? nMContent;

    public string? NMContent
    {
        get => nMContent;
        set => SetProperty(ref nMContent, value);
    }

    private string? degContent;

    public string? DegContent
    {
        get => degContent;
        set => SetProperty(ref degContent, value);
    }

    private string? gunResult;

    public string? GunResult
    {
        get => gunResult;
        set => SetProperty(ref gunResult, value);
    }

    private int? iD;

    public int? ID
    {
        get => iD;
        set => SetProperty(ref iD, value);
    }
}

public class GunStateViewModel : TsLib.Mvvm.ObservableObject
{
    public GunStateViewModel(string id, string position = "Wait", string gun = "Wait")
    {
        PositionState = position;
        GunState = gun;
        GunName = "电枪 " + (int.Parse(id) + 1);
        GunID = id;
        Daowei="到位" + (int.Parse(id) + 1);
        RoleName = Param.UserName;
        GunStateIsVisable = Param.GunStateShowList[0].isChecked;
        NMContentIsVisable = Param.GunStateShowList[1].isChecked;
        DegContentIsVisable = Param.GunStateShowList[2].isChecked;
        PositionStateIsVisable = Param.GunStateShowList[3].isChecked;
        GunPositionStateConverterParameter = "0";
    }
    private string gunname;

    public string GunName
    {
        get { return gunname; }
        set => SetProperty(ref gunname, value);
    }
    private string daowei;

    public string Daowei
    {
        get { return daowei; }
        set => SetProperty(ref daowei, value);
    }
    private string? roleName;

    public string? RoleName
    {
        get => roleName;
        set => SetProperty(ref roleName, value);
    }

    private string? workContent;

    public string? WorkContent
    {
        get => workContent;
        set => SetProperty(ref workContent, value);
    }

    private string? sumContent;

    public string? SumContent
    {
        get => sumContent;
        set => SetProperty(ref sumContent, value);
    }

    private string? numContent;

    public string? NumContent
    {
        get => numContent;
        set => SetProperty(ref numContent, value);
    }

    private string? degContent;

    public string? DegContent
    {
        get => degContent;
        set => SetProperty(ref degContent, value);
    }

    private string? nmContent;

    public string? NMContent
    {
        get => nmContent;
        set => SetProperty(ref nmContent, value);
    }

    private string? positionState;

    public string? PositionState
    {
        get => positionState;
        set => SetProperty(ref positionState, value);
    }

    private string? gunState;

    public string? GunState
    {
        get => gunState;
        set => SetProperty(ref gunState, value);
    }

    private string? gunPositionStateConverterParameter;

    public string? GunPositionStateConverterParameter
    {
        get => gunPositionStateConverterParameter;
        set => SetProperty(ref gunPositionStateConverterParameter, value);
    }

    private string? modelContent;

    public string? ModelContent
    {
        get => modelContent;
        set => SetProperty(ref modelContent, value);
    }

    private string? gunID;

    public string? GunID
    {
        get => gunID;
        set => SetProperty(ref gunID, value);
    }

    private bool? gunStateIsVisable;

    public bool? GunStateIsVisable
    {
        get => gunStateIsVisable;
        set => SetProperty(ref gunStateIsVisable, value);
    }

    private bool? nmContentIsVisable;

    public bool? NMContentIsVisable
    {
        get => nmContentIsVisable;
        set => SetProperty(ref nmContentIsVisable, value);
    }

    private bool? degContentIsVisable;

    public bool? DegContentIsVisable
    {
        get => degContentIsVisable;
        set => SetProperty(ref degContentIsVisable, value);
    }

    private bool? positionStateIsVisable;

    public bool? PositionStateIsVisable
    {
        get => positionStateIsVisable;
        set => SetProperty(ref positionStateIsVisable, value);
    }
}

public partial class TechWorkViewModel : ObservableObject
{
    public static TechWorkViewModel CreateFrom(Tech_Info tech, MarkInfo mark)
    {
        return new TechWorkViewModel()
        {
            ID = tech.Index.ToString(),
            ImgX = mark.X.ToString(),
            ImgY = mark.Y.ToString(),
            Radius = mark.Radius.ToString(),
            X = tech.X.ToString("0.00"),
            Y = tech.Y.ToString("0.00"),
            Z = tech.Z.ToString("0.00"),
            CamX = tech.CamX.ToString("0.00"),
            CamY = tech.CamY.ToString("0.00"),
            CamZ = tech.CamZ.ToString("0.00"),
            OffSet = tech.OffSet.ToString(),
            CalibID = tech.Calib_ID.ToString(),
            CalibDataID = tech.poseID.ToString(),
            GunNotinMax = tech.GunNotinMax.ToString(),
        };
    }

    public TechWorkViewModel Clone() =>
        new TechWorkViewModel()
        {
            ID = ID,
            ImgX = ImgX,
            ImgY = ImgY,
            Radius = Radius,
            X = X,
            Y = Y,
            Z = Z,
            CamX = CamX,
            CamY = CamY,
            CamZ = CamZ,
            OffSet = OffSet,
            CalibID = CalibID,
            CalibDataID = CalibDataID,
            GunNotinMax = GunNotinMax,
        };

    [ObservableProperty]
    private string? iD;

    [ObservableProperty]
    private string? imgX;

    [ObservableProperty]
    private string? imgY;

    [ObservableProperty]
    private string? radius;

    [ObservableProperty]
    private string? x;

    [ObservableProperty]
    private string? y;

    [ObservableProperty]
    private string? z;

    [ObservableProperty]
    private string? camX;

    [ObservableProperty]
    private string? camY;

    [ObservableProperty]
    private string? camZ;

    [ObservableProperty]
    private string? offSet;

    [ObservableProperty]
    private string? calibID;

    [ObservableProperty]
    private string? calibDataID;

    [ObservableProperty]
    private string? gunNotinMax;
}
