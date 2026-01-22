using Emgu.CV.Flann;
using ICSharpCode.AvalonEditExtend.Search;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static System.Windows.Forms.LinkLabel;

namespace IndustrialLocationSystem.LogManager
{
    /// <summary>
    /// LogManagerWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LogManagerWindow : Window
    {
        public bool IsCancel = true;

        private double tv_width = 0;

        private const int CtrlFKeyEventId = 9000;

        SearchResultBackgroundRenderer renderer;

        //[DllImport("user32.dll")]
        //public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        //[DllImport("user32.dll")]
        //public static extern bool UnregisterHotKey(IntPtr hWnd, int id);


        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            //var handle = new WindowInteropHelper(this).Handle;
            //var source = HwndSource.FromHwnd(handle);
            //source?.AddHook(HwndHook);

            //RegisterHotKey(handle, CtrlFKeyEventId, (uint)ModifierKeys.Control, (uint)KeyInterop.VirtualKeyFromKey(Key.F));
        }

        int rowIndex = 0;

        //private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        //{
        //    const int wmHotkey = 0x0312;

        //    switch (msg)
        //    {
        //        case wmHotkey:
        //            switch (wParam.ToInt32())
        //            {
        //                case CtrlFKeyEventId:

        //                    //groupSearch.Visibility = Visibility.Visible;

        //                break;
        //            }
        //            break;
        //    }

        //    return IntPtr.Zero;
        //}


        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            //var handle = new WindowInteropHelper(this).Handle;

            //UnregisterHotKey(handle, CtrlFKeyEventId);
        }


        public LogManagerWindow()
        {
            InitializeComponent();

            this.Loaded += LogManagerWindow_Loaded;

            var dataContext = App.Current.ServiceProvider.GetRequiredService<LogManagerViewModel>();

            dataContext.AvalonEdit = TextEditor;

            dataContext.TxtStatus = txtStatus;

            dataContext.searchResultBackgroundRenderer = renderer;

            dataContext.TxtSearch = txtSearchKey;

            dataContext.TxtLoading = txtLoading;

            DataContext = dataContext;
        }

        private void LogManagerWindow_Loaded(object sender, RoutedEventArgs e)
        {
            tv_width = treeview.ActualWidth;
        }

        public void Dispose()
        {
            IsCancel = false;
            this.Close();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (IsCancel == true)
            {
                this.Hide();
                e.Cancel = IsCancel;
            }
        }

        private void ToggleButton_Checked(object sender, RoutedEventArgs e)
        {
            DoubleAnimation animation = new DoubleAnimation();
            animation.From = treeview.ActualWidth;
            animation.To = 0;
            animation.Duration = TimeSpan.FromSeconds(0.5);

            Storyboard.SetTarget(animation, treeview);
            Storyboard.SetTargetProperty(animation, new PropertyPath(TreeView.WidthProperty));

            Storyboard storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            storyboard.Begin();
        }

        private void ToggleButton_Unchecked(object sender, RoutedEventArgs e)
        {
            DoubleAnimation animation = new DoubleAnimation();
            animation.From = 0;
            animation.To = tv_width;
            animation.Duration = TimeSpan.FromSeconds(0.5);

            Storyboard.SetTarget(animation, treeview);
            Storyboard.SetTargetProperty(animation, new PropertyPath(TreeView.WidthProperty));

            Storyboard storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            storyboard.Begin();
        }

        private void TextEditor_GotMouseCapture(object sender, MouseEventArgs e)
        {
            SetDocumentStatus();
        }

        private void TextEditor_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if(e.Key == Key.Down || e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up)
            {
                SetDocumentStatus();
            }
        }

        private void SetDocumentStatus()
        {
            var offset = TextEditor.CaretOffset;

            var line = TextEditor.Document.GetLineByOffset(offset);

            txtStatus.Text = $"第 {line.LineNumber} 行, 第 {offset - line.Offset} 列";
        }

        private void TextEditor_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down || e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up)
            {
                SetDocumentStatus();
            }
        }

        private void Image_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            txtSearchKey.Text = string.Empty;

            TextEditor.TextArea.TextView.BackgroundRenderers.Clear();

            (this.DataContext as LogManagerViewModel).TxtSearchVisibility = false;
        }

        private void txtSearchKey_TextChanged(object sender, TextChangedEventArgs e)
        {
            TextEditor.TextArea.TextView.BackgroundRenderers.Clear();
        }

        private void txtSearchKey_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if(e.Key == Key.Enter)
            {
                DoFind();
            }
        }

        private void DoFind()
        {
            TextEditor.TextArea.TextView.BackgroundRenderers.Clear();

            var searchKey = txtSearchKey.Text;

            renderer = new SearchResultBackgroundRenderer();

            renderer.CurrentResults.Clear();//清空已经搜索出的结果

            if (!string.IsNullOrEmpty(searchKey))
            {
                //文字的背景高亮
                TextEditor.TextArea.TextView.BackgroundRenderers.Clear();
                TextEditor.TextArea.TextView.BackgroundRenderers.Add(renderer);

                //搜索的管件方法
                ISearchStrategy strategy = SearchStrategyFactory.Create(searchKey, false, false, SearchMode.RegEx);
                var results = strategy.FindAll(TextEditor.Document, 0, TextEditor.Document.TextLength);

                foreach (SearchResult result in results)
                {
                    renderer.CurrentResults.Add(result);
                }
            }
        }

        private void btnFindNext_Click(object sender, RoutedEventArgs e)
        {
            if(!string.IsNullOrEmpty(txtSearchKey.Text))
            {
                if (renderer == null || renderer.CurrentResults.Count == 0)
                {
                    DoFind();
                }

                SearchResult result = renderer.CurrentResults.FindFirstSegmentWithStartAfter(TextEditor.TextArea.Caret.Offset + 1);
                if (result == null)
                    result = renderer.CurrentResults.FirstSegment;
                if (result != null)
                {
                    SelectResult(result);
                }
            }
        }

        private void SelectResult(SearchResult result)
        {
            TextEditor.TextArea.Caret.Offset = result.StartOffset;

            //TextEditor.CaretOffset = result.StartOffset;

            TextEditor.TextArea.Caret.BringCaretToView();

            var line = TextEditor.Document.GetLineByOffset(result.StartOffset);

            TextEditor.ScrollToLine(line.LineNumber);

            TextEditor.Select(result.StartOffset, txtSearchKey.Text.Length);

            TextEditor.TextArea.Caret.Offset = result.StartOffset;
        }

        private void btnFindPrev_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(txtSearchKey.Text))
            {
                if (renderer == null || renderer.CurrentResults.Count == 0)
                {
                    DoFind();
                }

                SearchResult result = renderer.CurrentResults.FindFirstSegmentWithStartAfter(TextEditor.TextArea.Caret.Offset);
                if (result != null)
                {
                    //result = renderer.CurrentResults.Where(x => x.StartOffset < result.StartOffset).LastOrDefault();

                    result = renderer.CurrentResults.GetPreviousSegment(result);
                }

                if (result == null)
                    result = renderer.CurrentResults.LastSegment;
                if (result != null)
                {
                    SelectResult(result);
                }
            }

            
        }

    }
}
