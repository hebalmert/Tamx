using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class EntryPhotos
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    //Guardadas y por guardar; la lista es de la ventana que las envia al pulsar Save
    [Parameter, EditorRequired]
    public List<WorkOrderEntryPhotoDTO> Photos { get; set; } = null!;

    //Recibida la orden, las fotos guardadas ya no se borran
    [Parameter]
    public bool Locked { get; set; }

    [Parameter]
    public EventCallback OnChanged { get; set; }

    [Parameter]
    public string? Plate { get; set; }

    private bool IsCameraOpen;
    private int damageKey;

    private async Task AddAsync(EntryPhotoView view, InputFileChangeEventArgs args)
    {
        try
        {
            //Se reduce en el navegador antes de enviarla
            var resized = await args.File.RequestImageFileAsync("image/jpeg", 1600, 1200);
            using var memory = new MemoryStream();
            await resized.OpenReadStream(8 * 1024 * 1024).CopyToAsync(memory);
            string base64 = Convert.ToBase64String(memory.ToArray());

            Photos.Add(new WorkOrderEntryPhotoDTO
            {
                View = view,
                ImgBase64 = base64,
                Url = $"data:image/jpeg;base64,{base64}"
            });

            damageKey++;
            await OnChanged.InvokeAsync();
        }
        catch (Exception)
        {
            await Alerts.FireAsync(string.Empty, Localizer[nameof(Resource.WorkOrder_PhotoFail)], SweetAlertIcon.Warning);
        }
    }

    private async Task RemoveAsync(WorkOrderEntryPhotoDTO photo)
    {
        //La que ya esta guardada se borra en el servidor, previa confirmacion
        if (photo.Id != Guid.Empty)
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

            var response = await Repository.DeleteAsync($"api/v1/workorderentryphotos/{photo.Id}");

            if (await Responses.HandleErrorAsync(response)) return;
        }

        Photos.Remove(photo);
        await OnChanged.InvokeAsync();
    }

    private string ViewName(EntryPhotoView view) => view switch
    {
        EntryPhotoView.Front => Localizer[nameof(Resource.Photo_Front)],
        EntryPhotoView.Rear => Localizer[nameof(Resource.Photo_Rear)],
        EntryPhotoView.Left => Localizer[nameof(Resource.Photo_Left)],
        EntryPhotoView.Right => Localizer[nameof(Resource.Photo_Right)],
        EntryPhotoView.Dashboard => Localizer[nameof(Resource.Photo_Dashboard)],
        EntryPhotoView.Interior => Localizer[nameof(Resource.Photo_Interior)],
        _ => Localizer[nameof(Resource.Photo_Damage)]
    };

    private string Caption(WorkOrderEntryPhotoDTO photo) => ViewName(photo.View) + " · "
        + (photo.DateCreated?.ToLocalTime().ToString("MM/dd/yyyy HH:mm") ?? Localizer[nameof(Resource.WorkOrder_PhotoPending)].Value);

    private bool CanRemove(WorkOrderEntryPhotoDTO photo) => photo.Id == Guid.Empty || !Locked;
}
