using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

//Envia una a una las fotos pendientes de la orden ya guardada
public static class EntryPhotoUpload
{
    public static async Task SendAsync(IRepository repository, HttpResponseHandler responses, Guid workOrderId, List<WorkOrderEntryPhotoDTO> photos)
    {
        foreach (var photo in photos.Where(item => item.Id == Guid.Empty).ToList())
        {
            photo.WorkOrderId = workOrderId;

            var response = await repository.PostAsync("api/v1/workorderentryphotos", new WorkOrderEntryPhotoDTO
            {
                WorkOrderId = workOrderId,
                View = photo.View,
                ImgBase64 = photo.ImgBase64
            });

            //Se muestra el primer error y se detiene; la orden ya quedo guardada
            if (await responses.HandleErrorAsync(response)) return;
        }
    }
}
