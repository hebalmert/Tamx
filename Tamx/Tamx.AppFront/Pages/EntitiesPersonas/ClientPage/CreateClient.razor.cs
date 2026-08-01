using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPersonas;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPage;

public partial class CreateClient
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    private Client Client = new()
    {
        Active = true,
        CreateAccount = true
    };

    private bool IsSaving;

    private async Task Create()
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;

        try
        {
            if (!Client.Active)
            {
                Client.CreateAccount = false;
            }

            var response = await Repository.PostAsync("/api/v1/clients", Client);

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
