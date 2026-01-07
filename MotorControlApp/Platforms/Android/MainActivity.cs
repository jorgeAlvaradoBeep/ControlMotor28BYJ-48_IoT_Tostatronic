using Android.App;
using Android.Content.PM;
using Android.OS;

namespace MotorControlApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
    ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Request Bluetooth permissions at runtime
        RequestBluetoothPermissions();
    }

    private void RequestBluetoothPermissions()
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.S) // Android 12+
        {
            var permissions = new[]
            {
                Android.Manifest.Permission.BluetoothScan,
                Android.Manifest.Permission.BluetoothConnect,
                Android.Manifest.Permission.BluetoothAdvertise
            };

            RequestPermissions(permissions, 1);
        }
        else if (Build.VERSION.SdkInt >= BuildVersionCodes.M) // Android 6-11
        {
            var permissions = new[]
            {
                Android.Manifest.Permission.Bluetooth,
                Android.Manifest.Permission.BluetoothAdmin,
                Android.Manifest.Permission.AccessFineLocation,
                Android.Manifest.Permission.AccessCoarseLocation
            };

            RequestPermissions(permissions, 1);
        }
    }
}
