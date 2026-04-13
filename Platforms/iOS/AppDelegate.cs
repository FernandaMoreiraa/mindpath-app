using Foundation;
using Plugin.Firebase.Core.Platforms.iOS;
using UIKit;
using UserNotifications;

namespace MindPath.Mobile;

// IMPORTANTE: coloque GoogleService-Info.plist nesta pasta (Platforms/iOS/)
// Obtido no Firebase Console → Configurações do projeto → iOS

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
    {
        // Inicializa o Firebase para iOS
        CrossFirebase.Initialize();

        // Solicita permissão para notificações push
        UNUserNotificationCenter.Current.RequestAuthorization(
            UNAuthorizationOptions.Alert |
            UNAuthorizationOptions.Badge |
            UNAuthorizationOptions.Sound,
            (granted, error) =>
            {
                if (granted)
                    InvokeOnMainThread(UIApplication.SharedApplication.RegisterForRemoteNotifications);
            });

        return base.FinishedLaunching(application, launchOptions);
    }
}
