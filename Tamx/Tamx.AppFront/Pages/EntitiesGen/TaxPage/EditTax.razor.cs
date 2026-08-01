using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesGen.TaxPage;

public partial class EditTax
{
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private Tax? _Tax;
    private bool IsSaving;
    private const string BaseUrl = "/api/v1/taxes";

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await _repository.GetAsync<Tax>($"{BaseUrl}/{Id}");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
            return;

        _Tax = responseHttp.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || _Tax is null)
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PutAsync(BaseUrl, _Tax);

            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await _modalService.CloseAsync(ModalResult.Cancel());
    }
}
