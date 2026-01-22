using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Collections.Generic;
using System.Globalization;

namespace IndustrialLocationSystem.UI.Converters
{
    public class IncrementConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if(value== null||value.ToString() == "")
                return value;
            if (int.TryParse(value.ToString(), out int intValue))
            {
                return (intValue + 1).ToString(); // 显示值 +1
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string strValue && int.TryParse(strValue, out int intValue))
            {
                return (intValue - 1).ToString(); // 恢复原始值
            }
            return value;
        }
    }

    public class StringToIndexConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string strValue)
            {
                if(strValue!=null&&strValue!="")
                {
                    return System.Convert.ToInt32(strValue);
                }
                return 0;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            //if (value is int index)
            //{
            //    // 根据索引返回对应的字符串
            //    return index.ToString();
            //}
            //return null; // 索引无效时返回 null
            return value;
        }
    }


    public class SelectedCalibIDConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string Value)
            {
                // -1
                return (System.Convert.ToInt32(Value) - 1).ToString();
            }
            return value;
        }
    }
}
