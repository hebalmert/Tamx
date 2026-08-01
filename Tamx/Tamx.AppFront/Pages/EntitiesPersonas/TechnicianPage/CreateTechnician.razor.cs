using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPersonas;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPersonas.TechnicianPage;

public partial class CreateTechnician
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public string? Title { get; set; }

    private Technician Technician = new()
    {
        Active = true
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
            var response = await Repository.PostAsync("/api/v1/technicians", Technician);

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
