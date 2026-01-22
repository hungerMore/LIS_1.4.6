using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Windows;
using System.Xml.Linq;
using System.Xml.XPath;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.Theme;
using MaterialDesignThemes.Wpf;
using ParamLib;
using MainControl = TsLib.MainControl;

namespace IndustrialLocationSystem;

public partial class TeachEdit : Window
{
    public TeachEdit()
    {
        InitializeComponent();
        try
        {
            this.DataContext = new TeachEditViewModel(this);
        }
        catch (Exception e)
        {
            TsLib.LogHelper.ShowRXMsg(e.Message, TsLib.LogLevel.Error, true);
            MessageBox.Show(
                "无法进行示教编辑。原因：" + e.Message,
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            this.Loaded += delegate
            {
                this.Close();
            };
        }
        if (ILSTheme.GetTheme() == ThemeType.Dark)
        {
            ThemeAssist.SetTheme(this, BaseTheme.Dark);
        }
    }
}

partial class TeachEditViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<TeachPointModel> teachPoints;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BulkEditCommand))]
    private string? offset;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BulkEditCommand))]
    private string? radius;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BulkEditCommand))]
    private string? gunNotinMax;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BulkEditCommand), nameof(DeleteCommand))]
    private string selectedIds = "";

    private readonly Window window;

    private XDocument doc;

    private XElement work;

    public TeachEditViewModel(Window window)
    {
        this.window = window;
        LoadXml();
    }

    [MemberNotNull(nameof(TeachPoints), nameof(doc), nameof(work))]
    private void LoadXml()
    {
        var gunId = MainControl.Instance.gunID;
        var xmlPath = MainControl.Instance.xmlPath!;

        doc = XDocument.Load(xmlPath);
        work = doc.XPathSelectElement($"//Gun[@ID='{gunId}']/Tech[@Type='Work']")!;
        if (work is null)
            throw new FormatException("当前没有示教信息，请先进行示教。");
        TeachPoints = new(work.Elements("NO.").Select(x => TeachPointModel.CreateFrom(x)));
    }

    [RelayCommand]
    private void SelectionChanged(IList selectedItems)
    {
        var techs = selectedItems.OfType<TeachPointModel>().Select(x => x.Id).ToArray();
        if (techs.Length == 0)
            return; 

        SelectedIds = GetRangesText(techs);

        // 生成形如 1-4, 6, 8-10 的字符串
        static string GetRangesText(int[] ids)
        {
            Array.Sort(ids);
            if (ids.Length == 0)
                return "";
            if (ids.Length == 1)
                return ids[0].ToString();

            var ranges = new List<string>();
            for (int i = 0; i < ids.Length; i++)
            {
                int start = ids[i];
                while (i < ids.Length - 1 && ids[i + 1] == ids[i] + 1)
                {
                    i++;
                }
                if (start != ids[i])
                {
                    ranges.Add($"{start}-{ids[i]}");
                }
                else
                {
                    ranges.Add(start.ToString());
                }
            }
            return string.Join(", ", ranges);
        }
    }

    private bool CanBulkEdit() =>
        !string.IsNullOrEmpty(SelectedIds)
        && (!string.IsNullOrEmpty(Offset) || !string.IsNullOrEmpty(Radius) || !string.IsNullOrEmpty(GunNotinMax));

    [RelayCommand(CanExecute = nameof(CanBulkEdit))]
    private void BulkEdit(IList selectedItems)
    {
        var techs = selectedItems.OfType<TeachPointModel>().ToArray();
        if (techs.Length == 0)
            return;

        var sb = new StringBuilder();
        sb.AppendLine($"示教点批量修改成功。");
        sb.AppendLine($"对示教点 {SelectedIds} 进行了如下修改：");

        if (int.TryParse(Offset, out var offset))
        {
            foreach (var tech in techs)
                tech.OffSet = offset;
            sb.AppendLine($"Offset 设为 {offset}");
        }

        if (int.TryParse(Radius, out var radius))
        {
            foreach (var tech in techs)
                tech.Radius = radius;
            sb.AppendLine($"Radius 设为 {radius}");
        }

        if (int.TryParse(GunNotinMax, out var gunNotinMax))
        {
            foreach (var tech in techs)
                tech.GunNotinMax = gunNotinMax;
            sb.AppendLine($"GunNotinMax 设为 {gunNotinMax}");
        }

        MessageBox.Show(sb.ToString(), "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private bool CanDelete => !string.IsNullOrEmpty(SelectedIds)
        && !Param.IsMultiGunLockMode
        && !Param.IsPreWorkModeActive;

    // 记录用户是否使用过删除功能，从而在保存时判断是否需要清除过时的预拧及互锁数据
    private bool hasUserDeleted = false;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete(IList selectedItems)
    {
        if (MessageBox.Show("删除示教点将导致剩余示教点的ID重新计算，是否继续？", "提示", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;

        var techs = selectedItems.OfType<TeachPointModel>().ToArray();
        if (techs.Length == 0)
            return;

        MessageBox.Show($"示教点 {SelectedIds} 删除成功。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        SelectedIds = "";

        foreach (var tech in techs)
        {
            TeachPoints.Remove(tech);
            tech.Node.Remove();
        }

        for (int i = 0; i < TeachPoints.Count; i++)
        {
            TeachPoints[i].Id = i + 1;
        }

        work.Element("Sum")!.SetAttributeValue("Num", TeachPoints.Count);
    }

    [RelayCommand]
    private void Save()
    {
        foreach (var tech in TeachPoints)
            tech.ApplyChanges();

        var xmlPath = MainControl.Instance.xmlPath!;
        if (hasUserDeleted)
            RemoveInvalidXmlElements();
        doc.Save(xmlPath);

        TsLib.LogHelper.ShowRXMsg("保存成功", TsLib.LogLevel.Info, true);
        MessageBox.Show(
            "示教数据保存成功。",
            "提示",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );

        foreach (var tech in TeachPoints)
        {
            tech.ResetIsModified();
        }

        //window.DialogResult = true;

        MainControl.Instance.LoadData();
        MainControl.Instance.ReloadTeachPage();
    }

    // 去除XML中关于预拧及互锁功能的节点
    private void RemoveInvalidXmlElements()
    {
        var gunId = MainControl.Instance.gunID;
        // 删除当前枪的预拧信息（如果有）
        doc.XPathSelectElement($"//Gun[@ID='{gunId}']/Tech[@Type='Pre-Work']")?.Remove();
        // 删除多枪互锁信息（如果有）
        doc.XPathSelectElement("//SyncGroup")?.Remove();
    }

    [RelayCommand]
    private void Close(CancelEventArgs e)
    {
        if (TeachPoints.Any(x => x.IsModified))
        {
            if (
                MessageBox.Show("有未保存的修改。确定退出？", "提示", MessageBoxButton.YesNo)
                != MessageBoxResult.Yes
            )
                e.Cancel = true;
        }
    }

    [RelayCommand]
    private void Reload()
    {
        if (TeachPoints.Any(x => x.IsModified))
        {
            if (
                MessageBox.Show("有未保存的修改。确定重新加载？", "提示", MessageBoxButton.YesNo)
                == MessageBoxResult.Yes
            )
            {
                LoadXml();
                hasUserDeleted = false;
                SelectedIds = "";
            }
        }
    }
}

sealed partial class TeachPointModel : ObservableObject
{
    [ObservableProperty]
    private int id;

    [ObservableProperty]
    private double x;

    [ObservableProperty]
    private double y;

    [ObservableProperty]
    private double z;

    [ObservableProperty]
    private int offSet;

    [ObservableProperty]
    private int imgX;

    [ObservableProperty]
    private int imgY;

    [ObservableProperty]
    private int radius;

    [ObservableProperty]
    private int calibId;

    [ObservableProperty]
    private int poseId;

    [ObservableProperty]
    private int gunNotinMax;

    public bool IsModified { get; private set; }

    public void ResetIsModified() => IsModified = false;

    public XElement Node { get; init; }

    public TeachPointModel(XElement node)
    {
        Node = node;
        PropertyChanged += (_, _) => IsModified = true;
    }

    public void ApplyChanges()
    {
        if (!IsModified)
            return;
        Node.SetAttributeValue("ID", Id);
        Node.SetElementValue("X", X);
        Node.SetElementValue("Y", Y);
        Node.SetElementValue("Z", Z);
        Node.SetElementValue("OffSet", OffSet);
        Node.SetElementValue("ImgX", ImgX);
        Node.SetElementValue("ImgY", ImgY);
        Node.SetElementValue("Radiu", Radius);
        Node.SetElementValue("Calib_ID", CalibId);
        Node.SetElementValue("Pose_ID", PoseId);
        Node.SetElementValue("GunNotinMax", GunNotinMax);
        if (CalibId >= Param.CalibList.Count)
            return;
        if (PoseId >= Param.CalibList[CalibId].poseInfo.poseDatas.Count)
            return;
        string boardeight = Convert.ToInt32(Z - Param.CalibList[CalibId].poseInfo.poseDatas[PoseId].z).ToString();
        Node.SetElementValue("BoardHeight", boardeight);
    }

    public static TeachPointModel CreateFrom(XElement node)
    {
#pragma warning disable MVVMTK0034, CS8604
        return new TeachPointModel(node)
        {
            id = (int)node.Attribute("ID"),
            x = (double)node.Element("X"),
            y = (double)node.Element("Y"),
            z = (double)node.Element("Z"),
            offSet = (int)node.Element("OffSet"),
            imgX = (int)node.Element("ImgX"),
            imgY = (int)node.Element("ImgY"),
            radius = (int)node.Element("Radiu"),
            calibId = (int)node.Element("Calib_ID"),
            poseId = (int)node.Element("Pose_ID"),
            gunNotinMax = (int)node.Element("GunNotinMax"),
        };
#pragma warning restore MVVMTK0034, CS8604
    }
}
