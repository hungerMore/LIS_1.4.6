using IndustrialLocationSystem.Model;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using TsLib;
using TsLib.ProcessControl.Communication;

namespace IndustrialLocationSystem
{
    public class CommStaticMethodForUI
    {
        public static bool CheckData(CommTemplateViewModel viewModel)
        {
            try
            {
                int err = -1;
                if (viewModel.CommTemplateInputData.Any(t =>
                {
                    if (String.IsNullOrEmpty(t.CommDataType))
                    {
                        err = t.TagID;
                        return true;
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输入-ID:{err}]数据类型不可以为空");
                    return false;
                }

                if (viewModel.CommTemplateInputData.Any(t =>
                {
                    if (viewModel.TemplateCommType != CommProtocolType.TcpServer.ToString() && viewModel.TemplateCommType != CommProtocolType.TcpClient.ToString())
                    {
                        if (String.IsNullOrEmpty(t.Address))
                        {
                            err = t.TagID;
                            return true;
                        }
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输入-ID:{err}]{viewModel.TemplateCommType}协议，地址不可以为空");
                    return false;
                }

                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (String.IsNullOrEmpty(t.CommDataType))
                    {
                        err = t.TagID;
                        return true;
                    }
                    return false;
                }))
                {
                    MessageBox.Show($"[输出-ID:{err}]数据类型不可以为空");
                    return false;
                }

                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (viewModel.TemplateCommType != CommProtocolType.TcpServer.ToString() && viewModel.TemplateCommType != CommProtocolType.TcpClient.ToString())
                    {
                        if (String.IsNullOrEmpty(t.Address))
                        {
                            err = t.TagID;
                            return true;
                        }
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输出-ID:{err}]{viewModel.TemplateCommType}协议，地址不可以为空");
                    return false;
                }

                if (viewModel.CommTemplateInputData.Any(t =>
                {
                    if (viewModel.TemplateCommType == CommProtocolType.TcpServer.ToString() || viewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        return false;
                    }
                    int length;
                    bool canParse = int.TryParse(t.LengthStr, out length);
                    if (canParse)
                    {
                        if (length > 0)
                            return false;
                    }
                    err = t.TagID;
                    return true;
                }))
                {
                    MessageBox.Show($"[输入-ID:{err}]{viewModel.TemplateCommType}协议，字节长度非法输入");
                    return false;
                }

                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (viewModel.TemplateCommType == CommProtocolType.TcpServer.ToString() || viewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        return false;
                    }
                    int length;
                    bool canParse = int.TryParse(t.LengthStr, out length);
                    if (canParse)
                    {
                        if (length >= 0)
                            return false;
                    }
                    err = t.TagID;
                    return true;
                }))
                {
                    MessageBox.Show($"[输出-ID:{err}]{viewModel.TemplateCommType}协议，字节长度非法输入");
                    return false;
                }

                if (viewModel.CommTemplateInputData.Any(t =>
                {
                    if (Param.ScriptInputSwitch)
                        return false;
                    if (String.IsNullOrEmpty(t.TaskName))
                    {
                        err = t.TagID;
                        return true;
                    }
                        

                    return false;
                }))
                {
                    MessageBox.Show($"[输入-ID:{err}]关联任务不可以为空");
                    return false;
                }

                if (viewModel.CommTemplateInputData.Any(t =>
                {
                    if (Param.ScriptInputSwitch)
                        return false;
                    if (viewModel.TemplateCommType == CommProtocolType.TcpServer.ToString() || viewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        if (t.TargetValue == null || t.TargetValue == "")
                        {
                            err = t.TagID;
                            return true;
                        }
                    }

                    object value = CommStaticMethod.GetTargetValue(t.TargetValue, t.CommDataType);
                    if (value == null)
                    {
                        err = t.TagID;
                        return true;
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输入-ID:{err}]{viewModel.TemplateCommType}协议，目标值非法输入");
                    return false;
                }

                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (String.IsNullOrEmpty(t.TaskName))
                    {
                        err = t.TagID;
                        return true;
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输出-ID:{err}]关联任务不可以为空");
                    return false;
                }


                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (viewModel.TemplateCommType == CommProtocolType.TcpServer.ToString() || viewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        if (t.TargetValue == null || t.TargetValue == "")
                        {
                            err = t.TagID;
                            return true;
                        }
                    }
                    object value = CommStaticMethod.GetTargetValue(t.TargetValue, t.CommDataType);
                    if (value == null)
                    {
                        err = t.TagID;
                        return true;
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输出-ID:{err}]{viewModel.TemplateCommType}协议，目标值非法输入");
                    return false;
                }

                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (viewModel.TemplateCommType == CommProtocolType.TcpClient.ToString() || viewModel.TemplateCommType == CommProtocolType.TcpServer.ToString())
                    {
                        if (t.CommDataType != CommDataType.CommString.ToString())
                        {
                            err = t.TagID;
                            return true;
                        }
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输出-ID:{err}]{viewModel.TemplateCommType}协议，数据项类型只能为string");
                    return false;
                }

                if (viewModel.CommTemplateOutputData.Any(t =>
                {
                    if (viewModel.TemplateCommType == CommProtocolType.TcpClient.ToString() || viewModel.TemplateCommType == CommProtocolType.TcpServer.ToString())
                    {
                        if (t.CommDataType != CommDataType.CommString.ToString())
                        {
                            err = t.TagID;
                            return true;
                        }
                    }

                    return false;
                }))
                {
                    MessageBox.Show($"[输入-ID:{err}]{viewModel.TemplateCommType}协议，数据项类型只能为string");
                    return false;
                }
                
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据检查失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                return false;
            }
        }
        public static bool CheckCommInfoData(ObservableCollection<CommInfoModel> commInfoList)
        {
            try
            {
                int errId = -1;
                var id_emptyIP = commInfoList
                                            .Where(t => String.IsNullOrEmpty(t.IP))  
                                            .Select(t => t.TagID)                       
                                            .ToList();
                if (id_emptyIP.Any())
                {
                    errId = id_emptyIP[0];
                    MessageBox.Show($"[ID:{errId}]通讯地址不可以为空");
                    return false;
                }
                var id_emptyCommType = commInfoList
                                            .Where(t => String.IsNullOrEmpty(t.CommType))
                                            .Select(t => t.TagID)
                                            .ToList();
                if (id_emptyCommType.Any())
                {
                    errId = id_emptyCommType[0];
                    MessageBox.Show($"[ID:{errId}]通讯类型不可以为空");
                    return false;
                }
                var id_emptyHeartBeatAddress = commInfoList
                           .Where(t => t.IsHeartBeatOpen && string.IsNullOrEmpty(t.HeartBeatAddress)) 
                           .Select(t => t.TagID)                                                         
                           .ToList();
                if (id_emptyHeartBeatAddress.Any())
                {
                    errId = id_emptyHeartBeatAddress[0];
                    MessageBox.Show($"[ID:{errId}]心跳地址不可以为空");
                    return false;
                }

                if (commInfoList.Any(t =>
                {

                    if (CommStaticMethod.CheckIP(t.CommType, t.IP))
                    {
                        return false;
                    }
                    errId = t.TagID;
                    return true;
                }))
                {

                    MessageBox.Show($"[ID:{errId}]非法的通讯地址");
                    return false;
                }

                if (commInfoList.Any(t =>
                {
                    if (t.IsHeartBeatOpen)
                    {
                        if (CommStaticMethod.CheckHeartBeatAddress(t.CommType, t.HeartBeatAddress))
                        {
                            return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                    errId = t.TagID;
                    return true;
                }))
                {
                    MessageBox.Show($"[ID:{errId}]非法的心跳地址");
                    return false;
                }
                var id_errPort = commInfoList
                           .Where(t => !(int.TryParse(t.Port, out int result) && result > 0))
                           .Select(t => t.TagID)
                           .ToList();
                if (id_errPort.Any())
                {
                    errId = id_errPort[0];
                    MessageBox.Show($"[ID:{errId}]非法的端口号");
                    return false;
                }


                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据检查失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                return false;
            }
        }
    }
}
