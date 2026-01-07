using MotorControlApp.ViewModels;
using System.Globalization;

namespace MotorControlApp;

public partial class MainPage : ContentPage
{
    public MainPage(MainViewModel viewModel)
    {
        // Add converters to resources before InitializeComponent
        Resources.Add("BoolToColorConverter", new BoolToColorConverter());
        Resources.Add("BoolToScanTextConverter", new BoolToScanTextConverter());
        Resources.Add("InverseBoolConverter", new InverseBoolConverter());
        Resources.Add("IntToBoolConverter", new IntToBoolConverter());
        Resources.Add("NullToBoolConverter", new NullToBoolConverter());

        InitializeComponent();

        BindingContext = viewModel;
    }
}

// Converters

public class BoolToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isConnected && isConnected)
        {
            return Color.FromArgb("#4CAF50"); // Green
        }
        return Color.FromArgb("#F44336"); // Red
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToScanTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isScanning && isScanning)
        {
            return "Buscando...";
        }
        return "Buscar Dispositivos";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            return !boolValue;
        }
        return true;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class IntToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int intValue)
        {
            return intValue > 0;
        }
        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class NullToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value != null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
