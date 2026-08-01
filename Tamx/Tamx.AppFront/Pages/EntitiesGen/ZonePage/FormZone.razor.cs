using Tamx.AppFront.Helper;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesGen.ZonePage;

public partial class FormZone
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    [Parameter, EditorRequired] public Zone Zone { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter, EditorRequired] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }

    private List<State>? States;
    private List<City>? Cities = new();

    private const string BaseView = "/zones";
    private const string BaseComboState = "/api/v1/combosData/ComboState";
    private const string BaseComboCity = "/api/v1/combosData/ComboCity";

    protected override async Task OnInitializedAsync()
    {
        await LoadStateAsync();
    }

    private async Task LoadStateAsync()
    {
        var responseHttp = await _repository.GetAsync<List<State>>(BaseComboState);
        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo(BaseView);
            return;
        }

        States = responseHttp.Response;

        if (IsEditControl)
        {
            await LoadCityAsync(Zone.StateId);
        }
    }

    private async Task StateChanged(ChangeEventArgs eventArgs)
    {
        if (!int.TryParse(eventArgs.Value?.ToString(), out int stateId))
        {
            return;
        }

        Zone.StateId = stateId;
        Zone.CityId = 0;

        await LoadCityAsync(stateId);
    }

    private async Task LoadCityAsync(int stateId)
    {
        var responseHttp = await _repository.GetAsync<List<City>>($"{BaseComboCity}/{stateId}");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo(BaseView);
            return;
        }

        Cities = responseHttp.Response;
    }

    private void CityChanged(ChangeEventArgs eventArgs)
    {
        if (int.TryParse(eventArgs.Value?.ToString(), out int cityId))
        {
            Zone.CityId = cityId;
        }
    }
}
