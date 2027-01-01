using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGenDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Shared;

public partial class WorkshopPicker : IDisposable
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private WorkshopNotifier Notifier { get; set; } = null!;

    private const string BaseUrl = "api/v1/workshops";

    private WorkshopSessionDTO? Session;

    protected override async Task OnInitializedAsync()
    {
        Notifier.Changed += ReloadAsync;
        await LoadAsync();
    }

    private async Task ReloadAsync()
    {
        await LoadAsync();
        await InvokeAsync(StateHasChanged);
    }

    public void Dispose() => Notifier.Changed -= ReloadAsync;

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<WorkshopSessionDTO>($"{BaseUrl}/session");
        if (await Responses.HandleErrorAsync(response)) return;

        Session = response.Response;
    }

    //Al cambiar de taller se recarga para que todas las pantallas lo tomen
    private async Task Changed(ChangeEventArgs args)
    {
        if (!Guid.TryParse(args.Value?.ToString(), out Guid id)) return;

        var response = await Repository.PutAsync($"{BaseUrl}/current/{id}", new { });
        if (await Responses.HandleErrorAsync(response)) return;

        Navigation.Refresh(forceReload: true);
    }
}
