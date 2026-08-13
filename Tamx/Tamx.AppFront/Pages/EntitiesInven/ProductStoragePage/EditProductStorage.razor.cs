using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInven;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesInven.ProductStoragePage;

public partial class EditProductStorage
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private ProductStorage? Storage;
    private bool IsSaving;
    private const string BaseUrl = "api/v1/productstorages";

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<ProductStorage>($"{BaseUrl}/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        Storage = response.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Storage is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync(BaseUrl, Storage);

            if (await Responses.HandleErrorAsync(response))
            {
                return;
            }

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
