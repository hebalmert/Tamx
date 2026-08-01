using Tamx.Domain.EntitiesPersonas;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.PatientPage;

public partial class FormPatient
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Parameter, EditorRequired] public Patient Patient { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }
    private string? ImageUrl;
    protected override void OnInitialized()
    {
        if (IsEditControl)
        {
            ImageUrl = Patient.ImageFullPath;
        }
    }
    private void ImageSelected(string value) { Patient.ImgBase64 = value; ImageUrl = null; }
}
