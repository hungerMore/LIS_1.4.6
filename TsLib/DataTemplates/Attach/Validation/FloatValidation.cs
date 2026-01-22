using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace IndustrialLocationSystem.DataTemplates.Attach.Validation
{
    public static class FloatValidation
    {
        public static (bool IsVaild, string Message) Validate(string value, string title, int min, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                (bool IsVaild, string Message) result = (false, string.Empty);

                return result;
            }

            float val;
            if (!float.TryParse(value, out val))
            {
                var msg = $"{title}:非法输入，请重新输入";
                (bool IsVaild, string Message) result = (false, msg);
                return result;
            }

            if ((float)min <= val && val <= (float)max)
            {
                (bool IsVaild, string Message) result = (true, string.Empty);
                return result;
            }
            else
            {
                var msg = $"{title}超出阈值范围({min},{max})，请重新输入";
                (bool IsVaild, string Message) result = (false, msg);
                return result;
            }
        }
    }
}
