using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class CreateWorkOrderDetail
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public Guid WorkOrderId { get; set; }

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public string? OrderInfo { get; set; }

    private WorkOrderDetail Model = new();
    private WorkOrderDetailFormDataDTO? FormData;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        Model.WorkOrderId = WorkOrderId;
        var response = await Repository.GetAsync<WorkOrderDetailFormDataDTO>(
            "/api/v1/workorderdetails/form-data");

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
            var response = await Repository.PostAsync(
                "/api/v1/workorderdetails",
                Model);

            if (!await Responses.HandleErrorAsync(response))
            {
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
