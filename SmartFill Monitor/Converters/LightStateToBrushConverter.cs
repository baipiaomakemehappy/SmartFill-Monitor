using SmartFill_Monitor.Models;
using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace SmartFill_Monitor.Converters
{
    public class LightStateToBrushConverter : IValueConverter
    {
        private static readonly Color OffColor = Color.FromRgb(60, 60, 60);     // 深灰
        private static readonly Color GreenColor = Color.FromRgb(0, 255, 0);    // 亮绿
        private static readonly Color YellowColor = Color.FromRgb(255, 255, 0); // 亮黄
        private static readonly Color RedColor = Color.FromRgb(255, 0, 0);      // 亮红

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {

           var state = value is LightState ls ? ls :LightState.Off;
           var role = (parameter as string)?.ToLowerInvariant() ?? string.Empty;
            if (state == LightState.Off) return OffColor;
            return role switch
            {
                "green" => state == LightState.Green ? GreenColor : OffColor,
                "yellow" => state == LightState.Yellow ? YellowColor : OffColor,
                "red" => state == LightState.Red ? RedColor : OffColor,
                _ => OffColor
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
