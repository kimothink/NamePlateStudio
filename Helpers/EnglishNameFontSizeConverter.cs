using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using FontFamily = System.Windows.Media.FontFamily;
using Size = System.Windows.Size;

namespace NamePlateStudio.Helpers;

public sealed class EnglishNameFontSizeConverter : IMultiValueConverter
{
    public static double GetFontSize(string? name, double fontSize, string fontFamily, bool bold,
        bool italic, double widthMm, double positionXMm, string alignment)
    {
        if (string.IsNullOrEmpty(name) || !name.Any(char.IsAsciiLetter)) return fontSize;

        var width = UnitConverter.MillimetersToPixels(widthMm);
        var anchor = UnitConverter.MillimetersToPixels(positionXMm);
        var margin = UnitConverter.MillimetersToPixels(3);
        var available = alignment switch
        {
            "왼쪽" or "Left" => anchor - margin,
            "오른쪽" or "Right" => width - anchor - margin,
            _ => 2 * (Math.Min(anchor, width - anchor) - margin)
        };
        if (available <= 0 || !double.IsFinite(available)) return fontSize;

        var text = new TextBlock
        {
            Text = name,
            FontFamily = new FontFamily(fontFamily),
            FontSize = fontSize,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = italic ? FontStyles.Italic : FontStyles.Normal
        };
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return text.DesiredSize.Width > available
            ? fontSize * available / text.DesiredSize.Width
            : fontSize;
    }

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 8 || values[1] is not double size ||
            values[2] is not string family || values[3] is not bool bold ||
            values[4] is not bool italic || values[5] is not double width ||
            values[6] is not double position || values[7] is not string alignment)
            return values.Length > 1 && values[1] is double fallback ? fallback : 42.0;

        return GetFontSize(values[0] as string, size, family, bold, italic, width, position, alignment);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
