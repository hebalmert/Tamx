using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPersonas;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPersonas.VehiclePage;

public partial class EditVehicle
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private Vehicle? Vehicle;
    private bool isLoading;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        isLoading = true;

        var response = await Repository.GetAsync<Vehicle>($"/api/v1/vehicles/{Id}");

        isLoading = false;

        if (await Responses.HandleErrorAsync(response))
        {
            await Modal.CloseAsync(ModalResult.Cancel());
            return;
        }

        Vehicle = response.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Vehicle is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync("/api/v1/vehicles", Vehicle);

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
