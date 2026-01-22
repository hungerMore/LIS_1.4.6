using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using NPOI.HSSF.UserModel;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TsLib;
using TsLib.DB;
using TsLib.DB.Sqlite.Entitys;

namespace IndustrialLocationSystem.DataQuery
{
    public partial class DataQueryViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        public string Title => "拧紧结果查询";

        [ObservableProperty]
        private ObservableCollection<Table_Info> infos;

        [ObservableProperty]
        private string queryProjectID;

        [ObservableProperty]
        private DateTime? queryTime;

        public DataGrid dataGrid { get; set; }

        private DBClient dbClient;

        public DataQueryViewModel()
        {
            dbClient = DBClient.GetInstance();

            //Search();
        }

        [RelayCommand]
        public void Search(object? sender = null)
        {
            var list = dbClient?.client?.Queryable<Table_Info>().ToList();

            if (list != null)
            {
                if (QueryTime != null)
                {
                    list = list.Where(x => x.Time.Year == QueryTime?.Year &&
                                            x.Time.Month == QueryTime?.Month &&
                                            x.Time.Day == QueryTime?.Day).ToList();
                }
                if (!string.IsNullOrEmpty(QueryProjectID))
                {
                    list = list.Where(x => x.ProjectID.Trim() == QueryProjectID).ToList();
                }

                list = list.OrderByDescending(t => t.Time).ToList();

                Infos = new ObservableCollection<Table_Info>(list);
            }
        }

        [RelayCommand]
        public void Export(object sender)
        {
            List<string> listheader = new List<string>();
            if (Infos.Count == 0)
            {
                MessageBox.Show("数据为空");
                return;
            }
            foreach (var column in this.dataGrid.Columns)
            {
                string columnHeader = column.Header.ToString();
                listheader.Add(columnHeader);
            }
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "XLS files (*.xls)|*.xls";

            if ((bool)saveFileDialog.ShowDialog())
            {
                string name = saveFileDialog.FileName;
                ExportToExcel<Table_Info>(Infos, name, listheader);


            }
        }

        static void ExportToExcel<T>(ObservableCollection<Table_Info> list, string filePath, List<string> listheader)
        {
            // 创建一个新的Excel工作簿
            IWorkbook workbook = new HSSFWorkbook();

            // 创建一个工作表
            ISheet sheet = workbook.CreateSheet("Sheet1");

            // 表头行
            IRow headerRow = sheet.CreateRow(0);

            // 获取对象的属性
            var properties = typeof(T).GetProperties();

            // 写入表头
            for (int i = 0; i < listheader.Count(); i++)
            {
                ICell headerCell = headerRow.CreateCell(i);
                headerCell.SetCellValue(listheader[i]);
            }

            // 写入数据行
            int rowIndex = 1;
            foreach (var item in list)
            {
                IRow dataRow = sheet.CreateRow(rowIndex);

                ICell cell = dataRow.CreateCell(0);
                cell.SetCellValue(item.Time.ToString("yyyy-MM-dd HH:mm:ss"));

                cell = dataRow.CreateCell(1);
                cell.SetCellValue(item.ProjectID.ToString());

                cell = dataRow.CreateCell(2);
                cell.SetCellValue(item.Project.ToString());

                cell = dataRow.CreateCell(3);
                cell.SetCellValue(item.Toruqe.ToString());

                cell = dataRow.CreateCell(4);
                cell.SetCellValue(item.Angle.ToString());

                cell = dataRow.CreateCell(5);
                cell.SetCellValue(item.X.ToString());

                cell = dataRow.CreateCell(6);
                cell.SetCellValue(item.Y.ToString());

                cell = dataRow.CreateCell(7);
                cell.SetCellValue(item.Z.ToString());

                cell = dataRow.CreateCell(8);
                cell.SetCellValue(item.Result.ToString());

                cell = dataRow.CreateCell(9);
                cell.SetCellValue(item.Name.ToString());

                cell = dataRow.CreateCell(10);
                cell.SetCellValue(item.Role.ToString());

                cell = dataRow.CreateCell(11);
                cell.SetCellValue(item.GunID.ToString());

                cell = dataRow.CreateCell(12);
                cell.SetCellValue(item.Type.ToString());
                rowIndex++;
            }

            // 将Excel文件保存到磁盘
            using (FileStream fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                workbook.Write(fileStream);
            }

            LogHelper.Event_LogShow("生成xls成功！");
        }

        [RelayCommand]
        public void ShowImage(object time)
        {
            if (time is DateTime)
            {
                DateTime dateTime = (DateTime)time;
                //MessageBox.Show(dateTime.ToString("yyyy-MM-dd HH:mm:ss:fff"));
               string path=  $"{Param.logPath}\\Images\\{dateTime.ToString("yyyy-MM")}\\{dateTime.ToString("yyyy-MM-dd")}\\{dateTime.ToString("HH-mm-ss-fff")}_0.jpg";
                if (File.Exists(path))
                {
                    // 使用explorer.exe打开文件所在的文件夹并选中该文件
                    Process.Start("explorer.exe", $"/select,\"{path}\"");
                }
                else
                {
                    MessageBox.Show("图片不存在");
                }
            }
            
        }
    }
}
