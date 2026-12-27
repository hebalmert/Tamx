using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Tamx.DomainLogic.EnumTypes;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class WorkCamera : IAsyncDisposable
{
    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired] public List<WorkShot> Shots { get; set; } = null!;
    [Parameter] public EventCallback<(WorkOrderImageType Type, string Base64)> OnShot { get; set; }
    [Parameter, EditorRequired] public EventCallback OnClose { get; set; }

    private ElementReference video;
    private IJSObjectReference? module;
    private WorkShot? Selected;
    private bool IsReady;
    private bool HasError;
    private bool IsShooting;

    //La elegida a mano, o la primera que falte: antes 1, antes 2, despues 1, despues 2
    private WorkShot? Current => Selected ?? Shots
        .OrderBy(item => item.Type)
        .ThenBy(item => item.Number)
        .FirstOrDefault(item => item.Image == null);

    //Una foto ya guardada se borra desde la ventana antes de repetirla
    private bool CanShoot => IsReady && !IsShooting && Current != null && Current.Image == null;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            module = await JS.InvokeAsync<IJSObjectReference>("import", "./jslib/entryCamera.js");
            await module.InvokeVoidAsync("start", video);
            IsReady = true;
        }
        catch (Exception)
        {
            //Sin camara, sin permiso o sin HTTPS
            HasError = true;
        }

        StateHasChanged();
    }

    private async Task ShootAsync()
    {
        if (module == null || !CanShoot) return;

        IsShooting = true;

        try
        {
            WorkOrderImageType type = Current!.Type;
            string? base64 = await module.InvokeAsync<string?>("capture", video);
            if (base64 == null) return;

            Selected = null;
            await OnShot.InvokeAsync((type, base64));
        }
        catch (Exception)
        {
            HasError = true;
        }
        finally
        {
            IsShooting = false;
        }
    }

    //Al cerrar la ventana se apaga la camara
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module != null)
            {
                await module.InvokeVoidAsync("stop");
                await module.DisposeAsync();
            }
        }
        catch (Exception)
        {
        }
    }
}
