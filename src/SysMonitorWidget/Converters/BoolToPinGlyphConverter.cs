using System.Globalization;
using System.Windows.Data;

namespace SysMonitorWidget.Converters;

/// <summary>Иконка булавки (Segoe MDL2 Assets) — залитая, когда "Всегда сверху" включено,
/// контурная, когда выключено. Тот же приём, что у "закрепа" в Telegram.</summary>
public sealed class BoolToPinGlyphConverter : IValueConverter
{
    // Segoe MDL2 Assets: E718 = Pinned (залитая), E840 = Pin (контурная).
    private static readonly string Pinned = char.ConvertFromUtf32(0xE718);
    private static readonly string Unpinned = char.ConvertFromUtf32(0xE840);

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Pinned : Unpinned;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
