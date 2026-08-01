using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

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
        Priority = 0,
        DueDate = DateTime.Today.AddDays(7)
    };

    private WorkOrderFormDataDTO? FormData;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<WorkOrderFormDataDTO>(
            "/api/v1/workorders/form-data");

        if (!await Responses.HandleErrorAsync(response))
        {
            FormData = response.Response;
        }
    }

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
