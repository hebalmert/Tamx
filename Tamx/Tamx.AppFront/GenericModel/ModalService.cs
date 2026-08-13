using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.GenericModel;

public class ModalResult
{
    public bool Succeeded { get; set; }
    public Guid? EntityId { get; set; }

    public static ModalResult Ok() => new() { Succeeded = true };
    public static ModalResult Ok(Guid entityId) => new()
    {
        Succeeded = true,
        EntityId = entityId
    };

    public static ModalResult Cancel() => new() { Succeeded = false };
}

public class ModalService
{
    public event Func<Type, Dictionary<string, object>?, Task>? OnShow;

    public event Action? OnClose;
    public event Func<Task>? OnCloseAsync;

    private Func<ModalResult, Task>? _onCloseCallback;

    //Versión genérica
    public async Task ShowAsync<T>(
        Dictionary<string, object>? parameters = null,
        Func<ModalResult, Task>? onCloseCallback = null)
        where T : ComponentBase
    {
        _onCloseCallback = onCloseCallback;

        if (OnShow != null)
            await OnShow(typeof(T), parameters);
    }

    //Versión por Type (para evitar duplicación en el padre)
    public async Task ShowAsync(
        Type componentType,
        Dictionary<string, object>? parameters = null,
        Func<ModalResult, Task>? onCloseCallback = null)
    {
        _onCloseCallback = onCloseCallback;

        if (OnShow != null)
            await OnShow(componentType, parameters);
    }

    //Cerrar con resultado (Ok / Cancel)
    public async Task CloseAsync(ModalResult result)
    {
        // 1. Primero cerramos/desmontamos el modal
        if (OnCloseAsync != null)
            await OnCloseAsync();            // callback global opcional

        OnClose?.Invoke();

        // 2. Luego el padre reacciona (recargar index + SweetAlert) sobre la pantalla ya limpia
        if (_onCloseCallback != null)
            await _onCloseCallback(result);   // callback local del padre
    }

    //Cerrar sin resultado (por compatibilidad)
    public void Close()
    {
        OnClose?.Invoke();
    }
}
