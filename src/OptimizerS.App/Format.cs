using System.Globalization;
using System.Windows.Data;
using OptimizerS.Core;

namespace OptimizerS.App;

public sealed class Format : IValueConverter
{
    public static string Size(long? value) => ByteSize.Format(value);
    public object Convert(object value, Type type, object parameter, CultureInfo culture) =>
        Size(value as long?);
    public object ConvertBack(object value, Type type, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
