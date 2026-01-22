using AbEipPLC;
using GunLib;
using HslCommunication.Profinet.Omron;
using John;
using NPOI.SS.Formula.Functions;
using NPOI.SS.Formula.PTG;
using ParamLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TsLib
{
    public class PLCAllenBrandly
    {
        public MainControl? MainControl;
        public AbEipTcp s7;
        public GunStateViewModel gunStateViewModel;
        public bool oldKeepAlive = false;
        public bool b_s7_connected = false;
        public bool b_xmzplc_thread_exit = true;
        public bool b_xmzplc_thread_start = false;
        public bool lastTriggerSignal = false;
        public bool b_alive_thread_exit = true;
        public bool b_alive_thread_start = false;
        public bool b_Suc_project = false;
        public bool PhotoFinish = false; // 拍照完成
        public bool b_verdict = true;
        public bool b_status = false;
        public string str_Exel;
        public bool failSafe = false;
        public static bool PLCPBXHSC = false;

        // === 四枪独立状态管理 ===
        public int[] prevNum = new int[4] { 2, 2, 2, 2 }; // 每把枪前一个点
        public int[] i_ls = new int[4]; // 每把枪当前完成螺丝数
        public bool[] bSetoffFirsted = new bool[4]; // 每把枪是否首次触发

        public int GunID = 0; // 仅用于兼容（如必须保留）
        public string productID;
        int ProcessSequence = 1; // 流程顺序判断
        string strings11;
        bool keep_alive = false;
        bool oldkeepalive = false;
        public Thread XMZPLCThread = null;
        public Thread XMZPLCAliveThread = null;

        #region 交互IO变量
        // from plc 接收PLC发送过来的数据
        public string DBStringSigna00; // PLC告诉视觉当前的：机型号（INT）
        public string DBStringSigna01; // PLC告诉视觉当前的：流水号（ASCII起始地址）
        public string DBIntSigna00;    // 螺丝位置信号 枪1
        public string DBIntSigna01;    // 螺丝位置信号 枪2
        public string DBIntSigna02;    // 螺丝位置信号 枪3
        public string DBIntSigna03;    // 螺丝位置信号 枪4
        public string DBBoolSigna00;   // 复位信号

        // to plc 发送给PLC的数据
        public string DBBoolReply00;   // 心跳
        public string DBBoolReply01;   // 复位完成信号
        public string DBStringReply00; //返回机型哈给PLC
        public string DBIntReply00;    // 使能拧紧信号 枪1
        public string DBIntReply01;    // 使能拧紧信号 枪2
        public string DBIntReply02;    // 使能拧紧信号 枪3
        public string DBIntReply03;    // 使能拧紧信号 枪4
        #endregion

        // DB地址配置文件路径
        public static IniSysToolWrapper DBINI;
        public static string DBiniFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TightSystem", "PLCHQHC.ini");

        // 写在db文件中的流程记忆用变量
        public string deviationCompleted = "1";
        public int gunNotinPlaceMax = 0; // 检测没到位的次数

        public float _ptx { get; set; }
        public float _pty { get; set; }
        public float _ptz { get; set; }

        /// <summary>
        /// 停止来料偏差
        /// </summary>
        private void Stopflow()
        {
            MainControl.prostate = ProState.Offset;
            MainControl.b_Clear = true;
            GlobalData.publicData.b_Depth = true;
            MainControl.OnOffSetCallback?.Invoke(false, true); // 来料偏差按钮可用
            if (Param.IsBarcodeGun)
            {
                MainControl.b_RevMsg = true;
            }

            for (int i = 0; i < MainControl.List_xiaBiao.Count; i++)
            {
                Xiabiao xia = new Xiabiao();
                xia.b_Change = true;
                xia.b_Type = MainControl.List_xiaBiao[i].b_Type;
                xia.Gun_ID = MainControl.List_xiaBiao[i].Gun_ID;
                xia.index = 0;
                MainControl.List_xiaBiao[i] = xia;
            }
        }

        /// <summary>
        /// 停止作业（含拍照）
        /// </summary>
        private void StopTighten()
        {
            PhotoFinish = MainControl.DoOffset(); // 启动来料偏差
            MainControl.prostate = ProState.Offset;
            LogHelper.Event_LogShow("GFLD StopTighten：prostate = ProState.Offset");
            MainControl.b_Clear = true;
            GlobalData.publicData.b_Depth = true;
            MainControl.OnOffSetCallback?.Invoke(false, true); // 来料偏差按钮可用

            if (Param.IsBarcodeGun)
            {
                MainControl.b_RevMsg = true;
            }

            for (int i = 0; i < MainControl.List_xiaBiao.Count; i++)
            {
                Xiabiao xia = new Xiabiao();
                xia.b_Change = true;
                xia.b_Type = MainControl.List_xiaBiao[i].b_Type;
                xia.Gun_ID = MainControl.List_xiaBiao[i].Gun_ID;
                xia.index = 0;  //lwb bug 不能是0，是从1开始的；0改为1
                MainControl.List_xiaBiao[i] = xia;
                MainControl.UpdateGunState(i); //将枪拧紧状态图标更新到wait
                MainControl.UpdateGunPositionState(i); //将枪到位图像更新为wait
            }
            MainControl?.DoStart();
            if (PhotoFinish)
            {
                b_Suc_project = false;
            }
        }

        public PLCAllenBrandly(MainControl mainControl, string ip, int port)
        {
            ReadDBINI();
            this.MainControl = mainControl;
            s7 = new AbEipTcp(ip, port);

            if (s7.BOOL == true)
            {
                b_s7_connected = true;
                LogHelper.Event_LogShow("连接 欧姆龙PLC 成功", IsShowInUi: true);
                s7.AbGiveAlarm += OmronGiveAlarm;
                StartXMZPLCThread(); // 启动数据接收线程
                StartAliveThread();  // 启动心跳线程
            }
            else
            {
                b_s7_connected = false;
                LogHelper.Event_LogShow($"连接 欧姆龙PLC 失败！！！", IsShowInUi: true, LogLevel.Error);
            }
        }

        private void OmronGiveAlarm(string msg)
        {
            LogHelper.Event_LogShow(msg, IsShowInUi: true);
        }

        /// <summary>
        /// 判断是否配置DB模块到文本里面
        /// </summary>
        public void ReadDBINI()
        {
            DBINI = new IniSysToolWrapper(DBiniFile);

            if (!File.Exists(DBiniFile))
            {
                LogHelper.Event_LogShow("没有DB地址配置文件");
                return;
            }

            try
            {
                // to plc
                DBIntReply00 = DBINI.IniReadValue("D", "DBIntReply00").Trim();
                DBIntReply01 = DBINI.IniReadValue("D", "DBIntReply01").Trim();
                DBIntReply02 = DBINI.IniReadValue("D", "DBIntReply02").Trim();
                DBIntReply03 = DBINI.IniReadValue("D", "DBIntReply03").Trim();
                DBBoolReply00 = DBINI.IniReadValue("D", "DBBoolReply00").Trim();
                DBBoolReply01 = DBINI.IniReadValue("D", "DBBoolReply01").Trim();
                DBStringReply00 = DBINI.IniReadValue("D", "DBStringReply00").Trim();

                // from plc
                DBStringSigna00 = DBINI.IniReadValue("D", "DBStringSigna00").Trim();
                DBStringSigna01 = DBINI.IniReadValue("D", "DBStringSigna01").Trim();
                DBIntSigna00 = DBINI.IniReadValue("D", "DBIntSigna00").Trim();
                DBIntSigna01 = DBINI.IniReadValue("D", "DBIntSigna01").Trim();
                DBIntSigna02 = DBINI.IniReadValue("D", "DBIntSigna02").Trim();
                DBIntSigna03 = DBINI.IniReadValue("D", "DBIntSigna03").Trim();
                DBBoolSigna00 = DBINI.IniReadValue("D", "DBBoolSigna00").Trim();

                LogHelper.Event_LogShow("PLCHQHC.ini 配置加载成功。");
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
            }
        }

        /// <summary>
        /// PLC 发送过来，允许打螺丝（四枪通用）
        /// </summary>
        public bool PLCSendAllowedScrew(int gunid, bool enable, int num, float ptx, float pty, float ptz)
        {
            if (!s7.BOOL || gunid < 0 || gunid >= 4)
                return false;

            if (gunid == 0)
            {
                if (enable) s7.Writeshort(DBIntReply00, (short)num)/*s7.WriteUInt16(DBIntReply00, ushort.Parse(num.ToString()))*/;
                //else s7.WriteInt(DBIntReply00, ushort.Parse("0"));
                else s7.Writeshort(DBIntReply00, (short)0);
                string aa = s7.ReadUInt16(DBIntReply00).ToString();
                LogHelper.Event_LogShow("##当前电枪"+ gunid + "使能状态为" + enable + DBIntReply00 + "，写入的值为：" + aa, IsShowInUi: true);
            }
            else if (gunid == 1)
            {
                if (enable) s7.Writeshort(DBIntReply01, (short)num)/*s7.WriteUInt16(DBIntReply01, ushort.Parse(num.ToString()))*/;
                //else s7.WriteInt(DBIntReply00, ushort.Parse("0"));
                else s7.Writeshort(DBIntReply01, (short)0);
                string aa = s7.ReadUInt16(DBIntReply01).ToString();
                LogHelper.Event_LogShow("##当前电枪" + gunid + "使能状态为" + enable + DBIntReply01 + "，写入的值为：" + aa, IsShowInUi: true);
            }
            else if (gunid == 2)
            {
                if (enable) s7.Writeshort(DBIntReply02, (short)num)/*s7.WriteUInt16(DBIntReply02, ushort.Parse(num.ToString()))*/;
                //else s7.WriteInt(DBIntReply00, ushort.Parse("0"));
                else s7.Writeshort(DBIntReply02, (short)0);
                string aa = s7.ReadUInt16(DBIntReply02).ToString();
                LogHelper.Event_LogShow("##当前电枪" + gunid + "使能状态为" + enable + DBIntReply02 + "，写入的值为：" + aa, IsShowInUi: true);
            }
            else if (gunid == 3)
            {
                if (enable) s7.Writeshort(DBIntReply03, (short)num)/*s7.WriteUInt16(DBIntReply03, ushort.Parse(num.ToString()))*/;
                //else s7.WriteInt(DBIntReply00, ushort.Parse("0"));
                else s7.Writeshort(DBIntReply03, (short)0);
                string aa = s7.ReadUInt16(DBIntReply03).ToString();
                LogHelper.Event_LogShow("##当前电枪" + gunid + "使能状态为" + enable + DBIntReply03 + "，写入的值为：" + aa, IsShowInUi: true);
            }

            LogHelper.Event_LogShow($"gfld：发送枪{gunid} {(enable ? "使能" : "禁用")} 信号，num={num}, pos=({_ptx:F2},{_pty:F2},{_ptz:F2})");
            return true;
        }

        public void PLCReceived()
        {
            Thread.Sleep(3000);
            List<VariableRead> list = new List<VariableRead>
            {
                new VariableRead { ReadAddress = DBStringSigna00, TypesRead = ReadTypes.ReadLogixString  },   //机型号
                new VariableRead { ReadAddress = DBBoolSigna00,  TypesRead = ReadTypes.ReadBool },    //复位信号
                new VariableRead { ReadAddress = DBIntSigna00,  TypesRead = ReadTypes.ReadUInt16  },  //螺丝号1
                new VariableRead { ReadAddress = DBIntSigna01,  TypesRead = ReadTypes.ReadUInt16  },  //螺丝号2
                new VariableRead { ReadAddress = DBIntSigna02,  TypesRead = ReadTypes.ReadUInt16  },  //螺丝号3
                new VariableRead { ReadAddress = DBIntSigna03,  TypesRead = ReadTypes.ReadUInt16  },   //螺丝号4
            };

            s7.SubscriptionRead(list);
            s7.ValueRead = (val, addr, type) =>
            {
                try
                {
                    LogHelper.Event_LogShow("接受到PLC当前地址：" + addr + "，的值为：" + val, IsShowInUi: true);
                    if (addr == DBStringSigna00)
                    {
                        LogHelper.Event_LogShow("接受到PLC发送的“产品型号”值为：" + val, IsShowInUi: true);
                        if (int.Parse(val.ToString().Trim()) > 0)
                        {
                            List<string> strLists = MainControl.GetProjectList();  //获取全部项目
                            for (int i = 0; i < strLists.Count; i++)
                            {
                                if (strLists[i].Trim() == val.ToString().Trim())
                                {
                                    productID = val.ToString().Trim();

                                    //MainControl.UpdateProjectId(s7.ReadCharArray(DBStringSigna01, 60).Trim());
                                    //MainControl.UpdateLabelContentAction(s7.ReadCharArray(DBStringSigna01, 60).Trim(), null);

                                    LogHelper.Event_LogShow("主界面：进入成功", IsShowInUi: true);
                                    b_Suc_project = MainControl.LoadProject(strLists[i]);  //加载项目工程项
                                    MainControl.OnLoadProjectCallBack?.Invoke(strLists[i]);  //还要加上界面的改变,界面项目工程项
                                    LogHelper.Event_LogShow("主界面：收到加载工程项目编号并切换成功: " + s7.ReadString(DBStringSigna01, 255).Trim(), IsShowInUi: true);
                                    //s7.WriteLogixString(DBStringReply00,val.ToString().Trim());
                                    s7.WriteString(DBStringReply00, val.ToString().Trim());
                                    string aa = s7.ReadLogixString(DBStringReply00);
                                    LogHelper.Event_LogShow("##已写入当前地址：" + DBStringReply00 + "，工程项目编号的值为：" + aa, IsShowInUi: true);
                                    Stopflow(); //停止来料偏差
                                    if (MainControl?.b_setoff_start == false) //保证只触发一次 //如果正在做则不做，因为流程上可能切换任务时又来个到位信号
                                    {
                                        b_alive_thread_start = false;

                                        if (GlobalData.publicData.b_Depth)
                                        {
                                            StopTighten();
                                            LogHelper.Event_LogShow("收到新产品到来信号", IsShowInUi: true);
                                            PhotoFinish = MainControl.DoOffset();
                                            Thread.Sleep(300);

                                            s7.WriteLogixString(DBStringReply00, val.ToString().Trim());

                                            string LoadingEngineering1 = s7.ReadLogixString(DBStringSigna01);
                                            MainControl.UpdateProjectId(LoadingEngineering1.Trim());
                                            MainControl.UpdateLabelContentAction(LoadingEngineering1.Trim(), null);
                                        }
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    else if (addr == DBIntSigna00)  //完成 枪1
                    {
                        LogHelper.Event_LogShow("枪1接受到PLC发送的当前“完成信号”值为：" + val, IsShowInUi: true);
                        if (int.Parse(val.ToString()) > 0)
                        {
                            int currentNum = int.Parse(val.ToString());  //S7判断拧紧螺丝开始数量
                            int screwCount = MainControl.SumNum[0];  //获取当前启动项目的螺丝总量
                            int currentPosition = MainControl.CurrPost[0]; //获取当前的螺丝位置

                            if (currentNum >= currentPosition)
                            {
                                LogHelper.Event_LogShow("主界面：当前已完成的螺丝枪1：" + currentPosition.ToString(), IsShowInUi: true);
                                if (!GlobalData.publicData.b_Depth)
                                {
                                    UpdateInfo updateTemp = new UpdateInfo
                                    {
                                        tightenResult = "OK",
                                        gunID = 0,
                                        currentPos = currentNum
                                    };
                                    MainControl.UpdateGunState(0, "OK");
                                    MainControl.List_Update.Add(updateTemp);
                                    Thread.Sleep(200);
                                    s7.WriteUInt16(DBIntReply00, ushort.Parse("0"));
                                    LogHelper.Event_LogShow("主界面：1号电枪完成当前螺丝数量：" + Convert.ToInt32(currentNum - 1), IsShowInUi: true);
                                }
                            }
                        }
                    }
                    else if (addr == DBIntSigna01)  //完成 枪2
                    {
                        LogHelper.Event_LogShow("枪2接受到PLC发送的当前“完成信号”值为：" + val, IsShowInUi: true);
                        if (int.Parse(val.ToString()) > 0)
                        {
                            int currentNum = int.Parse(val.ToString());  //S7判断拧紧螺丝开始数量
                            int screwCount = MainControl.SumNum[1];  //获取当前启动项目的螺丝总量
                            int currentPosition = MainControl.CurrPost[1]; //获取当前的螺丝位置

                            if (currentNum >= currentPosition)
                            {
                                LogHelper.Event_LogShow("主界面：当前已完成的螺丝枪2" + currentPosition.ToString(), IsShowInUi: true);
                                if (!GlobalData.publicData.b_Depth)
                                {
                                    UpdateInfo updateTemp = new UpdateInfo
                                    {
                                        tightenResult = "OK",
                                        gunID = 1,
                                        currentPos = currentNum
                                    };
                                    MainControl.UpdateGunState(1, "OK");
                                    MainControl.List_Update.Add(updateTemp);
                                    Thread.Sleep(200);
                                    s7.WriteUInt16(DBIntReply01, ushort.Parse("0"));
                                    LogHelper.Event_LogShow("主界面：2号电枪完成当前螺丝数量：" + Convert.ToInt32(currentNum - 1), IsShowInUi: true);
                                }
                            }
                        }
                    }
                    else if (addr == DBIntSigna02)  //完成 枪3
                    {
                        LogHelper.Event_LogShow("枪3接受到PLC发送的当前“完成信号”值为：" + val, IsShowInUi: true);
                        if (int.Parse(val.ToString()) > 0)
                        {
                            int currentNum = int.Parse(val.ToString());  //S7判断拧紧螺丝开始数量
                            int screwCount = MainControl.SumNum[2];  //获取当前启动项目的螺丝总量
                            int currentPosition = MainControl.CurrPost[2]; //获取当前的螺丝位置

                            if (currentNum >= currentPosition)
                            {
                                LogHelper.Event_LogShow("主界面：当前已完成的螺丝枪3：" + currentPosition.ToString(), IsShowInUi: true);
                                if (!GlobalData.publicData.b_Depth)
                                {
                                    UpdateInfo updateTemp = new UpdateInfo
                                    {
                                        tightenResult = "OK",
                                        gunID = 2,
                                        currentPos = currentNum
                                    };
                                    MainControl.UpdateGunState(2, "OK");
                                    MainControl.List_Update.Add(updateTemp);
                                    Thread.Sleep(200);
                                    s7.WriteUInt16(DBIntReply02, ushort.Parse("0"));
                                    LogHelper.Event_LogShow("主界面：3号电枪完成当前螺丝数量" + Convert.ToInt32(currentNum - 1), IsShowInUi: true);
                                }
                            }
                        }
                    }
                    else if (addr == DBIntSigna03)  //完成 枪4
                    {
                        LogHelper.Event_LogShow("枪4接受到PLC发送的当前“完成信号”值为：" + val, IsShowInUi: true);
                        if (int.Parse(val.ToString()) > 0)
                        {
                            int currentNum = int.Parse(val.ToString());  //S7判断拧紧螺丝开始数量
                            int screwCount = MainControl.SumNum[3];  //获取当前启动项目的螺丝总量
                            int currentPosition = MainControl.CurrPost[3]; //获取当前的螺丝位置

                            if (currentNum >= currentPosition)
                            {
                                LogHelper.Event_LogShow("主界面：当前已完成的螺丝枪4：" + currentPosition.ToString(), IsShowInUi: true);
                                if (!GlobalData.publicData.b_Depth)
                                {
                                    UpdateInfo updateTemp = new UpdateInfo
                                    {
                                        tightenResult = "OK",
                                        gunID = 3,
                                        currentPos = currentNum
                                    };
                                    MainControl.UpdateGunState(3, "OK");
                                    MainControl.List_Update.Add(updateTemp);
                                    Thread.Sleep(200);
                                    s7.WriteUInt16(DBIntReply03, ushort.Parse("0"));
                                    LogHelper.Event_LogShow("主界面：4号电枪完成当前螺丝数量：" + Convert.ToInt32(currentNum - 1), IsShowInUi: true);
                                }
                            }
                        }
                    }
                    else if (addr == DBBoolSigna00)  //复位
                    {
                        LogHelper.Event_LogShow("接受到PLC发送的当前“复位信号”值为：" + val, IsShowInUi: true);
                        if (bool.Parse(val.ToString()) == true)
                        {
                            s7.WriteBool(DBBoolReply01, true); //视觉告诉PLC初始化完成

                            Stopflow();
                            LogHelper.Event_LogShow("复位完成信号1", IsShowInUi: true);
                            Thread.Sleep(1000);
                            PhotoFinish = false;  //拍照完成 复位
                            b_Suc_project = false; //写入项目工程完成 复位
                            ProcessSequence = 1;
                            LogHelper.Event_LogShow("复位完成信号2", IsShowInUi: true);
                            s7.WriteBool(DBBoolReply01, false); //视觉告诉PLC初始化完成
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("订阅完成后逻辑处理报错：" + ex.ToString(), IsShowInUi: true, LogLevel.Error);
                }
            };
        }

        /// <summary>
        /// 每500ms给 PLC 发送心跳信号
        /// </summary>
        public void PLCAlive()
        {
            Thread.Sleep(3000);
            bool sig = true;
            while (!b_alive_thread_exit)
            {
                try
                {
                    if (b_s7_connected == false)
                    {
                        return;
                    }
                    if (sig)
                    {
                        sig = false;
                    }
                    else
                    {
                        sig = true;
                    }

                    s7.WriteBool(DBBoolReply00, sig); //发送心跳 0 1
                    Thread.Sleep(450);
                }
                catch (Exception e)
                {
                    LogHelper.Event_LogShow(e.Message, LogLevel.Error);
                }
            }
        }


        #region Thread 线程任务

        private bool StartXMZPLCThread()
        {
            try
            {
                b_xmzplc_thread_exit = false;
                if (XMZPLCThread == null)
                {
                    XMZPLCThread = new Thread(PLCReceived);
                    XMZPLCThread.IsBackground = true;
                    XMZPLCThread.Start();
                    LogHelper.Event_LogShow("XMZPLC读线程已开启", IsShowInUi: true);
                }
            }
            catch (Exception ex)
            {
                LogHelper.ShowRXMsg("启动XMZPLC读线程报错：" + ex.ToString());
                return false;
            }
            return true;
        }

        public bool StopXMZPLCThread()
        {
            if (!b_s7_connected) return false;
            b_xmzplc_thread_exit = true;
            if (XMZPLCThread != null)
            {
                if (XMZPLCThread.ThreadState != ThreadState.Stopped)
                {
                    XMZPLCThread.Join(2000); // 最多等2秒
                }
                XMZPLCThread = null;
                LogHelper.Event_LogShow("主界面：已关闭XMZPLC读线程", IsShowInUi: true);
            }
            return true;
        }

        private bool StartAliveThread()
        {
            try
            {
                b_alive_thread_exit = false;
                if (XMZPLCAliveThread == null)
                {
                    XMZPLCAliveThread = new Thread(PLCAlive);
                    XMZPLCAliveThread.IsBackground = true;
                    XMZPLCAliveThread.Start();
                    LogHelper.Event_LogShow("XMZPLC心跳线程已开启", IsShowInUi: true);
                }
            }
            catch (Exception ex)
            {
                LogHelper.ShowRXMsg("启动XMZPLC心跳线程报错：" + ex.ToString());
                return false;
            }
            return true;
        }

        #endregion
    }
}