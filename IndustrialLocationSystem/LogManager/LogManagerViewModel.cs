using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ICSharpCode.AvalonEditExtend;
using ICSharpCode.AvalonEditExtend.Search;
using ICSharpCode.SharpZipLib.Zip;
using IndustrialLocationSystem.CSharpScript;
using IndustrialLocationSystem.Dialogs;
using IndustrialLocationSystem.LogManager.Utils;
using IndustrialLocationSystem.Model;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using NPOI.SS.Formula.Functions;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TsLib;
using MessageBox = System.Windows.MessageBox;

namespace IndustrialLocationSystem.LogManager
{
    public partial class LogManagerViewModel : ObservableObject
    {
        public string Title => "日志查看器";

        [ObservableProperty]
        private LogTreeNodeViewModel logRootViewModel;

        [ObservableProperty]
        private ObservableCollection<LogTabItemViewModel> logTabItemCollection;

        [ObservableProperty]
        private bool canEnabled;

        [ObservableProperty]
        private bool txtSearchVisibility;

        public ICommand CtrlFCommand { get; }

        public List<LogTreeNodeViewModel> SelectItem { get; set; } = new List<LogTreeNodeViewModel>();

        public TextEditor AvalonEdit { get; set; }

        public TextBlock TxtLoading { get; set; }

        public TextBlock TxtStatus { get; set; }

        public System.Windows.Controls.TextBox TxtSearch { get; set; }

        public SearchResultBackgroundRenderer searchResultBackgroundRenderer { get; set; }

        public LogManagerViewModel()
        {
            logTabItemCollection = new ObservableCollection<LogTabItemViewModel>();

            CtrlFCommand = new RelayCommand<object>((_) => { TxtSearchVisibility = true; });

            InitData();

            GetFileCommand.Execute(null);

        }

        private void InitData()
        {
            LogTabItemCollection = new ObservableCollection<LogTabItemViewModel>()
            {
                new LogTabItemViewModel() { Header = "UILogs", IsChecked = true },
                new LogTabItemViewModel() { Header = "HAlLog" },
                new LogTabItemViewModel() { Header = "GunLog" }
            };
        }

        [RelayCommand]
        public void Pack(object arg)
        {
            var LogList = GetCheckedLogList(LogRootViewModel);

            if (LogList.Count > 0)
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog();

                saveFileDialog.Filter = "压缩文件|*.zip";

                if (saveFileDialog.ShowDialog() == true)
                {
                    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                    var selectPath = saveFileDialog.FileName;

                    
                    CompressLogsAsync(LogList.Select(t => t.Path).ToList(), Param.logPath, selectPath);
                }
            }
            else
            {
                MessageBox.Show("请先勾选要打包的日志");
            }
        }

        public async Task CompressLogsAsync(List<string> filePaths, string basePath, string outputZipPath)
        {
            var cts = new CancellationTokenSource();
            var progressDialog = new LogManagerProgressDialog(cts);

            
            var progress = new Progress<double>(value =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    progressDialog.UpdateProgress(value);
                });
            });

            var compressionTask = Task.Run(async () =>
            {
                try
                {
                    return await GZipHelper.ZipFilesWithDirectoryAsync(filePaths, basePath, outputZipPath, progress, cts.Token);
                }
                catch (OperationCanceledException)
                {
                    return new { result = false, msg = "操作已取消" };
                }
            });
            Task.Run(() =>
            {
                Application.Current.Dispatcher.Invoke(() => { progressDialog.ShowDialog(); });
            });
            
            var result = await compressionTask;
            
            progressDialog.Close();

            LogHelper.Event_LogShow(result.result);

            if (result.result)
            {
                MessageBox.Show("压缩成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("压缩失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<LogTreeNodeViewModel> GetCheckedLogList(LogTreeNodeViewModel node)
        {
            List<LogTreeNodeViewModel> list = new List<LogTreeNodeViewModel>();

            foreach (var item in node.Children)
            {
                if (item.LogTreeLevel == LogTreeLevel.Folder)
                {
                    list.AddRange(GetCheckedLogList(item));
                }
                else
                {
                    if (item.IsChecked)
                    {
                        list.Add(item);
                    }
                }
            }

            return list;
        }

        [RelayCommand]
        public void Refresh(object arg)
        {
            if (LogTabItemCollection.Count > 0)
            {
                var selectItem = LogTabItemCollection.Where(x => x.IsChecked == true).FirstOrDefault();

                if (selectItem != null)
                {
                    GetFile();
                    string currentDate = DateTime.Now.ToString("yyyy-MM-dd");
                    string month = DateTime.Now.ToString("yyyy-MM");
                    string filePath = System.IO.Path.Combine(@"D:\Log_File\UILogs", month, $"{currentDate}.log");
                    LoadLogInfo(filePath);
                }
            }
        }



        /// <summary>
        /// 多选框勾选
        /// </summary>
        /// <param name="node"></param>
        [RelayCommand]
        public void ClickChecked(object node)
        {
            var treeNode = node as LogTreeNodeViewModel;

            if (treeNode != null && treeNode.Children.Count > 0)
            {
                foreach (var childrenNode in treeNode.Children)
                {
                    childrenNode.IsChecked = treeNode.IsChecked;
                    ClickChecked(childrenNode);
                }
            }
        }
        /// <summary>
        /// 定位到选项卡
        /// </summary>
        /// <param name="arg"></param>
        [RelayCommand]
        public void TabChecked(object arg)
        {
            var tabItem = arg as LogTabItemViewModel;

            if (tabItem != null)
            {

                foreach (var item in LogTabItemCollection)
                {
                    item.IsChecked = item == tabItem ? true : false;
                }

                var node = FindFile(tabItem.Path, LogRootViewModel);
                if (node != null)
                {
                    node.IsSelected = false;
                    node.IsSelected = true;
                    return;
                }

                else
                {
                    App.Current.Dispatcher.InvokeAsync(() =>
                    {

                        AvalonEdit.Text = "";

                        AvalonEdit.ScrollTo(0, 0);

                        AvalonEdit.Visibility = Visibility.Visible;

                        TxtLoading.Visibility = Visibility.Collapsed;

                        //CloseWindowSafe(loadingWindow);

                        CanEnabled = true;

                        searchResultBackgroundRenderer = new SearchResultBackgroundRenderer();


                        searchResultBackgroundRenderer.CurrentResults.Clear();//清空已经搜索出的结果

                        TxtSearch.Text = string.Empty;

                        AvalonEdit.TextArea.TextView.BackgroundRenderers.Clear();
                    });
                }
            }
        }

        /// <summary>
        /// 左边树节点选中
        /// </summary>
        /// <param name="node"></param>
        [RelayCommand]
        public async Task SelectedItemChanged(object node)
        {
            if (CanEnabled)
            {
                await Task.Run(() =>
                {
                    var selectNode = node as LogTreeNodeViewModel;

                    if (selectNode != null && selectNode.LogTreeLevel == LogTreeLevel.LogFile)
                    {

                        var folder = FindParent(selectNode);

                        var tabItem = logTabItemCollection.Where(x => x.Header == folder).FirstOrDefault();

                        if (tabItem != null)
                        {
                            foreach (var item in LogTabItemCollection)
                            {
                                item.IsChecked = item == tabItem ? true : false;
                            }

                            if (tabItem.Path != selectNode.Path)
                            {
                                tabItem.Path = selectNode.Path;

                                //tabItem.Content = await LoadLogInfo(selectNode.Path);
                            }

                            var selectItem = LogTabItemCollection.Where(x => x.IsChecked == true).FirstOrDefault();

                            if (selectItem != null)
                            {
                                LoadLogInfo(selectItem.Path);
                            }
                        }
                    }
                });
            }
        }

        /// <summary>
        /// 取日志目录下的文件结构
        /// </summary>
        /// <param name="parent"></param>
        [RelayCommand]
        public void GetFile(object parent = null)
        {
            LogRootViewModel = new LogTreeNodeViewModel();
            LogRootViewModel.Path = Param.logPath;
            LogRootViewModel.Name = Param.logPath;

            string directoryPath = $"{Param.logPath}\\GunLog";
            string filePath = $"{Param.logPath}\\GunLog\\Packet-{DateTime.Now.ToLongDateString()}-Gun-0.txt";
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
            if (!File.Exists(filePath))
            {
                File.Create(filePath);
            }
            string folderPath = $"{Param.logPath}\\UILogs";
            if (Directory.Exists(folderPath))
            {
                bool hasFiles = Directory.GetFiles(folderPath).Length > 0;
                bool hasDirectories = Directory.GetDirectories(folderPath).Length > 0;

                if (hasFiles || hasDirectories)
                {
                    GetFile("UILogs");
                }
            }
            folderPath = $"{Param.logPath}\\HAlLog";
            if (Directory.Exists(folderPath))
            {
                bool hasFiles = Directory.GetFiles(folderPath).Length > 0;
                bool hasDirectories = Directory.GetDirectories(folderPath).Length > 0;

                if (hasFiles || hasDirectories)
                {
                    GetFile("HAlLog");
                }
            }
            GetFile("GunLog");

            InitOpenLog();
        }

        private void GetFile(string folder)
        {
            LogTreeNodeViewModel vm = new LogTreeNodeViewModel()
            {
                LogTreeLevel = LogTreeLevel.Folder,
                ImgPath = App.Current.Resources["FolderOpenImage"] as DrawingImage,
                Path = $"{LogRootViewModel.Path}\\{folder}",
                Name = folder,
                IsExpanded = true
            };
            var result = LoadData(vm);
            if (folder == "GunLog")
            {
                result.Children = new(result.Children.OrderBy(x =>
                {
                    var date = Regex.Match(x.Path, @"(\d+)年(\d+)月(\d+)日");
                    if (!date.Success)
                        return 0L;
                    return DateTime.Parse(date.Groups[0].Value).Ticks;
                }));
            }
            else if (folder == "HAlLog")
            {
                var children =
                    from child in result.Children
                    where Path.GetExtension(child.Path) == ".log"
                    let fn = Path.GetFileNameWithoutExtension(child.Path)
                    orderby fn[..3], fn[4..12], fn.Length == 12 ? 0 : int.Parse(fn[13..])
                    select child;
                result.Children = new(children);
            }
            LogRootViewModel.Children.Add(result);
        }

        /// <summary>
        /// 读取日志文件，压缩字符成GZIP格式后再解压
        /// </summary>
        /// <returns></returns>
        public async void LoadLogInfo(string contentPath)
        {
            await App.Current.Dispatcher.InvokeAsync(() =>
            {
                AvalonEdit.Visibility = Visibility.Collapsed;

                TxtLoading.Visibility = Visibility.Visible;

                CanEnabled = false;

                TxtStatus.Text = string.Empty;

                //NewWindowHandler();
            });

            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.DoWork += async (o, s) =>
            {
                if (File.Exists(contentPath))
                {
                    FileStream fs = File.Open(contentPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

                    byte[] bytes = new byte[fs.Length];

                    fs.Read(bytes, 0, bytes.Length);

                    fs.Close();

                    var ext = System.IO.Path.GetExtension(contentPath).ToLower();

                    Encoding encoding = Encoding.UTF8;

                    if (contentPath.IndexOf(Param.logPath + "\\HAlLog") != -1)
                    {
                        encoding = Encoding.ASCII;
                    }

                    var strCon = encoding.GetString(bytes);

                    await App.Current.Dispatcher.InvokeAsync(() =>
                    {
                        //Console.WriteLine("开始渲染日志文本...");

                        Stopwatch stopwatch = new Stopwatch();

                        stopwatch.Start();

                        AvalonEdit.Text = strCon;

                        AvalonEdit.ScrollTo(0, 0);

                        AvalonEdit.Visibility = Visibility.Visible;

                        TxtLoading.Visibility = Visibility.Collapsed;

                        //CloseWindowSafe(loadingWindow);

                        CanEnabled = true;

                        searchResultBackgroundRenderer = new SearchResultBackgroundRenderer();


                        searchResultBackgroundRenderer.CurrentResults.Clear();//清空已经搜索出的结果

                        TxtSearch.Text = string.Empty;

                        AvalonEdit.TextArea.TextView.BackgroundRenderers.Clear();

                        stopwatch.Stop();

                        //Console.WriteLine("渲染结束");

                        //Console.WriteLine($"用时{stopwatch.Elapsed.TotalMilliseconds}");
                    });
                }
                else
                {
                    await App.Current.Dispatcher.InvokeAsync(() =>
                    {
                        //Console.WriteLine("开始渲染日志文本...");

                        Stopwatch stopwatch = new Stopwatch();

                        stopwatch.Start();

                        AvalonEdit.Text = "";

                        AvalonEdit.ScrollTo(0, 0);

                        AvalonEdit.Visibility = Visibility.Visible;

                        TxtLoading.Visibility = Visibility.Collapsed;

                        //CloseWindowSafe(loadingWindow);

                        CanEnabled = true;

                        searchResultBackgroundRenderer = new SearchResultBackgroundRenderer();


                        searchResultBackgroundRenderer.CurrentResults.Clear();//清空已经搜索出的结果

                        TxtSearch.Text = string.Empty;

                        AvalonEdit.TextArea.TextView.BackgroundRenderers.Clear();

                        stopwatch.Stop();

                        //Console.WriteLine("渲染结束");

                        //Console.WriteLine($"用时{stopwatch.Elapsed.TotalMilliseconds}");
                    });
                }
            };

            worker.RunWorkerAsync();
        }


        //递归获取文件夹及其子目录下的文件
        public LogTreeNodeViewModel LoadData(LogTreeNodeViewModel parent)
        {

            DirectoryInfo directoryInfo = new DirectoryInfo(parent.Path);
            var ds = directoryInfo.GetDirectories();

            foreach (var d in ds)
            {
                LogTreeNodeViewModel sub = new LogTreeNodeViewModel() { Path = d.FullName, Name = d.Name };

                if (d.Exists)
                {
                    sub.ImgPath = App.Current.Resources["FolderOpenImage"] as DrawingImage;
                    sub.LogTreeLevel = LogTreeLevel.Folder;
                    sub.IsExpanded = true;
                    sub.Parent = parent;
                }

                var result = LoadData(sub);

                parent.Children.Add(result);
            }

            var fs = directoryInfo.GetFiles();
            foreach (var fileInfo in fs)
            {
                LogTreeNodeViewModel file = new LogTreeNodeViewModel()
                {
                    Path = fileInfo.FullName,
                    Name = fileInfo.Name,
                    Parent = parent
                };

                // 默认打开HAlLog GunLog UILogs目录下最近的日志文件
                var ext = fileInfo.Extension;
                if (ext.Equals(".log", StringComparison.OrdinalIgnoreCase) || ext.Equals(".txt", StringComparison.OrdinalIgnoreCase))
                {
                    file.ImgPath = App.Current.Resources["LogFileImage"] as DrawingImage;
                    file.LogTreeLevel = LogTreeLevel.LogFile;
                }
                else
                {
                    continue;
                }

                parent.Children.Add(file);
            }

            if (parent.Path.Contains("UILogs"))
            {
                parent.Children = new(parent.Children.OrderBy(x => x.Path, new UILogComparer()));
            }

            return parent;
        }

        /// <summary>
        /// 默认打开最近的日志文件
        /// </summary>
        private async void InitOpenLog()
        {
            try
            {
                if (LogRootViewModel.Children != null)
                {
                    var folderList = LogRootViewModel.Children.ToList();

                    foreach (var folder in folderList)
                    {
                        await FindAndOpenNearLog(folder);
                    }

                    var firstTabItem = LogTabItemCollection.FirstOrDefault();

                    if (firstTabItem != null)
                    {
                        TabCheckedCommand.Execute(firstTabItem);
                    }
                }
            }
            catch
            {

            }

        }
        /// <summary>
        /// 递归找到并打开最近目录下最近的日志文件
        /// </summary>
        private async Task FindAndOpenNearLog(LogTreeNodeViewModel node)
        {
            var item = node.Children.LastOrDefault();

            if (item != null)
            {
                if (item.LogTreeLevel == LogTreeLevel.Folder)
                {
                    await FindAndOpenNearLog(item);
                }
                else
                {

                    string folder = FindParent(item);

                    LogTabItemViewModel tabItemViewModel = LogTabItemCollection.Where(x => x.Header == folder).FirstOrDefault();

                    if (tabItemViewModel != null)
                    {
                        tabItemViewModel.Path = item.Path;

                        //tabItemViewModel.Content = await LoadLogInfo(item.Path);
                    }
                }
            }
        }

        private string FindParent(LogTreeNodeViewModel node)
        {
            if (node.Parent != null)
            {
                return FindParent(node.Parent);
            }
            else
            {
                return node.Name;
            }
        }

        private LogTreeNodeViewModel FindFile(string path, LogTreeNodeViewModel node)
        {
            foreach (var item in node.Children)
            {
                if (item.LogTreeLevel == LogTreeLevel.Folder)
                {
                    var file = FindFile(path, item);

                    if (file != null)
                    {
                        return file;
                    }
                }
                else
                {
                    if (item.Path == path)
                    {
                        return item;
                    }
                }
            }

            return null;
        }
    }

    sealed class UILogComparer : IComparer<string?>
    {
        public int Compare(string? left, string? right)
        {
            if (left == null || right == null)
                return 0;

            /* UILogs 文件夹中可能存在多种情况：
             * 1. CommLogs 文件夹
             * 2. comm_2024-09-03.log - CommLogs 文件夹下的日志文件
             * 2. 2024-09-01.log    - 传统的只包含日期的日志文件
             * 3. 2024-09-01.1.log  - 包含日期和序号的日志文件
             * 4. 2024-09-01.10.log - 包含日期和序号的日志文件，需要确保它排在 .2.log 之后
             */

            var isLeftFolder = IsFolder(left);
            var isRightFolder = IsFolder(right);

            if (isLeftFolder && !isRightFolder) return -1;
            if (!isLeftFolder && isRightFolder) return 1;

            if (isLeftFolder && isRightFolder)
                return string.Compare(left, right);

            if (left.Contains("CommLogs") && right.Contains("CommLogs"))
                return string.Compare(left, right);

            var leftMatch = re.Match(left);
            var rightMatch = re.Match(right);

            if (!leftMatch.Success || !rightMatch.Success)
                return string.Compare(left, right);

            var dateComparison = string.Compare(leftMatch.Groups[1].Value, rightMatch.Groups[1].Value);
            if (dateComparison != 0)
                return dateComparison;

            var leftIndex = leftMatch.Groups[2].Value;
            var rightIndex = rightMatch.Groups[2].Value;

            if (string.IsNullOrEmpty(leftIndex) && string.IsNullOrEmpty(rightIndex))
                return 0;

            if (string.IsNullOrEmpty(leftIndex))
                return -1;

            if (string.IsNullOrEmpty(rightIndex))
                return 1;

            return int.Parse(leftIndex[1..]) < int.Parse(rightIndex[1..]) ? -1 : 1;
        }

        private readonly Regex re = new Regex(@"(\d{4}-\d{2}-\d{2})(\.\d+)?\.log$");

        static bool IsFolder(string path)
        {
            return Directory.Exists(path);
        }
    }
}
