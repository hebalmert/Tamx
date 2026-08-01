using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.MaterialPage;

public partial class FormMaterial
{
    [Inject]
    private IRepository Repository { get; set; } = null!;
    [Parameter, EditorRequired]
    public Product Product { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private List<GuidItemModel> Taxes { get; set; } = [];

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>("api/v1/taxes/loadCombo");

        if (response.Response != null)
        {
            Taxes = response.Response;
        }
    }
}
