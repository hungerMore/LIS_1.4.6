using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace IndustrialLocationSystem.CSharpScript
{
    /// <summary>
    /// CSharpScriptAssemablySetControl.xaml 的交互逻辑
    /// </summary>
    public partial class CSharpScriptAssemablySetControl : UserControl
    {
        private CSharpScriptAssemablyViewModel _viewModel;
        //private IScrpitTool Tool;
        HashSet<string> _referenceAssemblies;
        public static RoutedCommand ButtonClickCommand = new RoutedCommand();
        public event Action UpdateDoc;
        public CSharpScriptAssemablySetControl(HashSet<string> referenceAssemblies)
        {
            InitializeComponent();
            _referenceAssemblies = referenceAssemblies;
            //Tool = tool;
            _viewModel = new();
            DataContext = _viewModel;



            CommandBindings.Add(new CommandBinding(ButtonClickCommand, ButtonClickHandler));

            Loaded += CSharpScriptAssemablySetControl_Loaded;
        }

        private void ButtonClickHandler(object sender, ExecutedRoutedEventArgs e)
        {
            switch (e.Parameter)
            {
                case "Add":
                    AddAssembly();
                    break;
                case "Delete":
                    DeleteAssembly();
                    break;

                default:
                    break;
            }
        }

        private void AddAssembly()
        {
            string name = OpenFilePath();

            if (!string.IsNullOrWhiteSpace(name) && !_viewModel.AssemblyList.Contains(name))
            {
                _viewModel.AssemblyList.Add(System.IO.Path.GetFileName(name));
                _referenceAssemblies.Add(name);
                UpdateDoc();
            }

        }

        private void DeleteAssembly()
        {
            int index = Assemably_ListView.SelectedIndex;
            if (index != -1)
            {
                string item = _viewModel.AssemblyList[index];
                _viewModel.AssemblyList.RemoveAt(index);
                foreach (var assembly in _referenceAssemblies)
                {
                    if(System.IO.Path.GetFileName(assembly) == item)
                    {
                        _referenceAssemblies.Remove(assembly);
                        UpdateDoc();
                    }
                }
            }
        }

        private void CSharpScriptAssemablySetControl_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel.AssemblyList = new();
            foreach (var  assembly in _referenceAssemblies)
            {
                _viewModel.AssemblyList.Add(System.IO.Path.GetFileName(assembly));
            }
            
            Assemably_ListView.ItemsSource = _viewModel.AssemblyList;
        }

        private string OpenFilePath()
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Title = "打开文件";
            //多选
            ofd.Multiselect = true;
            //初始目录
            ofd.InitialDirectory = System.IO.Path.GetDirectoryName(typeof(object).Assembly.Location);
            //设定文件类型
            ofd.Filter = "程序集文件| *.dll";
            ofd.ShowDialog();

            return ofd.FileName;
        }

    }
}
