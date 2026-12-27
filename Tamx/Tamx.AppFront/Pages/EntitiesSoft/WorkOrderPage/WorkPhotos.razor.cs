using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class WorkPhotos
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired] public Guid WorkOrderDetailId { get; set; }
    [Parameter] public EventCallback<int> OnCountChanged { get; set; }

    private const string BaseUrl = "api/v1/workorderdetailimages";

    private List<WorkShot> Shots = [];
    private bool IsCameraOpen;
    private int Version;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        List<WorkShot> shots = [];

        foreach (var type in new[] { WorkOrderImageType.Before, WorkOrderImageType.After })
        {
            var response = await Repository.GetAsync<List<WorkOrderDetailImage>>($"{BaseUrl}/{WorkOrderDetailId}/{(int)type}");
            if (await Responses.HandleErrorAsync(response)) return;

            var images = response.Response ?? [];
            string name = Localizer[type == WorkOrderImageType.Before ? nameof(Resource.Photo_Before) : nameof(Resource.Photo_After)];

            for (int number = 1; number <= 2; number++)
            {
                shots.Add(new WorkShot
                {
                    Type = type,
                    Number = number,
                    Name = $"{name} {number}",
                    Image = images.ElementAtOrDefault(number - 1)
                });
            }
        }

        Shots = shots;
        Version++;
        await OnCountChanged.InvokeAsync(Shots.Count(item => item.Image != null));
    }

    private async Task PickAsync(WorkOrderImageType type, InputFileChangeEventArgs args)
    {
        try
        {
            //Se reduce en el navegador antes de enviarla
            var resized = await args.File.RequestImageFileAsync("image/jpeg", 1600, 1200);
            using var memory = new MemoryStream();
            await resized.OpenReadStream(8 * 1024 * 1024).CopyToAsync(memory);
            await UploadAsync((type, Convert.ToBase64String(memory.ToArray())));
        }
        catch (Exception)
        {
            await Alerts.FireAsync(string.Empty, Localizer[nameof(Resource.WorkOrder_PhotoFail)], SweetAlertIcon.Warning);
        }
    }

    //Se guarda apenas se toma, sin esperar al boton Save
    private async Task UploadAsync((WorkOrderImageType Type, string Base64) photo)
    {
        var response = await Repository.PostAsync(BaseUrl, new WorkOrderDetailImageDTO
        {
            WorkOrderDetailId = WorkOrderDetailId,
            ImageType = photo.Type,
            ImgBase64 = photo.Base64
        });

        if (await Responses.HandleErrorAsync(response)) return;

        await LoadAsync();
    }

    private async Task RemoveAsync(Guid imageId)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (confirm.IsDismissed || confirm.Value != "true") return;

        var response = await Repository.DeleteAsync($"{BaseUrl}/{imageId}");
        if (await Responses.HandleErrorAsync(response)) return;

        await LoadAsync();
    }
}
