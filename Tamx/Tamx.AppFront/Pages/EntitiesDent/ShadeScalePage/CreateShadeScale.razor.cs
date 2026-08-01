using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.ShadeScalePage;

public partial class CreateShadeScale
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    private ShadeScale ShadeScale { get; } = new() { Active = true };
    private bool IsSaving;

    private async Task CreateAsync()
    {
        if (IsSaving) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync("/api/v1/shadescales", ShadeScale);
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
