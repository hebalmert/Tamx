using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Components;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.SupplierPage;

public partial class FormSupplier
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    [Parameter, EditorRequired] public Supplier Supplier { get; set; } = null!;
    [Parameter] public bool IsSaving { get; set; }
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }

    private List<GuidItemModel>? DocumentTypes { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>("api/v1/documenttypes/loadCombo");

        if (await Responses.HandleErrorAsync(response)) return;

        DocumentTypes = response.Response;
    }

    private void DocumentTypeChanged(ChangeEventArgs args)
    {
        Supplier.DocumentTypeId = Guid.TryParse(args.Value?.ToString(), out var id) && id != Guid.Empty ? id : null;
    }
}
