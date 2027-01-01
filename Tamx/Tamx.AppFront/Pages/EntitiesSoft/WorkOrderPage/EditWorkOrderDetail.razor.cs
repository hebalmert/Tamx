using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class EditWorkOrderDetail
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

    [Parameter]
    public string? OrderInfo { get; set; }

    private WorkOrderDetail? Model;
    private WorkOrderDetailFormDataDTO? FormData;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var modelResponse = await Repository.GetAsync<WorkOrderDetail>(
            $"/api/v1/workorderdetails/{Id}");
        var formResponse = await Repository.GetAsync<WorkOrderDetailFormDataDTO>(
            $"/api/v1/workorderdetails/form-data?id={Id}");

        if (!await Responses.HandleErrorAsync(modelResponse)
            && !await Responses.HandleErrorAsync(formResponse))
        {
            Model = modelResponse.Response;
            FormData = formResponse.Response;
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
            var response = await Repository.PutAsync(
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
