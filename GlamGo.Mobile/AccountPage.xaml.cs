namespace GlamGo.Mobile;

public partial class AccountPage : ContentPage
{
    public AccountPage()
    {
        InitializeComponent();
    }

    private async void OnProfileClicked(
        object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(ProfilePage));
    }

    private async void OnReviewsClicked(
        object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(MyReviewsPage));
    }

    private async void OnAppointmentsClicked(
        object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(MyAppointmentsPage));
    }

    private async void OnFavoritesClicked(
        object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(FavoritesPage));
    }
}
