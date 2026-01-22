using Microsoft.CodeAnalysis;
using NetTaste;
using Org.BouncyCastle.Asn1.Cmp;
using ParamLib;
using System.Reflection;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.CSharpScript;
using TsLib.ProcessControl.MCControl;
using TsLib.ProcessControl.Setting;
using static System.Net.Mime.MediaTypeNames;


namespace TsLib.ProcessControl.Process
{
    public class ProcessController
    {
        private static readonly object _lockpad = new object();

        private static ProcessController _instance = null;

        private GeneralMCControl _generalMCControl;

        private List<CommInfoConfig> _commInfoConfigs;

        private CommManager _commManager;

        public CommManager CommManager
        { get { return _commManager; } }

        private StandardProcess _standardProcess;

        public IProcess _customProcess;

        private bool _isRunning = false;

        public static string scriptCode;
        public static bool debugBuild = false;
        public HashSet<string> referenceAssembies = new HashSet<string>();

        public string ErrorMsg = "";
        public Task StartOrStopTask;

        private ProcessController()
        {
            try
            {
                string filePath = Param.configPath + "\\ReferenceAssembies.txt";
                if (File.Exists(filePath))
                {
                    string[] lines = File.ReadAllLines(filePath);
                    referenceAssembies.UnionWith(lines);
                    foreach(var assembly in referenceAssembies)
                    {
                        if(File.Exists(assembly))
                        Assembly.LoadFrom(assembly);
                    }
                }
            }
            catch(Exception ex)
            {
                LogHelper.Event_LogShowComm(ex.ToString(), LogLevel.Error);
            }
        }

        public static ProcessController GetInstance()
        {
            lock (_lockpad)
            {
                if (_instance == null)
                {
                    _instance = new ProcessController();
                }
            }
            return _instance;
        }

        public void Initial(MainControl mc)
        {
            ErrorMsg = "";

            InitialConfig();

            InitialComm();

            _generalMCControl = new GeneralMCControl(mc);
            _generalMCControl.Initial();

            InitialScript();

            _standardProcess = new StandardProcess();
            _standardProcess.Initial(_commManager, _generalMCControl, _commInfoConfigs);
        }

        private void InitialConfig()
        {
            try
            {
                _commInfoConfigs = SettingsHelper.GetCommSettings();
                foreach (var config in _commInfoConfigs)
                {
                    foreach (var item in config.CommTasks)
                    {
                        if(item.CommDataIOType==CommDataIOType.Output)
                        item.B_SetTargetValue= CommStaticMethod.GetIsTargetValueEditable<OutputTaskType>(config.CommType.ToString(), item.TaskName);
                    }
                }
                //_taskConfigs = SettingsHelper.GetTaskSettings();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShowComm(ex.ToString(), LogLevel.Error);
            }   
        }

        private void InitialComm()
        {
            try
            {
                _commManager = new CommManager();
                List<CommInfo> commInfos = new List<CommInfo>();

                foreach (var item in _commInfoConfigs)
                {
                    commInfos.Add(new CommInfo()
                    {
                        ID = item.TagID,
                        IP = item.IP,
                        Port = item.Port,
                        CommType = item.CommType
                    });
                }

                _commManager.ConnectStateChangedEvent += _commManager_ConnectStateChangedEvent;
                _commManager.Initial(commInfos);

                for (int i = 0; i < _commInfoConfigs.Count; i++)
                {
                    if (_commInfoConfigs[i].IsHeartBeatOpen)
                    {
                        CommBool commBool = new CommBool(0, _commInfoConfigs[i].HeartBeatAddress);
                        _commManager.GetCommByIndex(i)?.StartHeartBeatThread(commBool, 500);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShowComm(ex.ToString(), LogLevel.Error);
            }
        }

        private void _commManager_ConnectStateChangedEvent(CommInfo info, bool isConnected, string message = null)
        {
            LogLevel logLevel = isConnected ? LogLevel.Info : LogLevel.Error;

            LogHelper.Event_LogShowComm($"通信ID: {info.ID}, 类型:{info.CommType.ToString()}，IP:{info.IP}, 端口:{info.Port}, 连接状态: {isConnected}, 信息：{message}", true, logLevel);
        }

        private void InitialScript()
        {
            try
            {
                if (!File.Exists(Param.scriptFile))
                {
                    File.Copy(Param.scriptFileSrc, Param.scriptFile);
                    LogHelper.Event_LogShow("脚本文件不存在，启用默认脚本", LogLevel.Warn);
                }

                string scriptCode = File.ReadAllText(Param.scriptFile);

                List<Diagnostic> issues;

                _customProcess = CSharpScriptBuilder.BuildCSharpScript(scriptCode, referenceAssembies, out issues,debugBuild);
                if (_customProcess == null)
                {
                    foreach (Diagnostic diagnostic in issues)
                    {
                        LogHelper.Event_LogShow($"编译脚本报错：{diagnostic.ToString()}", true, LogLevel.Error);                     
                    }

                    ErrorMsg = "ERROR_COMPILE_FAILED";

                    return;
                }

                _customProcess.Initial(_commManager, _generalMCControl, _commInfoConfigs);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        public void Start()
        {
            if (!_isRunning)
            {
                try
                {
                    
                    _commManager.SignalChangedEvent += _commManager_SignalChangedEvent;

                    Dictionary<CommInfo, List<CommData>> dicComms = new Dictionary<CommInfo, List<CommData>>();

                    for (int i = 0; i < _commInfoConfigs.Count; i++)
                    {
                        List<CommData> commDatas = new List<CommData>();

                        foreach (var item in _commInfoConfigs[i].CommDatas)
                        {
                            if (item.CommDataIOType == CommDataIOType.Input)
                            {
                                CommData commData = CommFactory.CreateCommData(item.CommDataType);

                                commData.ID = item.TagID;
                                commData.Address = item.Address;
                                commData.Length = item.Length;

                                commDatas.Add(commData);
                            }
                        }

                        var commu = _commManager.GetCommByIndex(i);

                        if (commu != null)
                        {
                            dicComms.Add(commu.Info, commDatas);
                        }
                    }

                    _commManager.StartSignalScanThreads(dicComms);
                    _isRunning = true;
                }
                catch
                {
                    LogHelper.Event_LogShowComm("通讯初始化报错，请检测通讯设置!", true, LogLevel.Error);
                }
            }
        }

        private void _commManager_SignalChangedEvent(CommInfo commInfo, CommData commData)
        {
            LogHelper.Event_LogShowComm($"[通信ID: {commInfo.ID}, IP地址: {commInfo.IP}, 端口号: {commInfo.Port}, 类型: {commInfo.CommType.ToString()}]  " +
                                    $"新数据ID: {commData.ID}, 地址: {commData.Address}, 新数据: {CommStaticMethod.getCommDataValue(commData)}, 旧数据: {CommStaticMethod.getCommDataOldValue(commData)}", true, LogLevel.Info);
            try
            {
                CommInfoConfig info = _commInfoConfigs.Find(t => t.TagID == commInfo.ID);
                int count = info.CommTasks.Count(s => s.CommTagID == commInfo.ID && s.CommDataTagID == commData.ID && s.CommDataIOType == CommDataIOType.Input);
                if (!Param.ScriptInputSwitch)
                    _standardProcess?.Process(commInfo, commData);
                else
                    _customProcess?.Process(commInfo, commData);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShowComm($"处理流程报错：{ex.ToString()}", true, LogLevel.Error);
            }
        }

        public void Stop()
        {
            if (_isRunning)
            {
                _commManager.SignalChangedEvent -= _commManager_SignalChangedEvent;
                _commManager.StopSignalScanThreads();
                _isRunning = false;
            }
        }

        public void UnInitial()
        {
            if (_commManager != null)
            {
                _commManager.ConnectStateChangedEvent -= _commManager_ConnectStateChangedEvent;
                for (int i = 0; i < _commInfoConfigs.Count; i++)
                {
                    if (_commInfoConfigs[i].IsHeartBeatOpen)
                    {
                        _commManager.GetCommByIndex(i)?.StopHeartBeatThread();
                    }
                }
                _commManager.UnInitial();
            }

            if(_standardProcess!=null)
                _standardProcess.UnInitial();

            if(_customProcess!=null)
            {

                _customProcess.UnInitial();
                _customProcess = null;
            }

            if (_generalMCControl!=null)
                _generalMCControl.UnInitial();
        }

        public string GetError()
        {
            return ErrorMsg;
        }
    }
}
