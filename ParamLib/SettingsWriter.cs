using Microsoft.Extensions.Configuration;
using ParamLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParamLib
{
    public static class SettingsWriter
    {
        public static IConfigurationRoot GetConfiguration()
        {
            var destPath = Param.configPath + "\\appsetting.json";

            var sourcePath = Directory.GetCurrentDirectory() + "\\appsetting.json";

            if (!File.Exists(destPath))
            {
                File.Copy(sourcePath, destPath);
            }
            else
            {
                MergeJsonFiles(sourcePath, destPath);
            }

            var builder = new ConfigurationBuilder()
               .SetBasePath(Param.configPath)
               .AddJsonFile("appsetting.json", optional: false, reloadOnChange: true);

            return builder.Build();
        }

        //修改appsettings.json
        public static void AddOrUpdateAppSetting<T>(string sectionPathKey, T value)
        {
            try
            {
                var filePath = Path.Combine(Param.configPath, "appsetting.json");
                string json = File.ReadAllText(filePath);
                dynamic jsonObj = Newtonsoft.Json.JsonConvert.DeserializeObject(json);

                SetValueRecursively(sectionPathKey, jsonObj, value);

                string output = Newtonsoft.Json.JsonConvert.SerializeObject(jsonObj, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(filePath, output);

            }
            catch (Exception ex)
            {
                //LogHelper.Event_LogShow("启动异常：" + ex, LogLevel.Error); //调用TsLib库
            }
        }

        private static void SetValueRecursively<T>(string sectionPathKey, dynamic jsonObj, T value)
        {
            var remainingSections = sectionPathKey.Split(":", 2);

            var currentSection = remainingSections[0];
            if (remainingSections.Length > 1)
            {
                var nextSection = remainingSections[1];
                SetValueRecursively(nextSection, jsonObj[currentSection], value);
            }
            else
            {
                jsonObj[currentSection] = value;
            }
        }

        public static void MergeJsonFiles(string defaultFilePath, string targetFilePath)
        {
            string defaultJson = File.ReadAllText(defaultFilePath);
            dynamic defaultObj = Newtonsoft.Json.JsonConvert.DeserializeObject(defaultJson);

            string targetJson = File.ReadAllText(targetFilePath);
            dynamic targetObj = Newtonsoft.Json.JsonConvert.DeserializeObject(targetJson);

            MergeRecursively(defaultObj, targetObj);

            string outputJson = Newtonsoft.Json.JsonConvert.SerializeObject(targetObj, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(targetFilePath, outputJson);
        }

        private static void MergeRecursively(dynamic source, dynamic destination)
        {
            foreach (var property in source)
            {
                var propertyName = property.Name;

                if (destination[propertyName] == null)
                {
                    destination[propertyName] = property.Value;
                }
                else if (property.Value is Newtonsoft.Json.Linq.JObject)
                {
                    MergeRecursively(property.Value, destination[propertyName]);
                }
            }
        }
    }
}
