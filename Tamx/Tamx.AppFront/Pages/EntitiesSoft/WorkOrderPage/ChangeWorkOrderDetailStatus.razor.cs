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

public partial class ChangeWorkOrderDetailStatus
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
    public Guid WorkOrderDetailId { get; set; }

    [Parameter]
    public WorkOrderDetailStatus CurrentStatus { get; set; }

    [Parameter]
    public string ApiBaseUrl { get; set; } = "/api/v1/workorderdetails";

    [Parameter]
    public string? Title { get; set; }

    private WorkOrderDetailStatusUpdateDTO Model = new();
    private List<IntItemModel>? StatusOptions;
    private bool IsSaving;
    private string? ValidationMessage;
    private WorkOrderImageType? GalleryType;

    private void ToggleGallery(WorkOrderImageType imageType)
    {
        GalleryType = GalleryType == imageType ? null : imageType;
    }

    protected override async Task OnInitializedAsync()
    {
        Model.WorkOrderDetailId = WorkOrderDetailId;
        Model.Status = CurrentStatus;

        var response = await Repository.GetAsync<List<IntItemModel>>(
            $"{ApiBaseUrl}/{WorkOrderDetailId}/status-options");

        if (!await Responses.HandleErrorAsync(response))
        {
            StatusOptions = response.Response;
        }
    }

    private void StatusChanged(ChangeEventArgs eventArgs)
    {
        if (int.TryParse(eventArgs.Value?.ToString(), out int value)
            && Enum.IsDefined(typeof(WorkOrderDetailStatus), value))
        {
            Model.Status = (WorkOrderDetailStatus)value;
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
                $"{ApiBaseUrl}/status",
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
