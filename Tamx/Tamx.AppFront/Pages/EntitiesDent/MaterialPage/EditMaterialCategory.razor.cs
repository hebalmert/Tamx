using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.MaterialPage;

public partial class EditMaterialCategory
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

    private ProductCategory? Model;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<ProductCategory>($"/api/v1/productcategories/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            await Modal.CloseAsync(ModalResult.Cancel());
            return;
        }

        Model = response.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Model is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync("/api/v1/productcategories", Model);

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

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
