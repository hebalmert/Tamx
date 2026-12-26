using Tamx.Domain.EntitiesSoft;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

public partial class CreateServiceCategory
{
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    private readonly ServiceCategory _ServiceCategory = new() { Active = true };
    private bool IsSaving;

    private async Task Create()
    {
        if (IsSaving)
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync("/api/v1/servicecategories", _ServiceCategory);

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
