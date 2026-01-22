using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Xml.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.Model;
using ParamLib;

namespace IndustrialLocationSystem.Dialogs;

public partial class InterlockManageWindow : Window
{
    private readonly MainWindowUIViewModel _mainViewModel;

    public InterlockManageWindow(MainWindowUIViewModel mainViewModel)
    {
        InitializeComponent();
        _mainViewModel = mainViewModel;
        this.DataContext = new InterlockManageViewModel();
    }
}

public partial class InterlockManageViewModel : ObservableObject
{
    private readonly string xmlFile;

    [ObservableProperty]
    private bool isActive = true;

    public List<Gun> Guns { get; } = new();

    public ObservableCollection<Rule> Rules { get; } = new();

    public static GunToWorkIDsConverter GunToWorkIDsConverter { get; private set; }

    public InterlockManageViewModel()
    {
        // 这里直接从 XML 文件中对电枪等信息进行读取，而不从其他 ViewModel 中获取，便于解耦
        xmlFile = Path.Combine(Param.Str_Path, Param.Project + ".xml");
        LoadXml(xmlFile);
        // 每次加载xml文件后，都重新创建转换器，确保它的内容是最新的
        GunToWorkIDsConverter = new GunToWorkIDsConverter(Guns);
    }

    private void LoadXml(string xmlFile)
    {
        var doc = XDocument.Load(xmlFile);
        foreach (var gunNode in doc.Root.Elements("Gun"))
        {
            var techNode = gunNode
                .Elements("Tech")
                .FirstOrDefault(x => x.Attribute("Type").Value == "Work");
            var gun = new Gun { Id = gunNode.Attribute("ID").Value };
            foreach (var node in techNode.Elements("NO."))
            {
                var work = node.Attribute("ID").Value;
                gun.TeachWorks.Add(work);
            }
            Guns.Add(gun);
        }
        var syncGroupNode = doc.Root.Element("SyncGroup");
        if (syncGroupNode != null)
        {
            IsActive = Convert.ToBoolean(syncGroupNode.Attribute("IsActive").Value);
            var index = 1;
            foreach (var ruleNode in syncGroupNode.Elements("Rule"))
            {
                var rule = new Rule { Index = index++ };
                foreach (var itemNode in ruleNode.Elements("NO."))
                {
                    var gunId = itemNode.Attribute("GunID").Value;
                    var workId = itemNode.Attribute("ID").Value;
                    rule.Group.Add(new RuleItem { GunID = gunId, TeachWorkID = workId });
                }
                Rules.Add(rule);
            }
        }
        // 在保存时判断是否存在节点，如果不存在则创建
        //else
        //{
        //    doc.Root.Add(new XElement("SyncGroup", new XAttribute("IsActive", true)));
        //    doc.Save(xmlFile);
        //}
    }

    [RelayCommand]
    private void Save()
    {
        /* 在保存时需要做以下检查：
         * 1. 每个 Rule 中至少有两个 RuleItem
         * 2. 每个 Rule 中的每个 RuleItem 的 GunID 和 TeachWorkID 都不能为空
         * 3. 每个 Rule 中的每个 RuleItem 的 GunID 不能是相同的
         */
        foreach (var rule in Rules)
        {
            if (rule.Group.Count < 2)
            {
                MessageBox.Show($"同步组 {rule.Index} 中的项目少于 2", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            foreach (var item in rule.Group)
            {
                if (string.IsNullOrEmpty(item.GunID) || string.IsNullOrEmpty(item.TeachWorkID))
                {
                    MessageBox.Show($"同步组 {rule.Index} 中的项目的电枪 ID 或螺丝 ID 为空", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            if (rule.Group.GroupBy(x => x.GunID).Any(x => x.Count() > 1))
            {
                MessageBox.Show($"同步组 {rule.Index} 中的项目的电枪 ID 重复", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }

        var doc = XDocument.Load(xmlFile);
        var syncGroupNode = doc.Root.Element("SyncGroup");
        if (syncGroupNode == null)
        {
            syncGroupNode = new XElement("SyncGroup", new XAttribute("IsActive", IsActive));
            doc.Root.Add(syncGroupNode);
        }
        else
        {
            syncGroupNode.RemoveNodes();
            syncGroupNode.Attribute("IsActive").SetValue(IsActive);
        }
        foreach (var rule in Rules)
        {
            var node = new XElement("Rule");
            foreach (var item in rule.Group)
            {
                node.Add(new XElement("NO.",
                    new XAttribute("GunID", item.GunID),
                    new XAttribute("ID", item.TeachWorkID)));
            }
            syncGroupNode.Add(node);
        }
        doc.Save(xmlFile);

        MessageBox.Show("保存成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    private void RemoveRule(Rule rule)
    {
        Rules.Remove(rule);
        // 更新Index
        for (var i = 0; i < Rules.Count; i++)
        {
            Rules[i].Index = i + 1;
        }
    }

    [RelayCommand]
    private void AddRule()
    {
        var rule = new Rule { Index = Rules.Count + 1 };
        rule.Group.Add(new());
        Rules.Add(rule);
    }
}

public class Gun
{
    public string Id { get; init; }

    public List<string> TeachWorks { get; } = new();
}

public partial class Rule : ObservableObject
{
    [ObservableProperty]
    private int index;
    public ObservableCollection<RuleItem> Group { get; } = new();

    [RelayCommand]
    private void AddItem()
    {
        Group.Add(new RuleItem());
    }

    [RelayCommand]
    private void RemoveItem(RuleItem item)
    {
        Group.Remove(item);
    }
}

public class RuleItem
{
    public string GunID { get; init; }
    public string TeachWorkID { get; init; }
}

public class GunToWorkIDsConverter : IValueConverter
{
    private readonly List<Gun> guns;

    public GunToWorkIDsConverter(List<Gun> guns)
    {
        this.guns = guns;
    }

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string gunID)
        {
            return guns.FirstOrDefault(x => x.Id == gunID)?.TeachWorks;
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
