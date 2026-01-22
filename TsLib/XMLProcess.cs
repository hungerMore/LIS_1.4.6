using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Xml;
using System.Data;
using System.Web;

namespace TsLib
{
    internal class XMLProcess
    {
        #region 构造函数

        private string _XMLPath;

        public XMLProcess(string strPath)
        {
            this._XMLPath = strPath;
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 导入XML文件
        /// </summary>
        /// <param name="XMLPath">XML文件路径</param>
        private static XmlDocument XMLLoad(string strPath)
        {
            XmlDocument xmldoc = new XmlDocument();
            try
            {
                string filename = strPath;
                if (File.Exists(filename)) xmldoc.Load(filename);
            }
            catch (Exception)
            { }
            return xmldoc;
        }

        public bool CreateXmlDocument(string FileName, string RootName)
        {
            try
            {
                XmlDocument xmldoc = new XmlDocument();
                XmlDeclaration xmldecl;
                xmldecl = xmldoc.CreateXmlDeclaration("1.0", "utf-8", null);
                xmldoc.AppendChild(xmldecl);
                XmlElement xmlelem = xmldoc.CreateElement("", RootName, "");
                xmldoc.AppendChild(xmlelem);
                xmldoc.Save(FileName);
                return true;
            }
            catch (Exception e)
            {
                e.ToString();
                return false;
            }
        }

        #endregion

        #region 读取数据

        public static bool FindXmlNode(string xmlFileName, string xpath)
        {
            XmlDocument xmldoc = new XmlDocument();
            try
            {
                xmldoc.Load(xmlFileName); //加载XML文档
                XmlNode xmlNode = xmldoc.SelectSingleNode(xpath);
                if (xmlNode != null)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                //throw ex; //这里可以定义你自己的异常处理
                return false;
            }
        }

        #endregion

        #region 插入数据

        public static void Insert(string path, string str, string attribute, string value)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(path);
                XmlNode root_Vision = doc.SelectSingleNode(str);//查找<Vision>
                if (root_Vision == null)
                {
                    return;
                }

                XmlElement xe = doc.CreateElement(attribute);
                xe.InnerText = value;
                root_Vision.AppendChild(xe);
                doc.Save(path);
            }
            catch (Exception ex)
            {
                ex.ToString();
            }
        }

        /// <summary>
        /// 插入数据
        /// </summary>
        /// <param name="path">路径</param>
        /// <param name="node">节点</param>
        /// <param name="element">元素名，非空时插入新元素，否则在该元素中插入属性</param>
        /// <param name="attribute">属性名，非空时插入该元素属性值，否则插入元素值</param>
        /// <param name="value">值</param>
        /// 使用示列:
        /// XMLProsess.Insert(path, "/Node", "Element", "", "Value")
        /// XMLProsess.Insert(path, "/Node", "Element", "Attribute", "Value")
        /// XMLProsess.Insert(path, "/Node", "", "Attribute", "Value")
        public static void Insert(string path, string node, string element, string attribute, string value)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(path);
                XmlNode xn = doc.SelectSingleNode(node);
                if (xn == null)
                {
                    return;
                }

                if (element.Equals(""))
                {
                    if (!attribute.Equals(""))
                    {
                        XmlElement xe = (XmlElement)xn;
                        xe.SetAttribute(attribute, value);
                    }
                }
                else
                {
                    XmlElement xe = doc.CreateElement(element);
                    if (attribute.Equals(""))
                    {
                        xe.InnerText = value;
                    }
                    else
                        xe.SetAttribute(attribute, value);
                    xn.AppendChild(xe);
                }
                doc.Save(path);
            }
            catch (Exception ex)
            {
                ex.ToString();
            }
        }

        #endregion

        #region 修改数据

        /// <summary>
        /// 修改指定节点的属性值(静态)
        /// </summary>
        /// <param name="path">路径</param>
        /// <param name="node">节点</param>
        /// <param name="attribute">属性名，非空时修改该节点属性值，否则修改节点值</param>
        /// <param name="value">值</param>
        /// 使用示列:
        /// XMLProsess.Insert(path, "/Node", "", "Value")
        /// XMLProsess.Insert(path, "/Node", "Attribute", "Value")
        public static void Update(string path, string node, string attribute, string value, bool b_root)
        {
            /* 这个方法根据入参的不同，效果大体分为以下三种情况：
             *
             * 1. b_root 为 false，将 node//attribute 对应 XPath 选中的节点的 InnerText 修改为 value
             * 2. b_root 为 true，attribute 为空，将 node 对应 XPath 选中的节点的 InnerText 修改为 value
             * 3. b_root 为 true，attribute 不为空，将 node 对应 XPath 选中的节点的 attribute 属性值修改为 value
             */
            try
            {
                XmlDocument doc = XMLLoad(path);
                if (!b_root)
                {
                    string str = node + "//" + attribute;
                    XmlNode xn = doc.SelectSingleNode(str);
                    XmlElement xe = (XmlElement)xn;
                    xe.InnerText = value;
                }
                else
                {
                    XmlNode xn = doc.SelectSingleNode(node);
                    XmlElement xe = (XmlElement)xn;

                    if (attribute.Equals(""))
                        xe.InnerText = value;
                    else
                        xe.SetAttribute(attribute, value);
                }
                doc.Save(path);
            }
            catch (Exception ex)
            { }
        }

        #endregion
    }
}
