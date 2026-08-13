using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesGen.DocumentTypePage;

public partial class EditDocumentType
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private DocumentType? DocumentType;
    private bool IsSaving;
    private const string BaseUrl = "/api/v1/documenttypes";

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<DocumentType>($"{BaseUrl}/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        DocumentType = response.Response;
    }

    private async Task EditAsync()
    {
        if (IsSaving || DocumentType is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync(BaseUrl, DocumentType);

            if (await Responses.HandleErrorAsync(response))
            {
                return;
            }

            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
