using Foundation;
using Plugin.Firebase.Core.Platforms.iOS;

namespace MindPath.Mobile;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIKit.UIApplication application, NSDictionary launchOptions)
    {
        CrossFirebase.Initialize();
        return base.FinishedLaunching(application, launchOptions);
    }
}
