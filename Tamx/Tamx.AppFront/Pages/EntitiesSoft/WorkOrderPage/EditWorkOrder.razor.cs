using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class EditWorkOrder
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

    private WorkOrder? Model;
    private bool IsSaving;
    private List<WorkOrderEntryPhotoDTO> Photos = [];

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<WorkOrder>($"/api/v1/workorders/{Id}");

        if (!await Responses.HandleErrorAsync(response))
        {
            var photos = await Repository.GetAsync<List<WorkOrderEntryPhotoDTO>>($"/api/v1/workorderentryphotos/{Id}");

            if (!await Responses.HandleErrorAsync(photos))
            {
                Photos = photos.Response ?? [];
            }

            Model = response.Response;
        }
    }

    private async Task Update()
    {
        if (IsSaving || Model == null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync("/api/v1/workorders", Model);

            if (!await Responses.HandleErrorAsync(response))
            {
                await EntryPhotoUpload.SendAsync(Repository, Responses, Id, Photos);
                await Modal.CloseAsync(ModalResult.Ok());
            }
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
