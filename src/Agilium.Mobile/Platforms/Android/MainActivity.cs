using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace Agilium.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // I-03: oculta o conteudo no app switcher e bloqueia captura de tela.
        Window?.SetFlags(WindowManagerFlags.Secure, WindowManagerFlags.Secure);
    }
}
