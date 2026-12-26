using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Shared;

public partial class ImageGallery
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired] public Guid WorkOrderDetailId { get; set; }
    [Parameter, EditorRequired] public WorkOrderImageType ImageType { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public string? Title { get; set; }
    [Parameter] public string ApiBaseUrl { get; set; } = "api/v1/workorderdetailimages";

    // Tope de fotos de este tipo (0 = sin limite). Para antes/despues se pasa 2.
    [Parameter] public int MaxImages { get; set; }

    private List<WorkOrderDetailImage>? Images;
    private bool IsSaving;
    private int _uploadKey;

    private Guid _loadedDetailId;
    private WorkOrderImageType? _loadedType;

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedDetailId == WorkOrderDetailId && _loadedType == ImageType)
        {
            return;
        }

        _loadedDetailId = WorkOrderDetailId;
        _loadedType = ImageType;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        Images = null;
        await InvokeAsync(StateHasChanged);

        var response = await Repository.GetAsync<List<WorkOrderDetailImage>>(
            $"{ApiBaseUrl}/{WorkOrderDetailId}/{(int)ImageType}");

        if (await Responses.HandleErrorAsync(response))
        {
            Images = new List<WorkOrderDetailImage>();
            return;
        }

        Images = response.Response ?? new List<WorkOrderDetailImage>();
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnImageSelectedAsync(string base64)
    {
        if (IsSaving || string.IsNullOrWhiteSpace(base64))
        {
            return;
        }

        IsSaving = true;

        try
        {
            var model = new WorkOrderDetailImageDTO
            {
                WorkOrderDetailId = WorkOrderDetailId,
                ImageType = ImageType,
                ImgBase64 = base64
            };

            var response = await Repository.PostAsync(ApiBaseUrl, model);

            if (await Responses.HandleErrorAsync(response))
            {
                return;
            }

            _uploadKey++;
            await LoadAsync();
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task DeleteAsync(Guid imageId)
    {
        var result = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (result.IsDismissed || result.Value != "true")
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{ApiBaseUrl}/{imageId}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await LoadAsync();
    }
}
