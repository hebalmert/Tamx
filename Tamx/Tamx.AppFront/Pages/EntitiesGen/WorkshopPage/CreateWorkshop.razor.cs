using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesGen.WorkshopPage;

public partial class CreateWorkshop
{
    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public string? Title { get; set; }

    private Workshop Model = new() { Name = string.Empty, Active = true };
    private bool IsSaving;
    private const string BaseUrl = "api/v1/workshops";

    private async Task Create()
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;

        try
        {
            Model.TimeZoneId = await JS.InvokeAsync<string>("zonaHoraria");

            var response = await Repository.PostAsync(BaseUrl, Model);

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
