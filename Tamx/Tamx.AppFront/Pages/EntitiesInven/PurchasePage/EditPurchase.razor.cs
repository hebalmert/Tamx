using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.PurchasePage;

public partial class EditPurchase
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private const string BaseUrl = "api/v1/purchases";

    private Purchase? Model;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<Purchase>($"{BaseUrl}/{Id}");

        if (await Responses.HandleErrorAsync(response)) return;

        Model = response.Response;

        //Al guardar solo viaja el encabezado
        Model!.Details = null;
        Model.ProductStorage = null;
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
