using Android.App;
using Android.Content.PM;

[assembly: Android.App.UsesPermission(Android.Manifest.Permission.Internet)]
[assembly: Android.App.UsesPermission(Android.Manifest.Permission.AccessNetworkState)]
[assembly: Android.App.UsesPermission(Android.Manifest.Permission.AccessWifiState)]

[assembly: Android.App.UsesPermission(Android.Manifest.Permission.ManageExternalStorage)]

namespace UEArchiveExplorerMobile;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
}
