using Tamx.Domain.EntitiesSoft;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

public partial class FormServiceClient
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IRepository _repository { get; set; } = null!;

    [Inject]
    private NavigationManager _navigationManager { get; set; } = null!;

    [Inject]
    private HttpResponseHandler _responseHandler { get; set; } = null!;

    [Parameter, EditorRequired]
    public ServiceClient ServiceClient { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private List<GuidItemModel>? Taxes;

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await _repository.GetAsync<List<GuidItemModel>>("/api/v1/taxes/loadCombo");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo("/servicecategories");
            return;
        }

        Taxes = responseHttp.Response;
    }

    private void TaxChanged(ChangeEventArgs e)
    {
        if (Guid.TryParse(e.Value?.ToString(), out Guid selectedId))
        {
            ServiceClient.TaxId = selectedId;
        }
    }
}
