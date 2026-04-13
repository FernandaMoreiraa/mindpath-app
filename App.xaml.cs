using MindPath.Mobile.Repositories;

namespace MindPath.Mobile;

public partial class App : Application
{
    private readonly IFirebaseAuthService _auth;

    // IFirebaseAuthService is resolved via DI — UseMauiApp<App>() supports constructor injection.
    public App(IFirebaseAuthService auth)
    {
        InitializeComponent();
        _auth    = auth;
        MainPage = new AppShell();
    }

    // OnStart fires after the Shell is rendered, so Shell.Current is valid here.
    // Redirect already-authenticated users straight to the test, skipping the login screen.
    protected override async void OnStart()
    {
        base.OnStart();

        if (_auth.IsAuthenticated)
            await Shell.Current.GoToAsync("//personality-test");
    }
}
