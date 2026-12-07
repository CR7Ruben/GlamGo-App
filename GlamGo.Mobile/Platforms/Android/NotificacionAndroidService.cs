using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.OS;
using GlamGo.Mobile.Services;
using Microsoft.Maui.ApplicationModel;

namespace GlamGo.Mobile.Platforms.Android;

public class NotificacionAndroidService : INotificacionService
{
    private const string CanalId = "glamgo_citas";
    private const string CanalNombre = "Reservaciones GlamGo";

    private int _siguienteId = 1000;

    public async Task<bool> SolicitarPermisoAsync()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu)
            return true;

        var estado = await Permissions.CheckStatusAsync<
            Permissions.PostNotifications>();

        if (estado != PermissionStatus.Granted)
        {
            estado = await Permissions.RequestAsync<
                Permissions.PostNotifications>();
        }

        return estado == PermissionStatus.Granted;
    }

    public async Task MostrarAsync(
        string titulo,
        string mensaje)
    {
        bool autorizado = await SolicitarPermisoAsync();

        if (!autorizado)
            return;

        var contexto = Platform.AppContext;

        var administrador = contexto.GetSystemService(
            Context.NotificationService) as NotificationManager;

        if (administrador == null)
            return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var canal = new NotificationChannel(
                CanalId,
                CanalNombre,
                NotificationImportance.High)
            {
                Description =
                    "Avisos de reservaciones y citas de GlamGo"
            };

            administrador.CreateNotificationChannel(canal);
        }

        var constructor = new Notification.Builder(
            contexto,
            CanalId);

        constructor
            .SetContentTitle(titulo)
            .SetContentText(mensaje)
            .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
            .SetAutoCancel(true);

        var intent = new Intent(
            contexto,
            typeof(MainActivity));

        intent.SetFlags(
            ActivityFlags.ClearTop |
            ActivityFlags.SingleTop);

        var pendingIntent = PendingIntent.GetActivity(
            contexto,
            0,
            intent,
            PendingIntentFlags.UpdateCurrent |
            PendingIntentFlags.Immutable);

        constructor.SetContentIntent(pendingIntent);

        administrador.Notify(
            System.Threading.Interlocked.Increment(
                ref _siguienteId),
            constructor.Build());
    }
}
