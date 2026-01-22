using System.Collections;
using System.Text;
using IniFileSharp;

namespace ParamLib;

/// <summary>
/// 包装 <see cref="IniSharp"/> 类，使其拥有与 <see cref="John.StaSysTool"/> 相同的读写 INI 文件的方法签名
/// </summary>
public sealed class IniSysToolWrapper
{
    private readonly IniSharp iniSharp;

    /// <summary>
    /// 初始化 IniSysToolWrapper 类的新实例
    /// </summary>
    /// <param name="iniPath">INI 文件的路径</param>
    public IniSysToolWrapper(string iniPath)
    {
        iniSharp = new IniSharp(iniPath, Encoding.UTF8);
    }

    /// <summary>
    /// 向 INI 文件中写入指定的键值对
    /// </summary>
    /// <param name="section">要写入的节名称</param>
    /// <param name="key">要写入的键名称</param>
    /// <param name="value">要写入的值</param>
    public void IniWriteValue(string section, string key, string value)
    {
        iniSharp.SetValue(section, key, value);
    }

    /// <summary>
    /// 从 INI 文件中读取指定键的值
    /// </summary>
    /// <param name="section">要读取的节名称</param>
    /// <param name="key">要读取的键名称</param>
    /// <returns>读取到的值</returns>
    public string IniReadValue(string section, string key, string defaultValue = null)
    {
        // TODO: 从 INI 获取到的值或许需要执行 Trim() 方法
        try
        {
            return iniSharp.GetValue(section, key);
        }
        catch (ArgumentNullException)
        {
            // INI 文件中没有找到指定的键
            return ""; // John 中的方法在这种情况下会返回空字符串
        }
    }

    /// <summary>
    /// 删除 INI 文件中指定的键
    /// </summary>
    public void DeleteKey(string section, string key)
    {
        iniSharp.DeleteKey(section, key);
    }

    /// <summary>
    /// 删除 INI 文件中指定的节
    /// </summary>
    /// <param name="section">要删除的节名称</param>
    public void EraseSection(string section)
    {
        iniSharp.DeleteSection(section);
    }

    public IniUpdateResult? UpdateProjectIniFile(string iniFilePath, string currentIniVersion)
    {
        var projectIniFile = new IniSysToolWrapper(iniFilePath);
        var projectIniVersion = GetIniVersion(projectIniFile);

        if (!IniUpdater.NeedUpdate(projectIniVersion, currentIniVersion))
            return null;

        var projectName = projectIniFile.IniReadValue("Config", "project");
        var projectIniFolder = Directory.GetParent(iniFilePath)?.Name ?? "";
        if (projectIniFolder.Equals("TightSystem"))
            projectName = "<root>";

        if (!IniUpdater.CanUpdate(projectIniVersion))
            return new IniUpdateResult(projectName, "该项目的 INI 版本号低于 1.3.11，无法更新。");

        var updateInfo = IniUpdater.Instance.UpdateIniFile(projectIniFile);
        return new IniUpdateResult(projectName, updateInfo);
    }

    public sealed record IniUpdateResult(string ProjectName, string UpdateInfo);

    public static string GetIniVersion(IniSysToolWrapper ini)
    {
        return ini.IniReadValue("Version", "major")
            + "."
            + ini.IniReadValue("Version", "minor")
            + "."
            + ini.IniReadValue("Version", "patch");
    }

    private IEnumerable<string> GetAllSections()
    {
        return iniSharp.GetSections();
    }

    private IEnumerable<string> GetAllKeys(string section)
    {
        return iniSharp.GetKeys(section);
    }
}

public sealed class IniUpdater
{
    #region INI 文件更新类型

    /**
     * 目前仅考虑了添加节、添加键、重命名键这三种更新类型。
     * 实际上还存在修改默认值的情形，但是这种情况无法确定配置项是否应该进行修改，故暂不考虑；
     * 另外，目前、暂不存在删除节、删除键的情形，故也不考虑。
     */

    interface IModification { }

    record AddSection(string SectionName) : IModification;

    record AddKey(string SectionName, string KeyName, string Value) : IModification;

    record RenameKey(string SectionName, string OldKeyName, string NewKeyName) : IModification;

    class IniVersionModifications : IEnumerable
    {
        public string Version { get; }
        public List<IModification> Modifications { get; } = new();

        public IniVersionModifications(string version)
        {
            Version = version;
        }

        public void Add(IModification modification)
        {
            Modifications.Add(modification);
        }

        /// <summary>
        /// 获取版本更新的详细信息
        /// </summary>
        public string GetModInfo()
        {
            var sb = new StringBuilder();
            sb.Append("版本").Append(Version).AppendLine("更新内容：");
            foreach (var mod in Modifications)
            {
                switch (mod)
                {
                    case AddSection addSection:
                        sb.Append("添加节：[").Append(addSection.SectionName).AppendLine("]");
                        break;
                    case AddKey addKey:
                        sb.Append("添加键：[").Append(addKey.SectionName).Append("]: ").Append(addKey.KeyName);
                        if (!string.IsNullOrEmpty(addKey.Value))
                            sb.Append(" = ").Append(addKey.Value);
                        sb.AppendLine();
                        break;
                    case RenameKey renameKey:
                        sb.Append("重命名键：[")
                            .Append(renameKey.SectionName)
                            .Append("]: ")
                            .Append(renameKey.OldKeyName)
                            .Append(" -> ")
                            .Append(renameKey.NewKeyName)
                            .AppendLine();
                        break;
                }
            }
            return sb.ToString();
        }

        public IEnumerator GetEnumerator() => Modifications.GetEnumerator();
    }

    #endregion

    /// <summary>
    /// 从小到大排列的从 1.3.11 开始的版本至当前最新版本的更新内容
    /// </summary>
    IReadOnlyList<IniVersionModifications> Modifications { get; }

    public static IniUpdater Instance { get; } = new();

    internal IniUpdater()
    {
        Modifications = new List<IniVersionModifications>
        {
            new("1.3.11") { new AddKey("Config", "IsPreWorkModeActive", "False") },
            new("1.3.13")
            {
                new AddSection("Save"),
                new AddKey("Save", "IsSaveTighteningImage", "False"),
                new AddKey("Save", "IsAutoSave", "False"),
                new AddKey("Save", "SaveDays", "3"),
                new AddSection("GunInteractive"),
                new AddKey("GunInteractive", "GunDoOffset", "True"),
            },
            new("1.3.15") { new AddKey("Config", "IsImagePositionBox", "False") },
            new("1.3.17") { new RenameKey("Config", "bScreen", "hasProjector") },
            new("1.3.19") { new AddKey("Config", "TiltDetect", "False"), new AddKey("Config", "TiltThreshold", "45") },
            new("1.3.20") { new AddKey("Config", "ShowCameraStatus", "False") },
            new("1.3.21") { new AddKey("MainPageMenu", "menu7ShowFlag", "True") },
            new("1.3.22") { new AddKey("Config", "IsDeviationDebugActive", "False") },
        };
    }

    /// <summary>
    /// 判断某个项目的 INI 文件是否需要更新。如果项目版本号小于当前软件对应的版本号，则返回 True
    /// </summary>
    public static bool NeedUpdate(string projectVersion, string currentVersion)
    {
        return new Version(projectVersion) < new Version(currentVersion);
    }

    /// <summary>
    /// 判断一个 INI 文件是否可以更新（INI 版本号需要 ≥ 1.3.1）
    /// </summary>
    public static bool CanUpdate(string projectVersion)
    {
        return new Version(projectVersion) >= new Version(Param.IniMinVersion);
    }

    IEnumerable<IniVersionModifications> GetUpdateModifications(string projectVersion)
    {
        var projectVer = new Version(projectVersion);
        foreach (var mod in Modifications)
        {
            if (projectVer < new Version(mod.Version))
                yield return mod;
        }
    }

    /// <summary>
    /// 更新给定项目的 INI 文件到目前软件的最新版本
    /// </summary>
    /// <param name="projectIniFile">给定项目的 INI 文件</param>
    public string UpdateIniFile(IniSysToolWrapper projectIniFile)
    {
        var projectVersion = IniSysToolWrapper.GetIniVersion(projectIniFile);
        var sb = new StringBuilder();
        foreach (var versionMods in GetUpdateModifications(projectVersion))
        {
            foreach (var mod in versionMods.Modifications)
            {
                switch (mod)
                {
                    case AddSection:
                        // 添加节暂时没有对应方法，不过目前所有添加节的更新都会在这一节新增键，并且会自动创建节，故不需要考虑
                        continue;
                    case AddKey addKey:
                        projectIniFile.IniWriteValue(addKey.SectionName, addKey.KeyName, addKey.Value);
                        break;
                    case RenameKey renameKey:
                        var value = projectIniFile.IniReadValue(renameKey.SectionName, renameKey.OldKeyName);
                        projectIniFile.IniWriteValue(renameKey.SectionName, renameKey.NewKeyName, value);
                        projectIniFile.DeleteKey(renameKey.SectionName, renameKey.OldKeyName);
                        break;
                }
            }
            sb.AppendLine(versionMods.GetModInfo());
        }
        // 更新版本号
        var currentVersionSplits = Param.IniVersion.Split('.');
        projectIniFile.IniWriteValue("Version", "major", currentVersionSplits[0]);
        projectIniFile.IniWriteValue("Version", "minor", currentVersionSplits[1]);
        projectIniFile.IniWriteValue("Version", "patch", currentVersionSplits[2]);
        return sb.ToString().TrimEnd();
    }
}
