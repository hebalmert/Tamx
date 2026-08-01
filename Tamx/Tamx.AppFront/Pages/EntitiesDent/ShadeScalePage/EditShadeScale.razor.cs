using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.ShadeScalePage;

public partial class EditShadeScale
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private ShadeScale? ShadeScale;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<ShadeScale>($"/api/v1/shadescales/{Id}");
        if (await Responses.HandleErrorAsync(response))
        {
            await Modal.CloseAsync(ModalResult.Cancel());
            return;
        }

        ShadeScale = response.Response;
    }

    private async Task EditAsync()
    {
        if (IsSaving || ShadeScale is null) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync("/api/v1/shadescales", ShadeScale);
            if (await Responses.HandleErrorAsync(response)) return;
            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Return() => Modal.CloseAsync(ModalResult.Cancel());
}
