using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class CreateWorkOrder
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public string? Title { get; set; }

    private WorkOrder Model = new()
    {
        Priority = WorkOrderPriority.Normal,
        DueDate = DateTime.Today.AddDays(7)
    };

    private bool IsSaving;
    private readonly List<WorkOrderEntryPhotoDTO> Photos = [];

    private async Task Create()
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync<WorkOrder, WorkOrder>(
                "/api/v1/workorders",
                Model);

            if (!await Responses.HandleErrorAsync(response))
            {
                await EntryPhotoUpload.SendAsync(Repository, Responses, response.Response!.WorkOrderId, Photos);
                await Modal.CloseAsync(ModalResult.Ok(response.Response!.WorkOrderId));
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
