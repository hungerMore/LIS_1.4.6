using IndustrialLocationSystem.Theme;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Formatting;
using ParamLib;
using RoslynPad.Editor;
using RoslynPad.Roslyn;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using TsLib;
using TsLib.ProcessControl.CSharpScript;
using TsLib.ProcessControl.Process;
using MessageBoxResult = System.Windows.MessageBoxResult;
using Window = System.Windows.Window;

namespace IndustrialLocationSystem.CSharpScript
{
    /// <summary>
    /// CSharpScriptWindow.xaml 的交互逻辑
    /// </summary>
    public partial class CSharpScriptWindow : Window
    {
        private bool MainToolBoxAutoHideFlag = true;//主页下方工具栏 默认不显示
        private string scriptCode;
        private RoslynHost _host;
        private DocumentId _documentId;
        private CSharpScriptViewModel _viewModel;
        public static RoutedCommand ButtonClickCommand { get; } = new RoutedCommand();
        private List<Assembly> allAssemblies;

        public Action resetRun;


        public CSharpScriptWindow()
        {
            InitializeComponent();
            CreateNewAssemably();
            allAssemblies.AddRange(ProcessController.GetInstance().referenceAssembies.Select(assemblyPath => Assembly.LoadFrom(assemblyPath)));
            _host = new CustomRoslynHost(additionalAssemblies: new[]
            {
                Assembly.Load("RoslynPad.Roslyn.Windows"),
                Assembly.Load("RoslynPad.Editor.Windows"),
            }, RoslynHostReferences.NamespaceDefault.With(assemblyReferences: new List<Assembly>(allAssemblies)
            )
             , disabledDiagnostics: ImmutableArray.Create("CS1701", "CS1702", "CS7011", "CS8097"));
            _viewModel = new();
            this.DataContext = _viewModel;
            CommandBindings.Add(new CommandBinding(ButtonClickCommand, ButtonClickHandler));
        }

        private void CSharpScriptWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            //File.WriteAllText(Param.scriptFile, Editor.Text);
            //ProcessController.debugBuild = Convert.ToBoolean(_viewModel.RunTypeIndex);
            //resetRun();
        }


        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            File.WriteAllText(Param.scriptFile, Editor.Text);
            ProcessController.debugBuild = Convert.ToBoolean(_viewModel.RunTypeIndex);
            resetRun?.Invoke();
        }

        [MemberNotNull(nameof(allAssemblies))]
        private void CreateNewAssemably()
        {
            allAssemblies = new List<Assembly>
            {
                typeof(object).Assembly,
                typeof(System.Text.RegularExpressions.Regex).Assembly,
                typeof(Enumerable).Assembly,
                Assembly.Load("System.Runtime"),
                Assembly.Load("Tslib"),
                Assembly.Load("ParamLib"),
                Assembly.Load("Log"),
                Assembly.Load("System.Collections"),
                Assembly.Load("System.Net"),
                Assembly.Load("System.Text.Json"),
                Assembly.Load("mscorlib"),
                // 不包含 "D:\\ClassLibrary1.dll"
            };
        }

        private void Editor_OnLoaded(object sender, RoutedEventArgs e)
        {
            _ = Dispatcher.InvokeAsync(Editor.Focus, DispatcherPriority.Background);
        }

        private async void ButtonClickHandler(object sender, ExecutedRoutedEventArgs e)
        {
            switch (e.Parameter)
            {
                case "Immediate":
                    ImmediateClick();
                    break;
                case "AddOrDelete":
                    AddAssembly();
                    break;
                case "DeleteFromTool":
                    DeleteFromTool();
                    break;
                case "BulidOrDebug":
                    Bulid();
                    break;
                case "FormatDocument":
                    await FormatDocument();
                    break;
            }
        }

        private void DeleteFromTool()
        {
            if (MessageBox.Show("是否确定重置此脚本?", "", MessageBoxButton.YesNo).Equals(MessageBoxResult.Yes))
            {
                Editor.Text = File.ReadAllText(Param.scriptFileSrc);
                Window.GetWindow(this).Close();
            }
        }

        public async void AddAssembly()
        {
            CSharpScriptAssemablySetControl cSharpScriptAssemablySetControl = new(ProcessController.GetInstance().referenceAssembies);
            cSharpScriptAssemablySetControl.UpdateDoc += update;
            Window w = new();
            w.Width = 800;
            w.Height = 400;
            w.Title = ILSTheme.GetString("CSharpScriptAssemablyName");
            w.Content = cSharpScriptAssemablySetControl;
            w.Owner = Window.GetWindow(this);
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            w.ShowDialog();
        }

        private void update()
        {
            ProcessController.scriptCode = Editor.Text;
            CreateNewAssemably();
            Editor.Clear();
            for (int i = 0; i < Editor.TextArea.LeftMargins.Count; i++)
            {
                if (Editor.TextArea.LeftMargins[i] is MarkerMargin)
                    Editor.TextArea.LeftMargins.RemoveAt(i);
            }

            foreach (var assemblyPath in ProcessController.GetInstance().referenceAssembies)
            {
                allAssemblies.Add(Assembly.LoadFrom(assemblyPath));
            }

            _host = new CustomRoslynHost(additionalAssemblies: new[]
            {
                Assembly.Load("RoslynPad.Roslyn.Windows"),
                Assembly.Load("RoslynPad.Editor.Windows"),
            }, RoslynHostReferences.NamespaceDefault.With(assemblyReferences: new List<Assembly>(allAssemblies) { }
            ));
            var workingDirectory = Directory.GetCurrentDirectory();
            _documentId = Editor.Initialize(_host, new ClassificationHighlightColors(),
                workingDirectory, ProcessController.scriptCode);

            Task.Run(() =>
            {
                string filePath = Param.configPath + "\\ReferenceAssembies.txt";
                try
                {
                    File.WriteAllLines(filePath, ProcessController.GetInstance().referenceAssembies);
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                }
            });
        }

        private void Bulid()
        {
            List<Diagnostic>? resutList;

            //Tool.DebugMode = _viewModel.RunTypeIndex == 1;

            //Tool.Code = roslynPadControl.Text ?? "";
            //Tool.BulidScript(out resutList);

            //SetBuildResult(resutList);
            ProcessController.scriptCode = Editor.Text ?? "";
            CSharpScriptBuilder.BuildCSharpScript(ProcessController.scriptCode, ProcessController.GetInstance().referenceAssembies, out resutList, Convert.ToBoolean(_viewModel.RunTypeIndex),true);
            SetBuildResult(resutList);
        }

        private void SetBuildResult(List<Diagnostic>? resutList)
        {
            _viewModel.BuildResultList.Clear();

            int warningCount = 0;
            int errorCount = 0;

            if (resutList is null)
            {
                _viewModel.BuildResultList.Add(new() { Message = $"Compile complete - {errorCount} Errors, {warningCount} Warnings " });
                return;
            }

            foreach (var r in resutList)
            {
                string message = "";
                if (r.Severity == DiagnosticSeverity.Warning)
                {
                    warningCount++;
                    message = $"Warning - {r.GetMessage()}";
                }
                else if (Equals(r.Severity, DiagnosticSeverity.Error))
                {
                    errorCount++;
                    message = $"Error - {r.GetMessage()}";
                }
                else
                {
                    continue;
                }
                int leftParenIndex = r.ToString().IndexOf("(");
                int rightParenIndex = r.ToString().IndexOf(")");
                string location = r.ToString().Substring(leftParenIndex, rightParenIndex - leftParenIndex + 1);
                _viewModel.BuildResultList.Add(new() { Location = location, Message = message });
            }

            _viewModel.BuildResultList.Insert(0, new() { Message = $"Compile complete - {errorCount} Errors, {warningCount} Warnings " });
        }

        private void MainGrid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (MainToolBoxAutoHideFlag)
            {
                ImmediateWindow.Visibility = Visibility.Hidden;
            }
        }

        private void MainGridSplitter_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ImmediateWindowMainRow.Height = new GridLength(MainColumn.ActualHeight - MainTabControlRow.ActualHeight);
            }
        }

        private async Task FormatDocument()
        {
            var document = _host.GetDocument(_documentId);
            var formattedDocument = await Formatter.FormatAsync(document).ConfigureAwait(false);
            _host.UpdateDocument(formattedDocument);
        }

        private void ImmediateClick()
        {
            if (!MainToolBoxAutoHideFlag)
            {
                MainToolBoxRow.Height = new GridLength(ImmediateWindow.ActualHeight);
                ImmediateGridSplitterRow.Height = new GridLength(0);
                ImmediateWindow.Visibility = Visibility.Visible;
                ImmediateWindow.Focus();
            }
            else
            {
                if (ImmediateWindow.Visibility == Visibility.Visible)
                {
                    ImmediateWindow.Visibility = Visibility.Hidden;
                }
                else
                {
                    ImmediateWindow.Visibility = Visibility.Visible;
                    ImmediateGridSplitterRow.Height = new GridLength(3);
                    ImmediateWindow.Focus();
                }
            }
        }

        private void Immediate_Close_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ImmediateWindow.Visibility = Visibility.Hidden;
            if (!MainToolBoxAutoHideFlag)
            {
                MainToolBoxRow.Height = new GridLength(0);
                ImmediateGridSplitterRow.Height = new GridLength(3);
                MainGridSplitterRow.Height = new GridLength(0);
                ImmediateWindow.VerticalAlignment = VerticalAlignment.Bottom;
                Grid.SetRow(ImmediateWindow, 1);
                MainToolBoxAutoHideFlag = true;
            }
        }

        private void Immediate_AutoHide_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (MainToolBoxAutoHideFlag)
            {
                //合并
                MainToolBoxRow.Height = new GridLength(ImmediateWindow.ActualHeight);
                ImmediateWindow.VerticalAlignment = VerticalAlignment.Top;
                MainToolBoxAutoHideFlag = false;
                ImmediateGridSplitterRow.Height = new GridLength(0);
                MainGridSplitterRow.Height = new GridLength(3);

                Grid.SetRow(ImmediateWindow, 3);
            }
            else
            {
                //独立
                MainToolBoxRow.Height = new GridLength(0);
                MainToolBoxAutoHideFlag = true;
                ImmediateWindow.Visibility = Visibility.Hidden;
                ImmediateWindow.VerticalAlignment = VerticalAlignment.Bottom;
                ImmediateGridSplitterRow.Height = new GridLength(3);
                MainGridSplitterRow.Height = new GridLength(0);

                Grid.SetRow(ImmediateWindow, 1);
            }
        }

        private void CSharpScriptWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel.RunTypeIndex = Convert.ToInt32(ProcessController.debugBuild);
            ProcessController.GetInstance().StartOrStopTask = Task.Run(() =>
            {
                ProcessController.GetInstance().Stop();
                ProcessController.GetInstance().UnInitial();
            });
            Editor.Loaded -= CSharpScriptWindow_Loaded;

            if (!File.Exists(Param.scriptFile))
            {
                File.Copy(Param.scriptFileSrc, Param.scriptFile);
            }

            ProcessController.scriptCode = File.ReadAllText(Param.scriptFile);

            load();
        }

        protected virtual ImmutableArray<Assembly> CompositionAssemblies => ImmutableArray.Create(
        typeof(CSharpScriptWindow).Assembly);

        //HashSet<string> referenceAssemblies = new HashSet<string>() { "D:\\ClassLibrary1.dll", "C:\\Program Files\\dotnet\\shared\\Microsoft.NETCore.App\\6.0.21\\System.Net.Http.dll" };
        //HashSet<string> referenceAssemblies = new HashSet<string>() { };
        private void load()
        {
            Editor.Focus();

            var workingDirectory = Directory.GetCurrentDirectory();

            _documentId = Editor.Initialize(_host, new ClassificationHighlightColors(),
                workingDirectory, ProcessController.scriptCode);

            //viewModel.Initialize(documentId);
        }

        private class CustomRoslynHost : RoslynHost
        {
            private bool _addedAnalyzers;

            public CustomRoslynHost(IEnumerable<Assembly>? additionalAssemblies = null, RoslynHostReferences? references = null, ImmutableArray<string>? disabledDiagnostics = null) : base(additionalAssemblies, references, disabledDiagnostics)
            {
            }

            protected override ParseOptions CreateDefaultParseOptions()
            {
                return new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Parse, SourceCodeKind.Regular);
            }
        }
    }
}
