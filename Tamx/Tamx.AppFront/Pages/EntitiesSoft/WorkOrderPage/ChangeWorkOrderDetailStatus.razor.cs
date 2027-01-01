using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.AppFront.Shared;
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
    public int InitialTab { get; set; } = 1;

    [Parameter]
    public Guid WorkOrderDetailId { get; set; }

    [Parameter]
    public WorkOrderDetailStatus CurrentStatus { get; set; }

    [Parameter]
    public string ApiBaseUrl { get; set; } = "/api/v1/workorderdetails";

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public string? ServiceName { get; set; }

    [Parameter]
    public string? OrderInfo { get; set; }

    [Parameter]
    public string? TechnicianName { get; set; }

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    private WorkOrderDetailStatusUpdateDTO Model = new();
    private List<IntItemModel>? StatusOptions;
    private bool IsSaving;
    private string? ValidationMessage;
    private int SelectedTab = 1;
    private int PhotoCount;

    //Los tres pasos del servicio; "en pruebas" solo aparece en registros anteriores
    private WorkOrderDetailStatus[] Steps => CurrentStatus == WorkOrderDetailStatus.Testing
        ? [WorkOrderDetailStatus.Pending, WorkOrderDetailStatus.InProgress, WorkOrderDetailStatus.Testing, WorkOrderDetailStatus.Done]
        : [WorkOrderDetailStatus.Pending, WorkOrderDetailStatus.InProgress, WorkOrderDetailStatus.Done];

    private bool CanSelect(WorkOrderDetailStatus step) => StatusOptions?.Any(item => item.Value == (int)step) == true;

    private string? StepLabel(WorkOrderDetailStatus step)
    {
        if (step == CurrentStatus) return Localizer[nameof(Resource.Status_Current)];
        if (step == Model.Status) return Localizer[nameof(Resource.Status_Selected)];
        return CanSelect(step) ? Localizer[nameof(Resource.Status_ChangeTo)] : null;
    }

    private static string StepIcon(WorkOrderDetailStatus step) => step switch
    {
        WorkOrderDetailStatus.Pending => "fa fa-clock",
        WorkOrderDetailStatus.InProgress => "fa fa-wrench",
        WorkOrderDetailStatus.Testing => "fa fa-vial",
        _ => "fa fa-check"
    };

    private string StepCss(WorkOrderDetailStatus step)
    {
        if (step == Model.Status && step != CurrentStatus) return "is-on";
        if (step == CurrentStatus) return "is-current";
        return CanSelect(step) ? string.Empty : "is-off";
    }

    private string StatusName(WorkOrderDetailStatus status) => EnumMultilLanguage.GetLocalizedName(status);

    protected override async Task OnInitializedAsync()
    {
        SelectedTab = InitialTab;
        Model.WorkOrderDetailId = WorkOrderDetailId;
        Model.Status = CurrentStatus;

        var response = await Repository.GetAsync<List<IntItemModel>>(
            $"{ApiBaseUrl}/{WorkOrderDetailId}/status-options");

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
