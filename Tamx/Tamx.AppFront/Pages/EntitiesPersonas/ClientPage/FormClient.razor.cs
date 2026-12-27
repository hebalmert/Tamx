using Tamx.Domain.EntitiesPersonas;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPage;

public partial class FormClient
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Parameter, EditorRequired] public Client Client { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }

    //Botones propios de quien abre la ventana, a la izquierda del pie
    [Parameter] public RenderFragment? FooterStart { get; set; }
    private string? ImageUrl;
    private List<GuidItemModel>? DocumentTypes;

    protected override async Task OnInitializedAsync()
    {
        if (IsEditControl) ImageUrl = Client.ImageFullPath;
        var response = await Repository.GetAsync<List<GuidItemModel>>("api/v1/documenttypes/loadCombo");

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/clients");
            return;
        }

        DocumentTypes = response.Response;
    }

    private void DocumentTypeChanged(ChangeEventArgs eventArgs)
    {
        Client.DocumentTypeId = Guid.TryParse(eventArgs.Value?.ToString(), out Guid documentTypeId)
            && documentTypeId != Guid.Empty
                ? documentTypeId
                : null;
    }

    private void ImageSelected(string value)
    {
        Client.ImgBase64 = value; ImageUrl = null;
    }
}
