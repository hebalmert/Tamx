using Tamx.Domain.EntitiesPersonas;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.TechnicianPage;

public partial class FormTechnician
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Parameter, EditorRequired] public Technician Technician { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }

    //Botones propios de quien abre la ventana, a la izquierda del pie
    [Parameter] public RenderFragment? FooterStart { get; set; }
    private string? ImageUrl;
    protected override void OnInitialized()
    {
        if (IsEditControl)
        {
            ImageUrl = Technician.ImageFullPath;
        }
    }
    private void ImageSelected(string imageBase64) { Technician.ImgBase64 = imageBase64; ImageUrl = null; }
}
