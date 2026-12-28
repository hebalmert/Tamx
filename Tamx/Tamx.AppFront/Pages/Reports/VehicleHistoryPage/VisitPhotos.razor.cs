using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Reports.VehicleHistoryPage;

//Fotos de una visita: como entro el vehiculo y el antes y despues de cada servicio
public partial class VisitPhotos
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired] public VehicleVisitDTO Visit { get; set; } = null!;

    private List<(string? Url, string Caption)>? Pictures;

    protected override async Task OnInitializedAsync()
    {
        List<(string? Url, string Caption)> pictures = [];

        if (Visit.EntryPhotos > 0)
        {
            var response = await Repository.GetAsync<List<WorkOrderEntryPhotoDTO>>($"api/v1/workorderentryphotos/{Visit.WorkOrderId}");

            if (!await Responses.HandleErrorAsync(response))
            {
                pictures.AddRange((response.Response ?? []).Select(photo => (photo.Url, ViewName(photo.View))));
            }
        }

        foreach (var service in Visit.Services.Where(item => item.Photos > 0))
        {
            foreach (var type in new[] { WorkOrderImageType.Before, WorkOrderImageType.After })
            {
                var response = await Repository.GetAsync<List<WorkOrderDetailImage>>($"api/v1/workorderdetailimages/{service.WorkOrderDetailId}/{(int)type}");
                if (await Responses.HandleErrorAsync(response)) continue;

                string name = Localizer[type == WorkOrderImageType.Before ? nameof(Resource.Photo_Before) : nameof(Resource.Photo_After)];
                pictures.AddRange((response.Response ?? []).Select(image => (image.ImageFullPath, $"{service.Name} · {name}")));
            }
        }

        Pictures = pictures;
    }

    private string ViewName(EntryPhotoView view) => Localizer[view switch
    {
        EntryPhotoView.Front => nameof(Resource.Photo_Front),
        EntryPhotoView.Rear => nameof(Resource.Photo_Rear),
        EntryPhotoView.Left => nameof(Resource.Photo_Left),
        EntryPhotoView.Right => nameof(Resource.Photo_Right),
        EntryPhotoView.Dashboard => nameof(Resource.Photo_Dashboard),
        _ => nameof(Resource.History_SeePhotos)
    }];

    private Task CloseAsync() => Modal.CloseAsync(ModalResult.Cancel());
}
