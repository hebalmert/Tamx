using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class EntryCamera : IAsyncDisposable
{
    private const int MaxDamagePhotos = 12;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public List<WorkOrderEntryPhotoDTO> Photos { get; set; } = null!;

    [Parameter]
    public string? Plate { get; set; }

    [Parameter]
    public EventCallback OnChanged { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    //El orden del recorrido alrededor del vehiculo
    private static readonly EntryPhotoView[] Views =
    [
        EntryPhotoView.Front,
        EntryPhotoView.Rear,
        EntryPhotoView.Left,
        EntryPhotoView.Right,
        EntryPhotoView.Dashboard,
        EntryPhotoView.Interior
    ];

    private EntryPhotoView Current;
    private ElementReference video;
    private IJSObjectReference? module;
    private bool IsReady;
    private bool HasError;
    private bool IsShooting;

    protected override void OnInitialized()
    {
        //Empieza por la primera que falte
        Current = Views.FirstOrDefault(view => !HasPhoto(view), EntryPhotoView.Damage);
    }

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

    private bool HasPhoto(EntryPhotoView view) => Photos.Any(item => item.View == view);

    private int DamageCount => Photos.Count(item => item.View == EntryPhotoView.Damage);

    //Una foto ya guardada no se reemplaza desde la camara
    private bool CanShoot => IsReady && !IsShooting && (Current == EntryPhotoView.Damage
        ? DamageCount < MaxDamagePhotos
        : !Photos.Any(item => item.View == Current && item.Id != Guid.Empty));

    private async Task ShootAsync()
    {
        if (module == null || !CanShoot) return;

        IsShooting = true;

        try
        {
            string? base64 = await module.InvokeAsync<string?>("capture", video);
            if (base64 == null) return;

            if (Current != EntryPhotoView.Damage) Photos.RemoveAll(item => item.View == Current);

            Photos.Add(new WorkOrderEntryPhotoDTO
            {
                View = Current,
                ImgBase64 = base64,
                Url = $"data:image/jpeg;base64,{base64}"
            });

            //Pasa sola a la siguiente que falte; los golpes se quedan en golpes
            if (Current != EntryPhotoView.Damage) Skip();

            await OnChanged.InvokeAsync();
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

    private void Skip()
    {
        int next = Array.IndexOf(Views, Current) + 1;

        Current = Current == EntryPhotoView.Damage
            ? EntryPhotoView.Damage
            : Views.Skip(next).FirstOrDefault(view => !HasPhoto(view), EntryPhotoView.Damage);
    }

    private string Progress => Current == EntryPhotoView.Damage
        ? $"{DamageCount} / {MaxDamagePhotos}"
        : string.Format(Localizer[nameof(Resource.Photo_Count)], Array.IndexOf(Views, Current) + 1, Views.Length);

    private string Hint => Localizer[Current switch
    {
        EntryPhotoView.Left or EntryPhotoView.Right => nameof(Resource.Photo_HintSide),
        EntryPhotoView.Damage => nameof(Resource.Photo_HintDamage),
        _ => nameof(Resource.Photo_HintFrame)
    }];

    private string ViewName(EntryPhotoView view) => view switch
    {
        EntryPhotoView.Front => Localizer[nameof(Resource.Photo_Front)],
        EntryPhotoView.Rear => Localizer[nameof(Resource.Photo_Rear)],
        EntryPhotoView.Left => Localizer[nameof(Resource.Photo_Left)],
        EntryPhotoView.Right => Localizer[nameof(Resource.Photo_Right)],
        EntryPhotoView.Dashboard => Localizer[nameof(Resource.Photo_Dashboard)],
        EntryPhotoView.Interior => Localizer[nameof(Resource.Photo_Interior)],
        _ => Localizer[nameof(Resource.Photo_Damage)]
    };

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
