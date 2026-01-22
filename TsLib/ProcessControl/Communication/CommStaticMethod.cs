using DynamicExpresso;
using ParamLib;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Text.RegularExpressions;
using TsLib.ProcessControl.Communication.Protocol;
using TsLib.ProcessControl.Setting;
using System.Net;
using NPOI.SS.Formula.Functions;
using NPOI.XSSF.Streaming.Values;
using static Org.BouncyCastle.Math.EC.ECCurve;
using SqlSugar;

namespace TsLib.ProcessControl.Communication
{
    public static class CommStaticMethod
    {
        public static bool CommDataValueEquals(CommData commData, object value)
        {
            try
            {
                if (commData is CommBool commBool)
                    return commBool.Value == (bool)value;
                else if (commData is CommInt commInt)
                    return commInt.Value == (int)value;
                else if (commData is CommFloat commFloat)
                    return commFloat.Value == (float)value;
                else if (commData is CommDouble commDouble)
                    return commDouble.Value == (double)value;
                else if (commData is CommString commString)
                    return commString.Value == (string)value;
                else
                    return false;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow($"值类型转换出错：{ex.ToString()}", true, LogLevel.Error);
                return false;
            }
        }

        public static object getCommDataValue(CommData commData)
        {
            if (commData is CommBool commBool)
                return commBool.Value;
            else if (commData is CommInt commInt)
                return commInt.Value;
            else if (commData is CommFloat commFloat)
                return commFloat.Value;
            else if (commData is CommDouble commDouble)
                return commDouble.Value;
            else if (commData is CommString commString)
                return commString.Value;
            else
                return null;
        }

        public static object getCommDataOldValue(CommData commData)
        {
            if (commData is CommBool commBool)
                return commBool.OldValue;
            else if (commData is CommInt commInt)
                return commInt.OldValue;
            else if (commData is CommFloat commFloat)
                return commFloat.OldValue;
            else if (commData is CommDouble commDouble)
                return commDouble.OldValue;
            else if (commData is CommString commString)
                return commString.OldValue;
            else
                return null;
        }

        public static CommData GetCommDataFromID(List<CommInfoConfig> commInfoConfigs, int commId, int commDataId, CommDataIOType commDataIOType, object value)
        {
            CommInfoConfig commInfoConfig = commInfoConfigs.Where(s => s.TagID == commId).FirstOrDefault();
            if (commInfoConfig != null)
            {
                CommDataConfig commDataConfig = commInfoConfig.CommDatas.Where(s => s.TagID == commDataId && s.CommDataIOType == commDataIOType).FirstOrDefault();
                if (commDataConfig != null)
                {
                    return CommFactory.CreateCommData(commDataConfig.Address, commDataConfig.CommDataType, value,commDataConfig.Length);
                }
                else
                {
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        public static async void WriteCommDataByTaskName(List<CommInfoConfig> commInfoConfigs, CommManager commManager, OutputTaskType outputTaskType, object value = null)
        {
            foreach (var item in commInfoConfigs)
            {
                List<CommTaskConfig> outputTaskConfig = item.CommTasks.Where(s => s.CommDataIOType == CommDataIOType.Output && s.TaskName == outputTaskType.ToString()).ToList();
                foreach (var output in outputTaskConfig)
                {

                    object result = new object();
                    AbstractComm comm = commManager.GetCommByID(output.CommTagID);
                    /*
                    if (output.TargetValue == "" || output.TargetValue == null)
                    {
                        result = value;
                    }
                    else if (bool.TryParse(output.TargetValue.ToString(), out bool targetBool))                                 // s7
                    {
                        try
                        {
                            if (bool.TryParse(value.ToString(), out bool b_value))
                            {
                                result = targetBool ? value : !b_value;
                            }
                            else
                            {
                                LogHelper.Event_LogShow("目标值设置错误: 无法解析 'value' 的布尔值", LogLevel.Error);
                            }
                        }
                        catch (Exception ex)
                        {
                            LogHelper.Event_LogShow($"目标值设置错误: {ex.Message}", LogLevel.Error);
                        }
                    }
                    else if (output.TargetValue.ToString().Contains("[value]"))                                                 //tcp
                    {
                        try
                        {
                            result = output.TargetValue.ToString().Replace("[value]", value.ToString());
                        }
                        catch (Exception ex)
                        {
                            LogHelper.Event_LogShow("通信输出[value]替换出错", LogLevel.Error);
                        }
                    }
                    else if (output.TargetValue.ToString().Contains("value"))                                               //tcp
                    {
                        string evaluatedExpression = output.TargetValue.ToString().Replace("value", value.ToString().ToLower());

                        // 动态求值表达式
                        try
                        {
                            var interpreter = new Interpreter();

                            result = interpreter.Eval(evaluatedExpression);
                            //result = await Microsoft.CodeAnalysis.CSharp.Scripting.CSharpScript.EvaluateAsync<object>(evaluatedExpression, ScriptOptions.Default);
                        }
                        catch (Exception ex)
                        {
                            LogHelper.Event_LogShow("通信输出表达式编译错误", LogLevel.Error);
                        }
                    }
                    else if(output.B_SetTargetValue)
                    {
                        result = output.TargetValue;
                    }
                    else
                    {
                        result = value;
                    }
                    */
                    var res = CalWriteResult(output.TargetValue, value, output.B_SetTargetValue);
                    if(res.issUCCESS)
                    {
                        result = res.result;
                    }
                    else
                    {
                        return;
                    }
                    CommData data = GetCommDataFromID(commInfoConfigs, output.CommTagID, output.CommDataTagID, CommDataIOType.Output, result);

                    if (comm != null)
                    {
                        if (comm.IsConnected)
                        {
                            comm.WriteValue(data);
                        }
                    }
                }
            }
        }
        //随意的值
        public static object GetDefaultCommDatValue( string commDataTypeString)
        {
            try
            {
                CommDataType commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataTypeString);
                switch (commDataType)
                {
                    case CommDataType.CommBool:
                        return true;
                    case CommDataType.CommInt:
                        return default(int);
                    case CommDataType.CommFloat:
                        return default(float);
                    case CommDataType.CommDouble:
                        return default(double);
                    case CommDataType.CommString:
                        return "A";
                    default:
                        return null;
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString() + commDataTypeString, LogLevel.Error);
                return null;
            }
        }

        public static (bool issUCCESS,Object result) CalWriteResult(object? TargetValue,object value, bool B_SetTargetValue)
        {
            object result = new object();
            string target;
            if (TargetValue == "" || TargetValue == null)
            {
                result = value;
                return (true, value);
            }
            else
            {
                target = TargetValue.ToString();
            }
            if (bool.TryParse(target, out bool targetBool))                                 // s7
            {
                try
                {
                    if (bool.TryParse(value.ToString(), out bool b_value))
                    {
                        result = targetBool ? value : !b_value;
                    }
                    else
                    {
                        LogHelper.Event_LogShow("目标值设置错误: 无法解析 'value' 的布尔值", LogLevel.Error);
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow($"目标值设置错误: {ex.Message}", LogLevel.Error);
                    return (false, "");
                }
            }
            else if (TargetValue.ToString().Contains("[value]"))                                                 //tcp
            {
                try
                {
                    result = TargetValue.ToString().Replace("[value]", value.ToString());
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("通信输出[value]替换出错", LogLevel.Error);
                    return (false, "");
                }
            }
            else if (TargetValue.ToString().Contains("value"))                                               //tcp
            {
                //string evaluatedExpression =TargetValue.ToString().Replace("value", value.ToString().ToLower());
                string evaluatedExpression = target;
                // 动态求值表达式
                try
                {
                    var interpreter = new Interpreter();
                    interpreter.SetVariable("value", value);
                    result = interpreter.Eval(evaluatedExpression);
                    
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShow("通信输出表达式编译错误", LogLevel.Error);
                    return (false, "");
                }
            }
            else if (B_SetTargetValue)
            {
                result = TargetValue;
            }
            else
            {
                result = value;
            }
            return (true, result);
        }

        public static (bool isSuccess, object result) CheckExpression(object? TargetValue,string taskName,bool isCommBool)
        {
            
            var type = CommStaticMethod.GetEnumTypeName<OutputTaskType>(taskName);
            object value = GetDefaultCommDatValue(type);

            if (isCommBool)
            {
                if(!(TargetValue==null||TargetValue==""))
                {
                    bool r = bool.TryParse(TargetValue.ToString(),out _);
                    return (r, TargetValue);
                }
            }

            bool B_SetTargetValue= CommStaticMethod.GetIsTargetValueEditable<OutputTaskType>(type, taskName);

            var res = CalWriteResult(TargetValue, value, B_SetTargetValue);
            return res;
        }

        public static string ExtractGunNumberFromString(string input)
        {
            var match = Regex.Match(input, @"电枪(\d+)");
            return match.Success ? match.Groups[1].Value : string.Empty;
        }

        public static List<string> CommTypeList
        {
            get => Enum.GetNames(typeof(CommProtocolType)).ToList();
        }

        public static List<string> CommDataTypeList
        {
            get => Enum.GetNames(typeof(CommDataType)).ToList();
        }

        public static string[] GetEnumValuesByType<TEum>(string typeName) where TEum : Enum
        {
            return Enum.GetValues(typeof(TEum))
                  .Cast<TEum>()
                  .Where(t => GetEnumType(t) == typeName)
                  .Select(t => t.ToString())
                  .ToArray();
        }

        private static string GetEnumType(Enum value)
        {
            var attribute = value.GetType()
                .GetField(value.ToString())
                .GetCustomAttributes(typeof(EnumTypeAttribute), false)
                .FirstOrDefault() as EnumTypeAttribute;

            return attribute?.Type;
        }

        public static bool GetIsLenthEditable<TEum>(string enumValue, string externalKey) where TEum : Enum
        {
            try
            {
                var memberInfo = typeof(TEum).GetMember(enumValue)[0];

                var attributes = memberInfo.GetCustomAttributes(typeof(IsLenthEditableAttribute), false) as IsLenthEditableAttribute[];
                foreach (var attr in attributes)
                {
                    if (attr.Key == externalKey)
                    {
                        return attr.Type;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        public static bool GetIsLenthEditable(string commType, string dataType)
        {
            try
            {
                if (commType == CommProtocolType.TcpServer.ToString() || commType == CommProtocolType.TcpClient.ToString())
                {
                    return false;
                }
                else if(dataType== "CommString")
                {
                    return true;
                }
                return false;
            }
            catch (Exception)
            {
            }
            return false;
        }
        public static string GetEnumTypeName<T>(string enumText) where T : Enum
        {
            var type = typeof(T);
            var memberInfos = type.GetMember(enumText);
            if (memberInfos != null && memberInfos.Length > 0)
            {
                var enumValueMemberInfo = memberInfos.FirstOrDefault();
                var attribute = enumValueMemberInfo.GetCustomAttribute<EnumTypeAttribute>();
                if (attribute != null)
                {
                    return attribute.Type;
                }
            }
            return null;
        }

        public static bool GetIsTargetValueEditable<TEum>(string commType, string enumValue=null, string dataType=null) where TEum : Enum
        {
            if(Param.ScriptInputSwitch&&(typeof(TEum).Name == "InputTaskType"))
            { return false; }
            if(commType == CommProtocolType.TcpServer.ToString() || commType == CommProtocolType.TcpClient.ToString())
            {
                return true;
            }
            else if (dataType != null)
            {
                if(dataType== "CommBool")
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else if(GetEnumTypeName<TEum>(enumValue) != "CommBool")
            {
                return false;
            }
            else
            {
                return true;
            }
        }

        public static void AddRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
        {
            foreach (var item in items)
            {
                collection.Add(item);
            }
        }

        public static int GetCommDataLength(CommDataType commDataType)
        {
            switch (commDataType)
            {
                case CommDataType.CommBool:
                    return 1;
                case CommDataType.CommInt:
                    return 4;
                case CommDataType.CommFloat:
                    return 4;
                case CommDataType.CommDouble:
                    return 8;
                case CommDataType.CommString:
                    return 0;
                default:
                    return 0;
            }
        }


        public static void CopyParentPropertiesToChild<T1, T2>(T1 parent, T2 child)
        {
            foreach (PropertyInfo property in parent.GetType().GetProperties())
            {
                PropertyInfo childProperty = child.GetType().GetProperty(property.Name);
                if (childProperty != null && childProperty.CanWrite)
                {
                    childProperty.SetValue(child, property.GetValue(parent));
                }
            }
        }

        public static ObservableCollection<string> GetTaskNameList(string commType, string commDataType, CommDataIOType commDataIOType)
        {
            ObservableCollection<string> list = new ObservableCollection<string>();
            if (commType == CommProtocolType.TcpServer.ToString() || commType == CommProtocolType.TcpClient.ToString())
            {
                if (commDataIOType == CommDataIOType.Input)
                {
                    list.AddRange(Enum.GetNames(typeof(InputTaskType)).ToArray());
                }
                else if (commDataIOType == CommDataIOType.Output)
                {
                    list.AddRange(Enum.GetNames(typeof(OutputTaskType)).ToArray());
                }
            }
            else
            {
                if (commDataIOType == CommDataIOType.Input && commDataType != null)
                {
                    list.AddRange(CommStaticMethod.GetEnumValuesByType<InputTaskType>(commDataType.ToString()));
                }
                else if (commDataIOType == CommDataIOType.Output && commDataType != null)
                {
                    list.AddRange(CommStaticMethod.GetEnumValuesByType<OutputTaskType>(commDataType.ToString()));
                }
            }
            return list;
        }

        public static object GetTargetValue(string value, string commDataTypeString)
        {
            try
            {
                CommDataType commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataTypeString);
                if (string.IsNullOrEmpty(value))
                {
                    switch (commDataType)
                    {
                        case CommDataType.CommBool:
                            return true;
                        case CommDataType.CommInt:
                            return default(int);
                        case CommDataType.CommFloat:
                            return default(float);
                        case CommDataType.CommDouble:
                            return default(double);
                        case CommDataType.CommString:
                            return string.Empty;
                        default:
                            return null;
                    }
                }
                switch (commDataType)
                {
                    case CommDataType.CommBool:
                        return Convert.ToBoolean(value);
                    case CommDataType.CommInt:
                        return Convert.ToInt32(value);
                    case CommDataType.CommFloat:
                        return Convert.ToSingle(value);
                    case CommDataType.CommDouble:
                        return Convert.ToDouble(value);
                    case CommDataType.CommString:
                        return Convert.ToString(value);
                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString() + commDataTypeString, LogLevel.Error);
                return null;
            }
        }


        public static bool CheckIP(string commType,string ip)
        {
            switch (commType)
            {
                //case CommProtocolType.ModbusTcpClient:
                //    return new ModbusTcpClientComm(commInfo);
                case "TcpClient":
                case "TcpServer":
                case "SiemensS7Client":
                case "ModbusTcpClient":
                case "MelsecMCClient":
                    {
                        string pattern = @"^((25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$";
                        Regex regex = new Regex(pattern);
                        return regex.IsMatch(ip);
                    }
                case "ModbusRtu":
                    {
                        if (Regex.IsMatch(ip, "^COM\\d+$"))
                        {
                            return true;
                        }

                        return false;
                    }
                default:
                    return true;
            }
        }

        public static bool CheckHeartBeatAddress(string commType, string heartBeat)
        {
            try
            {
                switch (commType)
                {
                    case "TcpClient":
                    case "TcpServer":
                        {
                            string pattern = @"^((25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$";
                            Regex regex = new Regex(pattern);
                            return regex.IsMatch(heartBeat);
                        }
                    case "SiemensS7Client":
                        {
                            int index = heartBeat.IndexOf("DB");
                            int length = heartBeat.Length;

                            if (index == 0 && length > 2)
                            {
                                return true;
                            }
                            else
                            {
                                return false;
                            }
                        }
                    case "ModbusTcpClient":
                    case "ModbusRtu":
                        {
                            if (heartBeat.Contains("x="))
                            {
                                string[] arr = heartBeat.Split(';');
                                if (arr.Length == 2 && int.TryParse(arr[1], out _))
                                {
                                    return true;
                                }
                                return false;
                            }
                            else
                            {
                                if (int.TryParse(heartBeat, out _))
                                {
                                    return true;
                                }
                                return false;
                            }
                        }
                    case "MelsecMCClient":
                        {
                            string pattern = @"^[a-zA-Z][0-9]+$";

                            bool isValid = Regex.IsMatch(heartBeat, pattern);

                            if (isValid)
                            {
                                return true;
                            }
                            else
                            {
                                return false;
                            }
                        }
                    default:return true;
                }
            }
            catch (Exception)
            {

                return false;
            }
        }
    }
}
