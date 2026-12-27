using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesPersonas.VehiclePage;

public partial class VinScanner : IAsyncDisposable
{
    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback<string> OnRead { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    private IJSObjectReference? _module;
    private DotNetObjectReference<VinScanner>? _reference;
    private bool HasError { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            _reference = DotNetObjectReference.Create(this);
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./jslib/vinScanner.js");
            await _module.InvokeVoidAsync("start", "vin-reader", _reference);
        }
        catch (Exception)
        {
            //Sin camara, sin permiso o sin HTTPS
            HasError = true;
            StateHasChanged();
        }
    }

    [JSInvokable]
    public Task OnCode(string vin) => OnRead.InvokeAsync(vin);

    //Al cerrar la ventana se apaga la camara
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_module != null)
            {
                await _module.InvokeVoidAsync("stop");
                await _module.DisposeAsync();
            }
        }
        catch (Exception)
        {
        }

        _reference?.Dispose();
    }
}
