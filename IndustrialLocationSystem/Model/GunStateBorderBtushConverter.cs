using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Windows.System.Profile;
using ParamLib;
//using TsLib;  //不需要了

namespace IndustrialLocationSystem.Model
{

    public class GunStateBorderBrushMultConverter : System.Windows.Data.IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length > 0)
            {
                foreach (var item in values)
                {
                    if (String.Equals(item.ToString(), "NG"))
                    {
                        return Brushes.Red;
                    }
                }
            }
            return Brushes.Green;

        }


        object[] IMultiValueConverter.ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return null;
        }
    }

    public class GunStateBorderBrushConverter2 : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values[1] != null && String.Equals(values[1].ToString(), "NG"))
            {
                if(values[0].ToString() == "0")
                {
                    return Brushes.Red;
                }
                else if (values[0].ToString() == "-1")
                {
                    return Brushes.Yellow;
                }
                else if (values[0].ToString() == "-2")
                {
                    return Brushes.Blue;
                }
                return Brushes.Red;
            }
            else if (values[1] != null && String.Equals(values[1].ToString(), "OK"))
            {
                return Brushes.Green;

            }
            else if (values[1] != null && String.Equals(values[1].ToString(), "Wait"))
            {
                if (parameter != null && bool.Parse(parameter.ToString()))
                    return Binding.DoNothing;
                else
                    return (System.Windows.Media.Brush)Application.Current.FindResource("GunControlWaitStateBackground");

            }
            return Brushes.White;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return new object[] { Binding.DoNothing,Binding.DoNothing};
        }
    }

    public class GunStateBorderBrushConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value != null && String.Equals(value.ToString(), "NG"))
            {
                if (parameter == "-1")
                {
                    return Brushes.Yellow;
                }
                return Brushes.Red;
            }
            else if (value != null && String.Equals(value.ToString(), "OK"))
            {
                return Brushes.Green;

            }
            else if (value != null && String.Equals(value.ToString(), "Wait"))
            {
                if (parameter != null && bool.Parse(parameter.ToString()))
                    return Binding.DoNothing;
                else
                    return (System.Windows.Media.Brush)Application.Current.FindResource("GunControlWaitStateBackground");

            }
            return Brushes.White;

        }

        public object? ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    public class HalfParamConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double)
            {
                double d = (double)value /(Param.GunStateShowNum*2)  - 20;
                if (d < 80) d = 80;
                return d;
            }

            if (value is int)
            {
                int k=(int)value / (Param.GunStateShowNum * 2) - 20;
                if (k < 80) k = 80;
                return k;
            }

            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    public class GunStateForegroundConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value != null && String.Equals(value.ToString(), "Wait"))
            {
                if (parameter != null && bool.Parse(parameter.ToString()))
                    return Binding.DoNothing;
                else
                    return Brushes.Black;
            }

            return Brushes.White;

        }

        public object? ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
            => Binding.DoNothing;
    }

    public class LogControlForegroundConverter : System.Windows.Data.IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values != null && values.Length > 1 && values.FirstOrDefault() != null && values.LastOrDefault() != null)
            {
                string? value = values.FirstOrDefault().ToString();
                bool isHighLight = bool.Parse(values.LastOrDefault().ToString());
                if (!string.IsNullOrEmpty(value) && string.Equals(value.ToString(), "Info") && isHighLight)
                {
                    return Brushes.Blue;

                }
                else if (!string.IsNullOrEmpty(value) && string.Equals(value.ToString(), "Error"))
                {
                    return Brushes.Red;
                }
                else if (!string.IsNullOrEmpty(value) && string.Equals(value.ToString(), "Warn"))
                {
                    return Brushes.Orange;
                }

            }


            return (System.Windows.Media.Brush)Application.Current.FindResource("Button.Static.Foreground"); ;

        }

        object[] IMultiValueConverter.ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return null;
        }
    }

}
