using Tamx.Domain.EntitiesSoft;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

public partial class CreateServiceClient
{
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private ServiceClient _ServiceClient = new()
    {
        Active = true,
        ServiceCode = "AUTO"
    };
    private bool IsSaving;

    private async Task Create()
    {
        if (IsSaving)
            return;

        _ServiceClient.ServiceCategoryId = Id;
        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync("/api/v1/serviceclients", _ServiceClient);

            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Return()
        => _modalService.CloseAsync(ModalResult.Cancel());
}
