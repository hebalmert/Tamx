using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesInven.PurchasePage;

public partial class CreatePurchase
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    private const string BaseUrl = "api/v1/purchases";

    private Purchase Model = new() { PurchaseDate = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified) };
    private bool IsSaving;

    private async Task Create()
    {
        if (IsSaving) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync<Purchase, Purchase>(BaseUrl, Model);

            if (await Responses.HandleErrorAsync(response)) return;

            await Modal.CloseAsync(ModalResult.Ok(response.Response!.PurchaseId));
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
