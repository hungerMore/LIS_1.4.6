using PercipioLicense;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ParamLib;
using NLog.Targets.Wrappers;

namespace TsLib
{
    public class LicenseManager
    {
        public Action<string, int,int,long,string,string>? LicenseManagerCallback { get; set; }

        LicenseInfo LicenseInfo;
        /// <summary>
        /// 判断是否在有效期内
        /// </summary>
        /// <returns></returns>
        public bool IsInExpried()
        {
            bool res = true;
            try
            {
                //无限期
                if (LicenseInfo.ExpiredTime == -1)
                {
                    return true;
                }

                if (LicenseInfo != null && Param.GetDateTimeByTicks(LicenseInfo.ExpiredTime) > DateTime.Now)
                {
                    res = true;
                }
                else
                {
                    res = false;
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
        /// 判断授权产品是否一致
        /// </summary>
        /// <param name="product"></param>
        /// <returns></returns>
        public bool IsProduct()
        {
            bool res = true;
            try
            {
                if (LicenseInfo != null)
                {
                    res = Param.ThisProduct.Equals(LicenseInfo.Product);
                }
                else
                {
                    res = false;
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }


            return res;
        }

        private (int res, string message) GetGrantResult()
        {
            int ret = 0;
            string msg = string.Empty;
            if (LicenseInfo.ErrorCode == 0)
            {
                if (!IsProduct())
                {
                    ret = -1;
                    msg = "授权产品不对应";
                    return (ret, msg);
                }

                if (!IsInExpried())
                {
                    ret = -1;
                    msg = "授权已过期";
                    return (ret, msg);
                }
            }
            else if (LicenseInfo.ErrorCode == 1)
            {
                //1
                ret = -1;
                //msg = LicenseInfo.ErrorMessage;
                msg = "License验证失败";
            }
            else if (LicenseInfo.ErrorCode == 2)
            {
                //2
                ret = -1;
                msg = "License版本错误";
            }
            else if (LicenseInfo.ErrorCode == 3)
            {
                //3
                ret = -1;
                msg = "其他错误";
            }
            else
            {
                //0x1001 0x1002 0x1004
                ret = -1;
                msg = "License授权机器不匹配";
            }

            return (ret, msg);  
        }

        /// <summary>
        /// 授权
        /// </summary>
        /// <param name="license"></param>
        /// <returns></returns>
        public (int res ,string message) Grant(string license)
        {
            int ret = 0;
            string msg = string.Empty;
            try
            {
                File.WriteAllText(Param.LicenseFilePath, license);

                //判断授权信息
                LicenseInfo = TyLicense.VerifyLicense(license);

                (ret, msg) = GetGrantResult();
            }
            catch (Exception ex)
            {
                ret = -1;
                msg = "License出错";
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }


            return (ret, msg);
        }

        /// <summary>
        /// 获取机器指纹
        /// </summary>
        /// <returns></returns>
        public string CreateMachineFingerprint()
        {
            return TyLicense.CreateMachineFingerprint();
        }

        //判断license是否有效
        public (int ret, string msg) isLicense()
        {
            int ret = 0;
            string msg = string.Empty;
            string licenseStr = string.Empty;
            try
            {
                if (!isLicenseFileExist())
                {
                    LogHelper.Event_LogShow("license文件不存在", LogLevel.Error);
                    return (-1, "license文件不存在");
                }

                licenseStr = LicenseFileRead();

                if (string.IsNullOrEmpty(licenseStr) || string.IsNullOrWhiteSpace(licenseStr))
                {
                    LogHelper.Event_LogShow("license为空", LogLevel.Error);
                    return (-1, "license为空");
                }

                LicenseInfo = TyLicense.VerifyLicense(licenseStr);

                (ret, msg) = GetGrantResult();

                if (ret == 0)
                {
                    LicenseManagerCallback?.Invoke(LicenseInfo.ErrorMessage, LicenseInfo.ErrorCode, LicenseInfo.Capcity, LicenseInfo.ExpiredTime, LicenseInfo.Product, LicenseInfo.CompanyName);
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return (ret, msg);
        }


        private bool isLicenseFileExist()
        {
            LogHelper.Event_LogShow("license file path: " + Param.LicenseFilePath);

            return File.Exists(Param.LicenseFilePath);
        }

        private string LicenseFileRead()
        {
            return File.ReadLines(Param.LicenseFilePath).FirstOrDefault();
        }
    }
}
