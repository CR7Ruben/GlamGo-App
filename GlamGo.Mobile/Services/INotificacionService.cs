using System.Threading.Tasks;

namespace GlamGo.Mobile.Services;

public interface INotificacionService
{
    Task<bool> SolicitarPermisoAsync();

    Task MostrarAsync(
        string titulo,
        string mensaje);
}
