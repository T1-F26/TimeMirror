using System;
using System.Globalization;
using System.Windows.Data;

namespace TimeMirror.App.Converters;

// Formats a number of seconds as "1h 05m 03s", "5m 03s" or "42s".
public class SecondsToDurationConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double seconds)
            return "—";

        var time = TimeSpan.FromSeconds(Math.Round(seconds));

        if (time.TotalHours >= 1)
            return $"{(int)time.TotalHours}h {time.Minutes:00}m {time.Seconds:00}s";

        if (time.Minutes > 0)
            return $"{time.Minutes}m {time.Seconds:00}s";

        return $"{time.Seconds}s";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}