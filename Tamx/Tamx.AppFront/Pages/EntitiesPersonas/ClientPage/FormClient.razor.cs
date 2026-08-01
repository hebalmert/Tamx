using Tamx.Domain.EntitiesPersonas;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPage;

public partial class FormClient
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Parameter, EditorRequired] public Client Client { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }
    private string? ImageUrl;

    protected override void OnInitialized()
    {
        if (IsEditControl) ImageUrl = Client.ImageFullPath;
    }

    private void ImageSelected(string value)
    {
        Client.ImgBase64 = value; ImageUrl = null;
    }
}
