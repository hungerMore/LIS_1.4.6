using ParamLib;
using System.Xml.Linq;

namespace TsLib
{
    /// <summary>
    /// 预拧紧设置
    /// </summary>
    public class PreTightSet
    {
        public string Str_Project { get; set; }
        public int gunID { get; set; }
        public int i_SumNum { get; set; }
        public string str_Model { get; set; }
        public string str_Type { get; set; }
        public List<int> list_num { get; set; }
        public List<int> last_list_num { get; set; }
        public double Min_Torque { get; set; }
        public double Max_Torque { get; set; }
        public double Min_Angle { get; set; }
        public double Max_Angle { get; set; }
        public int i_MaxNum { get; set; }
        public XMLInfo TechInfo { get; set; }
        public int Num { get; set; }

        public string XmlPath;

        public bool b_Change;

        public PreTightSet()
        {
            TechInfo = new XMLInfo();
            list_num = new List<int>();
        }

        public PreTightSet(string Str_Project, XMLInfo teachInfo, int num)
        {
            try
            {
                XmlPath = Path.Combine(Param.configPath, "Vision_Configs", Str_Project, Str_Project + ".xml");

                b_Change = false;

                this.TechInfo = teachInfo;

                Min_Angle = (int)TechInfo.Info_Work[0].MinAngle;//最小角度
                Max_Angle = (int)TechInfo.Info_Work[0].MaxAngle;//最大角度
                Min_Torque = (int)TechInfo.Info_Work[0].MinToruqe;//最小扭矩
                Max_Torque = (int)TechInfo.Info_Work[0].MaxToruqe;//最大扭矩
                i_SumNum = TechInfo.Pre_SumNum;
                this.Num = num;

                i_MaxNum = i_SumNum > Num ? i_SumNum : Num;

                str_Type = TechInfo.Info_Work[0].screw.ToString();
                str_Model = TechInfo.Info_Work[0].p_set.ToString();

                list_num = new List<int>();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        /// <summary>
        /// 读取配置
        /// </summary>
        public bool Load()
        {
            bool res = true;

            try
            {
                var doc = XDocument.Load(XmlPath);
                var root = doc.Root!;

                var gun = root.Elements("Gun").FirstOrDefault(x => x.Attribute("ID").Value == gunID.ToString());
                if (gun == null)
                    throw new Exception($"找不到 ID 为 {gunID} 的枪");

                var preWork = gun.Elements("Tech").FirstOrDefault(x => x.Attribute("Type").Value == "Pre-Work");
                if (preWork == null)
                    throw new Exception("找不到 Pre-Work 节点");

                var sum = preWork.Element("Sum");
                if (sum == null)
                    throw new Exception("找不到 Sum 节点");

                i_SumNum = int.Parse(sum.Attribute("Num")!.Value);

                list_num.Clear();

                foreach (var no in preWork.Elements("NO."))
                {
                    list_num.Add(int.Parse(no.Element("Sequence")!.Value));
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
            return res;
        }

        /// <summary>
        /// 保存设置
        /// </summary>
        public bool Save()
        {
            bool res = true;

            try
            {
                var doc = XDocument.Load(XmlPath);
                var root = doc.Root!;

                // 这里不做 XML 的格式检查，假定文档中所有节点都包含格式正确的各种属性和子节点
                var gun = root.Elements("Gun").FirstOrDefault(x => x.Attribute("ID").Value == gunID.ToString());
                if (gun == null)
                {
                    gun = new XElement("Gun", new XAttribute("ID", gunID));
                    root.Add(gun);
                }
                var preWork = gun.Elements("Tech").FirstOrDefault(x => x.Attribute("Type").Value == "Pre-Work");
                if (preWork == null)
                {
                    preWork = new XElement("Tech", new XAttribute("Type", "Pre-Work"));
                    gun.Add(preWork);
                }
                else
                {
                    preWork.Elements("NO.").Remove();
                }

                var sum = preWork.Element("Sum");
                if (sum == null)
                {
                    sum = new XElement("Sum", new XAttribute("Num", i_SumNum));
                    preWork.Add(sum);
                }
                else
                {
                    sum.Attribute("Num")!.Value = i_SumNum.ToString();
                }

                for (int i = 0; i < list_num.Count; i++)
                {
                    var no = new XElement("NO.", new XAttribute("ID", i + 1));
                    no.Add(new XElement("P-Set", str_Model));
                    no.Add(new XElement("Screw", str_Type));
                    no.Add(new XElement("Type", "1"));
                    no.Add(new XElement("MinToruqe", Min_Torque));
                    no.Add(new XElement("MaxToruqe", Max_Torque));
                    no.Add(new XElement("MinAngle", Min_Angle));
                    no.Add(new XElement("MaxAngle", Max_Angle));
                    no.Add(new XElement("Calib_ID", TechInfo.Info_Work[list_num[i] - 1].Calib_ID));
                    no.Add(new XElement("Cam_ID", TechInfo.Info_Work[list_num[i] - 1].camID));
                    no.Add(new XElement("X", TechInfo.Info_Work[list_num[i] - 1].X.ToString("0.00")));
                    no.Add(new XElement("Y", TechInfo.Info_Work[list_num[i] - 1].Y.ToString("0.00")));
                    no.Add(new XElement("Z", TechInfo.Info_Work[list_num[i] - 1].Z.ToString("0.00")));
                    no.Add(new XElement("CamX", TechInfo.Info_Work[list_num[i] - 1].CamX.ToString("0.00")));
                    no.Add(new XElement("CamY", TechInfo.Info_Work[list_num[i] - 1].CamY.ToString("0.00")));
                    no.Add(new XElement("CamZ", TechInfo.Info_Work[list_num[i] - 1].CamZ.ToString("0.00")));
                    no.Add(new XElement("OffSet", TechInfo.Info_Work[list_num[i] - 1].OffSet));
                    no.Add(new XElement("OffSetAngel", TechInfo.Info_Work[list_num[i] - 1].OffsetAngel));
                    no.Add(new XElement("ImgX", TechInfo.ListMark_Work[list_num[i] - 1].X));
                    no.Add(new XElement("ImgY", TechInfo.ListMark_Work[list_num[i] - 1].Y));
                    no.Add(new XElement("Radiu", TechInfo.ListMark_Work[list_num[i] - 1].Radius));
                    no.Add(new XElement("Pose_ID", TechInfo.Info_Work[list_num[i] - 1].poseID));
                    no.Add(new XElement("GunNotinMax", TechInfo.Info_Work[list_num[i] - 1].GunNotinMax));
                    no.Add(new XElement("BoardHeight", TechInfo.Info_Work[list_num[i] - 1].BoardHeight));
                    no.Add(new XElement("Sequence", list_num[i]));
                    preWork.Add(no);
                }

                doc.Save(XmlPath);

                return res;
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
            return res;
        }

        public bool Clear()
        {
            bool res = true;
            try
            {
                var doc = XDocument.Load(XmlPath);
                var root = doc.Root!;
                var gun = root.Elements("Gun").FirstOrDefault(x => x.Attribute("ID").Value == gunID.ToString());
                if (gun == null)
                    throw new Exception($"找不到 ID 为 {gunID} 的枪");
                var preWork = gun.Elements("Tech").FirstOrDefault(x => x.Attribute("Type").Value == "Pre-Work");
                var sum = preWork!.Element("Sum");
                sum!.Attribute("Num")!.Value = i_SumNum.ToString();
                preWork!.Elements("NO.").Remove();
                doc.Save(XmlPath);
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return res;
        }

        public bool readlastOrder()
        {
            bool res = true;

            try
            {
                last_list_num = new List<int>();
                string str = "//Project//Gun[@ID='" + gunID.ToString() + "']//Tech[@Type='Pre-Work']//Sum";

                //bool ret = XMLProcess.FindXmlNode(XmlPath, str);
                //if (!ret)
                //{
                //    return false;
                //}

                //int sum = Convert.ToInt32(XMLProcess.Read(XmlPath, str, "Num"));

                var doc = XDocument.Load(XmlPath);
                var root = doc.Root!;
                var preWork = root
                    .Elements("Gun")
                    .FirstOrDefault(x => x.Attribute("ID")!.Value == gunID.ToString())?
                    .Elements("Tech")
                    .FirstOrDefault(x => x.Attribute("Type")!.Value == "Pre-Work");
                var sumNode = preWork?.Element("Sum");
                if (sumNode == null)
                    return false;
                int sum = int.Parse(sumNode.Attribute("Num")!.Value);

                for (int i = 1; i <= sum; i++)
                {
                    var sequence = preWork!
                        .Elements("NO.")
                        .FirstOrDefault(x => x.Attribute("ID")!.Value == i.ToString())
                        ?.Element("Sequence")!.Value;
                    last_list_num.Add(Convert.ToInt32(sequence));
                }

                return res;
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return res;
        }
    }
}
