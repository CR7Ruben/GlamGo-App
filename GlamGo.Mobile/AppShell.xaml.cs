using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class AppShell : Shell
{
    public AppShell(IServiceProvider services)
    {
        InitializeComponent();

        // PANTALLA PRINCIPAL DE BIENVENIDA

        // MainPage recibe su ViewModel mediante DI.
        // Evita que Shell intente crear MainPage
        // utilizando un constructor sin parámetros.

        BienvenidaContent.ContentTemplate =
            new DataTemplate(
                () => services.GetRequiredService<MainPage>());

        // AUTENTICACIÓN

        Routing.RegisterRoute(
            nameof(LoginPage),
            new DiRouteFactory<LoginPage>());

        Routing.RegisterRoute(
            nameof(RegisterPage),
            new DiRouteFactory<RegisterPage>());

        Routing.RegisterRoute(
            nameof(ForgotPasswordPage),
            new DiRouteFactory<ForgotPasswordPage>());

        // INICIO

        Routing.RegisterRoute(
            nameof(HomePage),
            new DiRouteFactory<HomePage>());

        // NEGOCIOS Y RESERVACIONES

        Routing.RegisterRoute(
            nameof(SalonDetailPage),
            new DiRouteFactory<SalonDetailPage>());

        Routing.RegisterRoute(
            nameof(BookingPage),
            new DiRouteFactory<BookingPage>());

        Routing.RegisterRoute(
            nameof(MyAppointmentsPage),
            new DiRouteFactory<MyAppointmentsPage>());

        // FAVORITOS

        Routing.RegisterRoute(
            nameof(FavoritesPage),
            new DiRouteFactory<FavoritesPage>());

        // CUENTA Y PERFIL

        Routing.RegisterRoute(
            nameof(AccountPage),
            new DiRouteFactory<AccountPage>());

        Routing.RegisterRoute(
            nameof(ProfilePage),
            new DiRouteFactory<ProfilePage>());

        // RESEÑAS

        Routing.RegisterRoute(
            nameof(MyReviewsPage),
            new DiRouteFactory<MyReviewsPage>());

        Routing.RegisterRoute(
            nameof(CreateReviewPage),
            new DiRouteFactory<CreateReviewPage>());
    }
}

// FACTORY PARA INYECCIÓN DE DEPENDENCIAS

public sealed class DiRouteFactory<TPage> : RouteFactory
    where TPage : Element
{
    public override Element GetOrCreate()
    {
        var services =
            IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException(
                "No se pudo obtener el proveedor de servicios.");

        return services.GetRequiredService<TPage>();
    }

    public override Element GetOrCreate(
        IServiceProvider services)
    {
        return services.GetRequiredService<TPage>();
    }
}
