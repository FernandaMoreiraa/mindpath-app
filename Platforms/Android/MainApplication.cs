using Android.App;
using Android.Runtime;
using Plugin.Firebase.Core.Platforms.Android;

namespace MindPath.Mobile;

// IMPORTANTE: coloque google-services.json nesta pasta (Platforms/Android/)
// Obtido no Firebase Console → Configurações do projeto → Android

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership) { }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override void OnCreate()
    {
        base.OnCreate();

        // Inicializa o Firebase para Android
        CrossFirebase.Initialize(this);
    }
}
