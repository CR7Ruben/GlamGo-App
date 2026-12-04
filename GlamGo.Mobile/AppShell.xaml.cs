namespace GlamGo.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(
            nameof(ProfilePage),
            typeof(ProfilePage));

        Routing.RegisterRoute(
            nameof(LoginPage),
            typeof(LoginPage));

        Routing.RegisterRoute(
            nameof(RegisterPage),
            typeof(RegisterPage));

        Routing.RegisterRoute(
            nameof(ForgotPasswordPage),
            typeof(ForgotPasswordPage));

        Routing.RegisterRoute(
            nameof(HomePage),
            typeof(HomePage));

        Routing.RegisterRoute(
            nameof(SalonDetailPage),
            typeof(SalonDetailPage));

        Routing.RegisterRoute(
            nameof(BookingPage),
            typeof(BookingPage));

        Routing.RegisterRoute(
            nameof(MyAppointmentsPage),
            typeof(MyAppointmentsPage));

        Routing.RegisterRoute(
            nameof(FavoritesPage),
            typeof(FavoritesPage));

        Routing.RegisterRoute(
            nameof(CreateReviewPage),
            typeof(CreateReviewPage));

        // NUEVAS PANTALLAS
        Routing.RegisterRoute(
            nameof(AccountPage),
            typeof(AccountPage));

        Routing.RegisterRoute(
            nameof(MyReviewsPage),
            typeof(MyReviewsPage));
    }
}
