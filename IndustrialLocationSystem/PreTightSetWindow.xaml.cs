using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using ParamLib; //调用ParamLib库
using TsLib;
using System.Linq; //调用TsLib库，其中log功能不是必须的

namespace IndustrialLocationSystem;

public partial class PreTightSetWindow : Window
{
    private MainWindowUIViewModel? _viewModel;
    private PreTightSet? preTightSet;
    private IList<ListBoxModel>? _orderList;

    public PreTightSetWindow(MainWindowUIViewModel mainViewModel)
    {
        InitializeComponent();

        try
        {
            _viewModel = mainViewModel;
            string projectName = Param.Project;
            XMLInfo techInfo = mainViewModel.MainControl!.List_TechInfo;
            int teachNum = mainViewModel.MainControl.i_SumNum;
            preTightSet = new PreTightSet(projectName, techInfo, teachNum)
            {
                gunID = mainViewModel.MainControl.gunID
            }; //调用TsLib库
            var pts = new PreTightSetViewModel(mainViewModel, preTightSet, this);
            this.DataContext = pts;
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
        }
    }
}

public partial class PreTightSetViewModel : ObservableObject
{
    private readonly PreTightSet preTightSet; //调用TsLib库
    private readonly Window window;
    private readonly PublicData publicData = GlobalData.publicData; //调用TsLib库

    #region 与拧紧设置是否一致

    public IList<string> PreTightSetConsistencyItemsSource { get; } = new[] { "True", "False" };

    // 默认拧紧顺序与螺丝顺序不一致
    [ObservableProperty]
    private string preTightSetConsistencySelectedItem = "False";

    partial void OnPreTightSetConsistencySelectedItemChanged(string value)
    {
        preTightSet.list_num.Clear();
        if (value == PreTightSetConsistencyItemsSource[0])
        {
            for (int i = 0; i < OrderList.Count; i++)
            {
                OrderList[i].IsSelected = true;

                if (!preTightSet.list_num.Contains(OrderList[i].OrderSet))
                {
                    preTightSet.list_num.Add(OrderList[i].OrderSet);
                }
            }
            if (preTightSet.Num == preTightSet.TechInfo.Info_Work.Count)
            {
                PreTightTotalCount = preTightSet.Num;
                IsOrderListBoxEnabled = false;
                UpdatePreTightOrderInfo();
            }
            else
            {
                MessageBox.Show("设置的螺丝总数与示教完成的螺丝总数不一致，请检查后重试", "注意", MessageBoxButton.OK);
            }
        }
        else
        {
            foreach (var item in OrderList)
            {
                item.IsSelected = false;
            }
            // ListChanged 本身就会调用更新界面的方法
            //UpdatePreTightOrderInfo();
            IsOrderListBoxEnabled = true;
        }
    }

    private bool PreTightSetConsistency => Convert.ToBoolean(PreTightSetConsistencySelectedItem);

    #endregion

    #region 预拧总数

    [ObservableProperty]
    private int preTightTotalCount;

    partial void OnPreTightTotalCountChanged(int value)
    {
        preTightSet.i_SumNum = value;
    }

    #endregion

    #region Pset

    public IList<string> PsetItemsSource { get; }

    [ObservableProperty]
    private string psetSelectedItem;

    partial void OnPsetSelectedItemChanged(string value)
    {
        try
        {
            var pset = value.Trim();
            if (pset.Equals(preTightSet.str_Model))
                return;

            if (!preTightSet.b_Change)
            {
                LogHelper.Event_LogShow($"选择预拧紧电枪程序：{pset}");
            }
            else
            {
                LogHelper.Event_LogShow($"修改选择的预拧紧电枪程序将{preTightSet.str_Model}修改为：{pset}");
            }
            preTightSet.str_Model = pset;
        }
        catch (Exception e)
        {
            LogHelper.Event_LogShow(e.ToString(), LogLevel.Error);
        }
    }

    #endregion

    #region 预拧顺序

    public BindingList<ListBoxModel> OrderList { get; } = new();

    [ObservableProperty]
    private bool isOrderListBoxEnabled = true;

    private void OrderList_ListChanged(object? sender, ListChangedEventArgs e)
    {
        try
        {
            var model = OrderList[e.NewIndex];
            if (model.IsSelected && !preTightSet.list_num.Contains(model.OrderSet))
            {
                preTightSet.list_num.Add(model.OrderSet);
            }
            else if (!model.IsSelected && preTightSet.list_num.Contains(model.OrderSet))
            {
                preTightSet.list_num.Remove(model.OrderSet);
            }
            UpdatePreTightOrderInfo();
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
        }
    }

    /// <summary>
    /// 更新预拧紧顺序信息及预拧总数
    /// </summary>
    private void UpdatePreTightOrderInfo()
    {
        if (preTightSet.list_num.Count > 0)
        {
            PreTightOrderDisplayText = $@"预拧顺序：{string.Join(", ", preTightSet.list_num)};";
        }
        else
        {
            PreTightOrderDisplayText = "未选中预拧紧顺序";
        }
        PreTightTotalCount = preTightSet.list_num.Count;
    }

    [ObservableProperty]
    private string preTightOrderDisplayText = "";

    #endregion

    public PreTightSetViewModel(MainWindowUIViewModel viewModel, PreTightSet preTightSet, Window window)
    {
        this.preTightSet = preTightSet;
        this.window = window;
        PsetItemsSource = Param.GetPsetListByID(viewModel.MainControl!.gunID);
        PsetSelectedItem = this.preTightSet.str_Model;

        OrderList.Clear();
        for (int n = 0; n < this.preTightSet.Num; n++)
        {
            OrderList.Add(new ListBoxModel { OrderSet = n + 1 });
        }
        // 从 XML 文件中读取保存的预拧紧顺序
        // TODO: 这里应该考虑使用下面的 last_list_num 属性
        if (preTightSet.Load())
        {
            for (int i = 0; i < preTightSet.list_num.Count; i++)
            {
                var node = OrderList.FirstOrDefault(x => x.OrderSet == preTightSet.list_num[i]);
                if (node == null)
                    throw new Exception($"预拧紧顺序读取失败，找不到对应 Sequence={preTightSet.list_num[i]} 的标记点");
                node.IsSelected = true;
            }
        }
        OrderList.ListChanged += OrderList_ListChanged;

        if (!this.preTightSet.readlastOrder())
            return;
        bool techEquals = viewModel.MainControl.IsMarkLocationEquals();
        if (this.preTightSet.last_list_num.Count > 0 && techEquals)
        {
            //UpdatePreTightOrderInfo();
        }
        else if (this.preTightSet.last_list_num.Count > 0 && !techEquals)
        {
            PreTightOrderDisplayText = "示教已经改变，请重新设置预拧";
        }
        UpdatePreTightOrderInfo();
    }

    [RelayCommand]
    private void Complete()
    {
        try
        {
            if (preTightSet.i_SumNum <= 0 || preTightSet.list_num.Count <= 0)
            {
                MessageBox.Show("请设置预拧螺丝的顺序");
                return;
            }

            if (preTightSet.i_SumNum != preTightSet.list_num.Count)
            {
                MessageBox.Show("设置的预拧螺丝总数与勾选的拧紧顺序总数不一致，请检查后再进行保存设置");
                return;
            }

            if (preTightSet.list_num.Count > 0 && preTightSet.Save())
            {
                LogHelper.Event_LogShow(
                    $"预拧设置完成，预拧紧顺序为：({string.Join(", ", preTightSet.list_num)})",
                    true
                );
            }
            else if (
                0 == preTightSet.list_num.Count
                && MessageBox.Show(
                    "设置电枪" + preTightSet.gunID.ToString() + "的预拧螺丝总数是：0 ,是否将原有预拧紧设置数据清空！",
                    "提示",
                    MessageBoxButton.OKCancel
                ) == System.Windows.MessageBoxResult.OK
            )
            {
                preTightSet.Clear();
            }
            MessageBox.Show("预拧设置完毕");
            window.Close();
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
        }
    }
}

public partial class ListBoxModel : ObservableObject
{
    public int OrderSet { get; init; }

    [ObservableProperty]
    private bool isSelected = false;
}
