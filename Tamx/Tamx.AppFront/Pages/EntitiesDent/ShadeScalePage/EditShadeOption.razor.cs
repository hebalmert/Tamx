using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.ShadeScalePage;

public partial class EditShadeOption
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private ShadeOption? ShadeOption;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<ShadeOption>($"/api/v1/shadeoptions/{Id}");
        if (await Responses.HandleErrorAsync(response))
        {
            await Modal.CloseAsync(ModalResult.Cancel());
            return;
        }

        ShadeOption = response.Response;
    }

    private async Task EditAsync()
    {
        if (IsSaving || ShadeOption is null) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync("/api/v1/shadeoptions", ShadeOption);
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
