using System;
using GlamGo.Mobile.Services;
using GlamGo.Mobile.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GlamGo.Mobile;

public static class MauiProgram
{
    private const string ApiBaseUrl =
        "https://glamgo-api-spcd.onrender.com/";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont(
                    "OpenSans-Regular.ttf",
                    "OpenSansRegular");

                fonts.AddFont(
                    "OpenSans-Semibold.ttf",
                    "OpenSansSemibold");
            });

        // SERVICIOS DE LA APLICACIÓN

        builder.Services.AddSingleton<ApiService>();

        #if ANDROID
            builder.Services.AddSingleton<
            INotificacionService,
            GlamGo.Mobile.Platforms.Android.NotificacionAndroidService>();
        #endif


        builder.Services.AddSingleton<FavoritosService>();

        builder.Services.AddTransient<MyReviewsService>();

        builder.Services.AddTransient<ReviewsService>();

        // Servicio de recuperación de contraseña
        builder.Services.AddHttpClient<PasswordRecoveryService>(
            client =>
            {
                client.BaseAddress = new Uri(ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60);
            });

        // VIEWMODELS

        // Bienvenida
        builder.Services.AddTransient<MainViewModel>();

        // Autenticación
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<ForgotPasswordViewModel>();

        // Inicio
        builder.Services.AddTransient<HomeViewModel>();

        // Favoritos
        builder.Services.AddTransient<FavoritesViewModel>();

        // Mi cuenta
        builder.Services.AddTransient<AccountViewModel>();

        // Mis reseñas
        builder.Services.AddTransient<MyReviewsViewModel>();

        // Crear reseña
        builder.Services.AddTransient<CreateReviewViewModel>();

        // VIEWMODELS CON HTTPCLIENT

        // Detalle del salón
        builder.Services.AddHttpClient<SalonDetailViewModel>(
            client =>
            {
                client.BaseAddress = new Uri(ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60);
            });

        // Reservaciones
        builder.Services.AddHttpClient<BookingViewModel>(
            client =>
            {
                client.BaseAddress = new Uri(ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60);
            });

        // Mis citas
        builder.Services.AddHttpClient<MyAppointmentsViewModel>(
            client =>
            {
                client.BaseAddress = new Uri(ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60);
            });

        // Mi perfil
        builder.Services.AddHttpClient<ProfileViewModel>(
            client =>
            {
                client.BaseAddress = new Uri(ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60);
            });

        // PÁGINAS MVVM

        // 1. Bienvenida
        builder.Services.AddTransient<MainPage>();

        // 2. Iniciar sesión
        builder.Services.AddTransient<LoginPage>();

        // 3. Registrarse
        builder.Services.AddTransient<RegisterPage>();

        // 4. Recuperar contraseña
        builder.Services.AddTransient<ForgotPasswordPage>();

        // 5. Inicio
        builder.Services.AddTransient<HomePage>();

        // 6. Detalle del salón
        builder.Services.AddTransient<SalonDetailPage>();

        // 7. Reservación
        builder.Services.AddTransient<BookingPage>();

        // 8. Mis citas
        builder.Services.AddTransient<MyAppointmentsPage>();

        // 9. Mis favoritos
        builder.Services.AddTransient<FavoritesPage>();

        // 10. Mi cuenta
        builder.Services.AddTransient<AccountPage>();

        // 11. Mi perfil
        builder.Services.AddTransient<ProfilePage>();

        // 12. Mis reseñas
        builder.Services.AddTransient<MyReviewsPage>();

        // 13. Crear reseña
        builder.Services.AddTransient<CreateReviewPage>();

        // =====================================
        // APP SHELL
        // =====================================

        builder.Services.AddSingleton<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
