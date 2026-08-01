using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.ShadeScalePage;

public partial class CreateShadeOption
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private ShadeOption ShadeOption { get; } = new() { Active = true };
    private bool IsSaving;

    private async Task CreateAsync()
    {
        if (IsSaving) return;

        ShadeOption.ShadeScaleId = Id;
        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync("/api/v1/shadeoptions", ShadeOption);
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
