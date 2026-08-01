using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesGen.ZonePage;

public partial class EditZone
{
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private Zone? Zone;

    private const string BaseUrl = "/api/v1/zones";
    private bool isLoading;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        isLoading = true;
        StateHasChanged();

        var responseHttp = await _repository.GetAsync<Zone>($"{BaseUrl}/{Id}");
        isLoading = false;

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            await _modalService.CloseAsync(ModalResult.Cancel());
            return;
        }

        Zone = responseHttp.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Zone is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PutAsync(BaseUrl, Zone);

            if (await _responseHandler.HandleErrorAsync(responseHttp))
            {
                await _modalService.CloseAsync(ModalResult.Cancel());
                return;
            }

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
