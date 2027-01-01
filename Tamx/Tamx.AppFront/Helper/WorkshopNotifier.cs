namespace Tamx.AppFront.Helper;

//Avisa al selector de taller de arriba que la lista cambio, sin recargar la pagina
public class WorkshopNotifier
{
    public event Func<Task>? Changed;

    public Task NotifyAsync() => Changed?.Invoke() ?? Task.CompletedTask;
}
