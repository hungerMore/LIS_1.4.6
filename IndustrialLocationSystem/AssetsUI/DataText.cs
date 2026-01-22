using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace IndustrialLocationSystem.AssetsUI
{
    public class DataText
    {
        private FileStream fileStream;
        private StreamReader streamReader;
        private StreamWriter streamWriter = null;
        private string dataTextPath = "C:\\Threetone\\Data.txt";
        public List<string> dataTexts = new List<string>();

        public bool SetDataText() 
        {
            if (!File.Exists(dataTextPath))
            {
                System.IO.DirectoryInfo di = new System.IO.DirectoryInfo(@"C:\Threetone");
                di.Create();
                // 创建文本内容
                fileStream = new FileStream(dataTextPath, FileMode.Append);
                streamWriter = new StreamWriter(fileStream);
                streamWriter.Close();
                return true;
            }
            else
            {
                // 获取文本内容
                streamReader = new StreamReader(dataTextPath, Encoding.UTF8);
                String line;
                int i = 0;
                while ((line = streamReader.ReadLine()) != null)
                {
                    dataTexts.Add(line);
                }
                streamReader.Dispose();
                streamReader.Close();
                return false;
            }
        }

        /// <summary>
        /// 写入文本数据（如果本文数据大于11计数时，则不写入计数；小于11计数时，则计入）
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public bool WriteText(string str) 
        {
            List<string[]> strings1 = new List<string[]>();
            string[] strings2 = str.Split(",");

            if(dataTexts.Count > 3)
            {
                for (int i = 0; i < dataTexts.Count; i++)
                {
                    strings1.Add(dataTexts[i].Split(','));
                }

                for (int i = 3; dataTexts[i-1] != str; i++)
                {
                    if (strings1[i][0] == strings2[0] && strings1[i][1] == strings2[1])
                    {
                        // 删除文本内容
                        string delete = File.ReadAllText(dataTextPath);
                        delete = delete.Replace(dataTexts[i] + "\r\n", string.Empty);
                        File.WriteAllText(dataTextPath, delete);
                    }
                    if (i > dataTexts.Count - 2)
                        break;
                }
            }
            if (dataTexts.Count - 1 < 12) 
            {
                // 添加文本内容
                streamWriter = File.AppendText(dataTextPath);
                streamWriter.WriteLine(str);
                streamWriter.Close();
                return true;
            }
            if (dataTexts.Count - 1 == 12) 
            {
                // 删除文本内容
                string delete = File.ReadAllText(dataTextPath);
                delete = delete.Replace(dataTexts[2] + "\r\n", string.Empty);
                File.WriteAllText(dataTextPath, delete);
                // 添加文本内容
                streamWriter = File.AppendText(dataTextPath);
                streamWriter.WriteLine(str);
                streamWriter.Close();
                return true;
            }
            return false;
        }

        /// <summary>
        /// 替换文本内容
        /// </summary>
        /// <returns></returns>
        public bool AltText(string str, int i) 
        {
            if (dataTexts.Count < 2) 
            {
                // 添加文本内容
                streamWriter = File.AppendText(dataTextPath);
                streamWriter.WriteLine(str);
                streamWriter.Close();
                return true;
            }
            if (dataTexts.Count > 2) 
            {
                // 替换文本
                string alt = File.ReadAllText(dataTextPath);
                alt = Regex.Replace(alt, dataTexts[i], str);   //将文件内所有的"PLC"替换为"str"
                File.WriteAllText(dataTextPath, alt);
                return true;
            }
            return false;
        }
    }
}
