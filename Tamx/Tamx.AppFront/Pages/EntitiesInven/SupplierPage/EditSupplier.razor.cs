using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.SupplierPage;

public partial class EditSupplier
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private const string BaseUrl = "api/v1/suppliers";

    private Supplier? Model;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<Supplier>($"{BaseUrl}/{Id}");

        if (await Responses.HandleErrorAsync(response)) return;

        Model = response.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Model is null) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync(BaseUrl, Model);

            if (await Responses.HandleErrorAsync(response)) return;

            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
