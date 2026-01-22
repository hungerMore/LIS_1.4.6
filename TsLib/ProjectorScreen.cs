using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Emgu.CV;
using Emgu.CV.Structure;
using System.Drawing;

namespace TsLib
{
    public class ProjectorScreen
    {
        int pre_Num = 0;
        int Width = 0;
        int Height = 0;
        List<Point> ListP = new List<Point>();

        public ProjectorScreen(int W, int H)
        {
            Height = H;
            Width = W;
            Thread th = new Thread(UpdateShow);
            th.Start();
        }

        static string configFilePath = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + "\\TightSystem";
        string path = configFilePath + "\\Screen\\";
        List<string> list_name = new List<string>();

        private void UpdateShow()
        {
            while (true)
            {
                try
                {
                    DirectoryInfo folder = new DirectoryInfo(path);
                    list_name.Clear();
                    foreach (FileInfo nextFile in folder.GetFiles("*.txt"))
                    {
                        //string num = nextFile.Name.Substring(0, nextFile.Name.Length - 4);
                        list_name.Add(nextFile.Name);
                    }
                    if (pre_Num != list_name.Count && list_name.Count > 0)
                    {
                        pre_Num = list_name.Count;
                        List<string> list = Read_Txt(path + "\\" + list_name[pre_Num - 1]);
                        LogHelper.Event_LogShow("  读取坐标数据文件：" + list_name[pre_Num - 1]);

                        string[] str_List = list[0].Split('_');
                        for (int i = 0; i < str_List.Length; i++)
                        {
                            string[] str_Point = str_List[0].Split(',');
                            Point p = new Point();
                            p.X = Convert.ToInt32(str_Point[0]);
                            p.Y = Convert.ToInt32(str_Point[1]);
                            LogHelper.Event_LogShow("  读取坐标X：" + p.X.ToString() + " Y:" + p.Y.ToString());
                            ListP.Add(p);
                        }
                        Image<Bgr, byte> temp = DrawImg();
                    }
                    else
                    {
                        Thread.Sleep(10);
                    }
                }
                catch (Exception ex)
                {
                    ex.ToString();
                }
            }
        }

        private Image<Bgr, byte> DrawImg()
        {
            Image<Bgr, byte> temp = new Image<Bgr, byte>(Width, Height, new Bgr(0, 0, 0));
            if (ListP.Count > 0)
            {
                for (int i = 0; i < ListP.Count; i++)
                {
                    CircleF C_Center = new CircleF(ListP[i], 20);
                    temp.Draw(C_Center, new Bgr(Color.Green), 20);
                    LogHelper.Event_LogShow("  画对应坐标图像，坐标X：" + ListP[i].X.ToString() + " Y:" + ListP[i].Y.ToString());
                }
            }
            return temp;
        }

        public List<string> Read_Txt(string path)
        {
            List<string> str_List = new List<string>();
            using (StreamReader sr = new StreamReader(path, Encoding.Default))
            {
                string line = null;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line != "")
                        str_List.Add(line.Trim());
                }
            }
            return str_List;
        }

        public bool CreateLogFile(string filePath)
        {
            if (!Directory.Exists(filePath))
            {
                try
                {
                    Directory.CreateDirectory(filePath);
                    return true;
                }
                catch (Exception ex)
                {
                    ex.ToString();
                    return false;
                }
            }
            return true;
        }
    }
}
