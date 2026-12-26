using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class ChangeWorkOrderStatus
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter]
    public Guid WorkOrderId { get; set; }

    [Parameter]
    public WorkOrderStatus CurrentStatus { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private WorkOrderStatusUpdateDTO Model = new();
    private List<IntItemModel>? StatusOptions;
    private bool IsSaving;
    private string? ValidationMessage;

    protected override async Task OnInitializedAsync()
    {
        Model.WorkOrderId = WorkOrderId;
        Model.Status = CurrentStatus;

        var response = await Repository.GetAsync<List<IntItemModel>>(
            $"/api/v1/workorders/{WorkOrderId}/status-options");

        if (!await Responses.HandleErrorAsync(response))
        {
            StatusOptions = response.Response;
        }
    }

    private async Task SaveAsync()
    {
        if (IsSaving)
        {
            return;
        }

        ValidationMessage = null;

        if (string.IsNullOrWhiteSpace(Model.Comment))
        {
            ValidationMessage = Localizer["Status_CommentRequired"];
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync(
                "/api/v1/workorders/status",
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

    private void StatusChanged(ChangeEventArgs eventArgs)
    {
        if (int.TryParse(eventArgs.Value?.ToString(), out int value)
            && Enum.IsDefined(typeof(WorkOrderStatus), value))
        {
            Model.Status = (WorkOrderStatus)value;
        }
    }

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
