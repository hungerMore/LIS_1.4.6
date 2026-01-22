using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.MCControl;
using TsLib.ProcessControl.Setting;

namespace TsLib.ProcessControl.Process
{
    public interface IInputProcess
    {
        void InputProcessMethod(CommInfo commInfo, CommData commData);
    }

    public class TcpInputProcess : IInputProcess
    {
        public CommManager CommManager { get; set; }

        public AbstractMCControl MCControl { get; set; }

        public List<CommInfoConfig> CommInfoConfigList { get; set; }
        private string _projectName;

        private string _productID;

        private float[] _torque = new float[4];

        private float[] _angle = new float[4];

        private int[] _tightenNum = new int[4];
        public TcpInputProcess(CommManager commManager, AbstractMCControl mcControl, List<CommInfoConfig> commInfoConfigs)
        {
            CommManager = commManager;
            MCControl = mcControl;
            CommInfoConfigList = commInfoConfigs;
        }

        public void InputProcessMethod(CommInfo commInfo, CommData commData)
        {
            CommInfoConfig info = CommInfoConfigList.Find(t => t.TagID == commInfo.ID);
            List<CommTaskConfig> inputTaskConfig = info.CommTasks.Where(s => s.CommTagID == commInfo.ID && s.CommDataTagID == commData.ID && s.CommDataIOType == CommDataIOType.Input).ToList();
            foreach (var input in inputTaskConfig)
            {
                try
                {
                    if (string.IsNullOrEmpty(input.TaskName))
                        continue;
                    InputTaskType inputTaskType = (InputTaskType)Enum.Parse(typeof(InputTaskType), input.TaskName);
                    string targetData;
                    int index;
                    int tuplenum;
                    switch (inputTaskType)
                    {
                        case InputTaskType.触发流程:
                            if (input.TargetValue != null)
                            {
                                if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                                {
                                    MCControl.DoOffset();
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("[任务配置-输入]目标值为空", true, LogLevel.Error);
                            }
                            break;
                        case InputTaskType.输入工程名:
                            object dataName = CommStaticMethod.getCommDataValue(commData);
                            string dataNameStr = Convert.ToString(dataName);

                            targetData = Convert.ToString(input.TargetValue);

                            index = dataNameStr.IndexOf(targetData);
                            if (index == 0)
                            {
                                _projectName = dataNameStr.Substring(targetData.Length);
                            }
                            break;
                        case InputTaskType.输入产品ID:
                            object dataID = CommStaticMethod.getCommDataValue(commData);
                            string dataIDStr = Convert.ToString(dataID);

                            targetData = Convert.ToString(input.TargetValue);

                            index = dataIDStr.IndexOf(targetData);
                            if (index == 0)
                            {
                                _productID = dataIDStr.Substring(targetData.Length);
                            }
                            break;
                        case InputTaskType.加载工程:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool ret = MCControl.LoadProject(_projectName);
                                if (ret)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.工程名, _projectName);
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.加载工程完成, true);
                                }
                            }
                            break;
                        case InputTaskType.设置产品ID:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool ret = MCControl.ChangeProductID(_productID);
                                if (ret)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.产品ID, _productID);
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.设置产品ID完成, true);
                                }
                            }
                            break;
                        case InputTaskType.停止拧紧:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool ret = MCControl.StopTighten();
                                if (ret)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.停止拧紧完成, true);
                                    //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.触发流程完成, false);
                                    //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.加载工程完成, false);
                                    //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.设置产品ID完成, false);
                                }
                            }
                            break;
                        case InputTaskType.电枪1拧紧OK:
                        case InputTaskType.电枪2拧紧OK:
                        case InputTaskType.电枪3拧紧OK:
                        case InputTaskType.电枪4拧紧OK:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                MCControl.TightenOK(tuplenum, _torque[tuplenum], _angle[tuplenum]);
                            }
                            break;
                        case InputTaskType.电枪1拧紧NG:
                        case InputTaskType.电枪2拧紧NG:
                        case InputTaskType.电枪3拧紧NG:
                        case InputTaskType.电枪4拧紧NG:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                MCControl.TightenNG(tuplenum, _torque[tuplenum], _angle[tuplenum]);
                            }
                            break;
                        case InputTaskType.电枪1拧紧序号:
                        case InputTaskType.电枪2拧紧序号:
                        case InputTaskType.电枪3拧紧序号:
                        case InputTaskType.电枪4拧紧序号:
                            object tightenNum = CommStaticMethod.getCommDataValue(commData);
                            string tightenNumStr = tightenNum.ToString();
                            targetData = Convert.ToString(input.TargetValue);
                            index = tightenNumStr.IndexOf(targetData);
                            if (index == 0)
                            {            
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                string str = tightenNumStr.Substring(targetData.Length);

                                if (!Int32.TryParse(str, out _tightenNum[tuplenum]))
                                {
                                    LogHelper.Event_LogShow("通信发送的电枪1拧紧序号转换为int型失败", true, LogLevel.Error);
                                }
                            }
                            break;
                        case InputTaskType.电枪1切换拧紧序号:
                        case InputTaskType.电枪2切换拧紧序号:
                        case InputTaskType.电枪3切换拧紧序号:
                        case InputTaskType.电枪4切换拧紧序号:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                bool changeresult = MCControl.ChangeTightenID(_tightenNum[tuplenum], tuplenum);
                                if (changeresult)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1切换拧紧序号完成, true);
                                }
                            }
                            break;
                        case InputTaskType.电枪1扭矩:
                        case InputTaskType.电枪2扭矩:
                        case InputTaskType.电枪3扭矩:
                        case InputTaskType.电枪4扭矩:
                            object torque1 = CommStaticMethod.getCommDataValue(commData);
                            string torqueStr1 = torque1.ToString();

                            targetData = Convert.ToString(input.TargetValue);

                            index = torqueStr1.IndexOf(targetData);
                            if (index == 0)
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                string str = torqueStr1.Substring(targetData.Length);
                                if (!float.TryParse(str, out _torque[tuplenum]))
                                {
                                    LogHelper.Event_LogShow("通信发送的拧紧角度转换为float型失败", true, LogLevel.Error);
                                }
                            }
                            break;
                        case InputTaskType.电枪1角度:
                        case InputTaskType.电枪2角度:
                        case InputTaskType.电枪3角度:
                        case InputTaskType.电枪4角度:
                            object angle1 = CommStaticMethod.getCommDataValue(commData);
                            string angleStr1 = angle1.ToString();

                            targetData = Convert.ToString(input.TargetValue);

                            index = angleStr1.IndexOf(targetData);
                            if (index == 0)
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                string str = angleStr1.Substring(targetData.Length);
                                if (!float.TryParse(str, out _angle[tuplenum]))
                                {
                                    LogHelper.Event_LogShow("通信发送的拧紧角度转换为float型失败", true, LogLevel.Error);
                                }
                            }
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("通信输入解析失败" + ex.ToString(), LogLevel.Error);
                }
            }
        }

    }

    public class S7InputProcess : IInputProcess
    {
        public CommManager CommManager { get; set; }

        public AbstractMCControl MCControl { get; set; }

        public List<CommInfoConfig> CommInfoConfigList { get; set; }
        private string _projectName;

        private string _productID;

        private float[] _torque = new float[4];

        private float[] _angle = new float[4];

        private int[] _tightenNum = new int[4];


        public  S7InputProcess(CommManager commManager, AbstractMCControl mcControl, List<CommInfoConfig> commInfoConfigs)
        {
            CommManager = commManager;
            MCControl = mcControl;
            CommInfoConfigList = commInfoConfigs;
        }


        public void InputProcessMethod(CommInfo commInfo, CommData commData)
        {
            CommInfoConfig info = CommInfoConfigList.Find(t => t.TagID == commInfo.ID);
            List<CommTaskConfig> inputTaskConfig = info.CommTasks.Where(s => s.CommTagID == commInfo.ID && s.CommDataTagID == commData.ID && s.CommDataIOType == CommDataIOType.Input).ToList();
            foreach (var input in inputTaskConfig)
            {
                try
                {
                    if (string.IsNullOrEmpty(input.TaskName))
                        continue;
                    InputTaskType inputTaskType = (InputTaskType)Enum.Parse(typeof(InputTaskType), input.TaskName);
                    int tuplenum;
                    switch (inputTaskType)
                    {
                        case InputTaskType.触发流程:
                            if (input.TargetValue != null)
                            {
                                if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                                {
                                    MCControl.DoOffset();
                                }
                            }
                            else
                            {
                                LogHelper.Event_LogShow("[任务配置-输入]目标值为空", true, LogLevel.Error);
                            }
                            break;
                        case InputTaskType.输入工程名:
                            object dataName = CommStaticMethod.getCommDataValue(commData);
                            _projectName = Convert.ToString(dataName);
                            break;
                        case InputTaskType.输入产品ID:
                            object dataID = CommStaticMethod.getCommDataValue(commData);
                            _productID = Convert.ToString(dataID);
                            break;
                        case InputTaskType.加载工程:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool ret = MCControl.LoadProject(_projectName);
                                if (ret)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.工程名, _projectName);
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.加载工程完成, true);
                                }
                            }
                            break;
                        case InputTaskType.设置产品ID:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool ret = MCControl.ChangeProductID(_productID);
                                if (ret)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.产品ID, _productID);
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.设置产品ID完成, true);
                                }
                            }
                            break;
                        case InputTaskType.停止拧紧:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool ret = MCControl.StopTighten();
                                if (ret)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.停止拧紧完成, true);
                                    //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.触发流程完成, false);
                                    //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.加载工程完成, false);
                                    //CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.设置产品ID完成, false);
                                }
                            }
                            break;
                        case InputTaskType.电枪1拧紧OK:
                        case InputTaskType.电枪2拧紧OK:
                        case InputTaskType.电枪3拧紧OK:
                        case InputTaskType.电枪4拧紧OK:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                MCControl.TightenOK(tuplenum, _torque[tuplenum], _angle[tuplenum]);
                            }
                            break;
                        case InputTaskType.电枪1拧紧NG:
                        case InputTaskType.电枪2拧紧NG:
                        case InputTaskType.电枪3拧紧NG:
                        case InputTaskType.电枪4拧紧NG:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                                MCControl.TightenNG(tuplenum, _torque[tuplenum], _angle[tuplenum]);
                            }
                            break;
                        case InputTaskType.电枪1拧紧序号:
                        case InputTaskType.电枪2拧紧序号:
                        case InputTaskType.电枪3拧紧序号:
                        case InputTaskType.电枪4拧紧序号:
                            object num1 = CommStaticMethod.getCommDataValue(commData);
                            tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                            _tightenNum[tuplenum] = Convert.ToInt32(num1);
                            break;
                        case InputTaskType.电枪1切换拧紧序号:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool changeresult = MCControl.ChangeTightenID(_tightenNum[0], 0);
                                if (changeresult)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪1切换拧紧序号完成, true);
                                }
                            }
                            break;
                        case InputTaskType.电枪1扭矩:
                        case InputTaskType.电枪2扭矩:
                        case InputTaskType.电枪3扭矩:
                        case InputTaskType.电枪4扭矩:
                            object torque1 = CommStaticMethod.getCommDataValue(commData);
                            tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                            _torque[tuplenum] = Convert.ToSingle(torque1);
                            break;
                        case InputTaskType.电枪1角度:
                        case InputTaskType.电枪2角度:
                        case InputTaskType.电枪3角度:
                        case InputTaskType.电枪4角度:
                            object angle1 = CommStaticMethod.getCommDataValue(commData);
                            tuplenum = Convert.ToInt32(CommStaticMethod.ExtractGunNumberFromString(inputTaskType.ToString())) - 1;
                            _angle[tuplenum] = Convert.ToSingle(angle1);
                            break;
                        case InputTaskType.电枪2切换拧紧序号:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool changeresult = MCControl.ChangeTightenID(_tightenNum[1], 1);
                                if (changeresult)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪2切换拧紧序号完成, true);
                                }
                            }
                            break;
                        case InputTaskType.电枪3切换拧紧序号:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool changeresult = MCControl.ChangeTightenID(_tightenNum[2], 2);
                                if (changeresult)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪3切换拧紧序号完成, true);
                                }
                            }
                            break;

                        case InputTaskType.电枪4切换拧紧序号:
                            if (CommStaticMethod.CommDataValueEquals(commData, input.TargetValue))
                            {
                                bool changeresult = MCControl.ChangeTightenID(_tightenNum[3], 3);
                                if (changeresult)
                                {
                                    CommStaticMethod.WriteCommDataByTaskName(CommInfoConfigList, CommManager, OutputTaskType.电枪4切换拧紧序号完成, true);
                                }
                            }
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("通信输入解析失败" + ex.ToString(), LogLevel.Error);
                }
            }
        }

    }

    public class InputProcessor
    {
        private Dictionary<string, IInputProcess> handlers = new Dictionary<string, IInputProcess>();


        public InputProcessor(CommManager commManager, AbstractMCControl mcControl, List<CommInfoConfig> commInfoConfigs)
        {

            foreach (var item in commInfoConfigs)
            {
                try
                {
                    IInputProcess handler = item.CommType switch
                    {
                        CommProtocolType.SiemensS7Client => new S7InputProcess(commManager, mcControl, commInfoConfigs),
                        CommProtocolType.TcpServer => new TcpInputProcess(commManager, mcControl, commInfoConfigs),
                        CommProtocolType.TcpClient => new TcpInputProcess(commManager, mcControl, commInfoConfigs),
                        CommProtocolType.ModbusRtu => new S7InputProcess(commManager, mcControl, commInfoConfigs),
                        CommProtocolType.ModbusTcpClient => new S7InputProcess(commManager, mcControl, commInfoConfigs),
                        CommProtocolType.MelsecMCClient => new S7InputProcess(commManager, mcControl, commInfoConfigs),
                        _ => throw new ArgumentException("无效的通信类型", nameof(item.CommType))
                    };
                    RegisterHandler(item.CommType.ToString() + item.IP + item.Port.ToString(), handler);
                }
                catch(Exception ex)
                {
                    LogHelper.Event_LogShow("无效的通信类型", LogLevel.Error);
                }
            }
        }

        public void RegisterHandler(string commTypeAndIP, IInputProcess handler)
        {
            handlers[commTypeAndIP] = handler;
        }

        public void ProcessMessage(CommInfo commInfo, CommData commData)
        {
            string key = commInfo.CommType.ToString() + commInfo.IP + commInfo.Port.ToString();
            if (handlers.ContainsKey(key))
            {
                handlers[key].InputProcessMethod( commInfo,  commData);
            }
            else
            {
            }
        }
    }

}
