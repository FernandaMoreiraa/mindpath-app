// MindPath.Mobile — MauiProgram.cs
// Ponto de entrada do app: registro de serviços, Firebase, SkiaSharp e fontes

using CommunityToolkit.Maui;
using MindPath.Mobile.Repositories;
using MindPath.Mobile.Services;
using MindPath.Mobile.ViewModels;
using MindPath.Mobile.Views;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace MindPath.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseSkiaSharp()
            .UseMauiCommunityToolkit()
            .UseLocalNotification(config =>
            {
#if ANDROID
                config.AddAndroid(android =>
                {
                    android.AddChannel(new Plugin.LocalNotification.AndroidOption.NotificationChannelRequest
                    {
                        Id          = "mindpath_daily",
                        Name        = "Jornada Diária",
                        Description = "Dicas diárias personalizadas do MindPath",
                        Importance  = Plugin.LocalNotification.AndroidOption.AndroidImportance.High,
                    });
                });
#endif
            })
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Geist-Regular.ttf",     "GeistRegular");
                fonts.AddFont("Geist-Bold.ttf",        "GeistBold");
                fonts.AddFont("GeistMono-Regular.ttf", "GeistMono");
            });

        // ─── Firebase (singletons — instâncias nativas do SDK)
        builder.Services.AddSingleton(Plugin.Firebase.Auth.CrossFirebaseAuth.Current);
        builder.Services.AddSingleton(Plugin.Firebase.Firestore.CrossFirebaseFirestore.Current);

        // ─── Auth & repositórios
        builder.Services.AddSingleton<IFirebaseAuthService,    FirebaseAuthService>();
        builder.Services.AddSingleton<IPersonalityRepository,  PersonalityRepository>();

        // ─── Serviços de domínio
        builder.Services.AddSingleton<IPersonalityTestService, PersonalityTestService>();
        builder.Services.AddSingleton<IDailyAdviceService,     DailyAdviceService>();

        // ─── Serviços de infraestrutura
        builder.Services.AddSingleton<IAlertService,           AlertService>();
        builder.Services.AddSingleton<INotificationService,    NotificationService>();
        builder.Services.AddSingleton<IConnectivity>(Connectivity.Current);

        // ─── ViewModels (Transient: nova instância por navegação)
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<PersonalityTestViewModel>();
        builder.Services.AddTransient<PersonalityResultViewModel>();
        builder.Services.AddTransient<DailyAdviceViewModel>();

        // ─── Views
        builder.Services.AddTransient<LoginView>();
        builder.Services.AddTransient<RegisterView>();
        builder.Services.AddTransient<PersonalityTestView>();
        builder.Services.AddTransient<PersonalityResultView>();
        builder.Services.AddTransient<DailyAdviceView>();

        return builder.Build();
    }
}
