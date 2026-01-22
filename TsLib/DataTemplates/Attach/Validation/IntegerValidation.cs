using NPOI.SS.Formula.Functions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace IndustrialLocationSystem.DataTemplates.Attach.Validation
{
    public static class IntegerValidation
    {
        public static (bool IsVaild, string Message) Validate(string value, string title, int min, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                (bool IsVaild, string Message) result = (false, string.Empty);

                return result;
            }

            Regex regex = new Regex("[^0-9]+");
            if (regex.IsMatch(value) || String.IsNullOrEmpty(value))
            {
                if (value != "-1" || min != -1)
                {
                    var msg = $"{title}:非法输入，请重新输入";

                    (bool IsVaild, string Message) result = (false, msg);

                    return result;
                }
            }

            int val;
            if (!int.TryParse(value, out val))
            {
                var msg = $"{title}({min},{max}),请重新输入";

                (bool IsVaild, string Message) result = (false, msg);

                return result;
            }

            if (min <= val && val <= max)
            {
                (bool IsVaild, string Message) result = (true, string.Empty);

                return result;
            }
            else
            {
                var msg = $"{title}({min},{max}),请重新输入";

                (bool IsVaild, string Message) result = (false, msg);

                return result;
            }

        }
    }
}
