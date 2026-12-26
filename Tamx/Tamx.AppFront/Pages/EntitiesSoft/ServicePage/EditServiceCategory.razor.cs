using Tamx.Domain.EntitiesSoft;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.ServicePage;

public partial class EditServiceCategory
{
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private ServiceCategory? _ServiceCategory;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await _repository.GetAsync<ServiceCategory>($"/api/v1/servicecategories/{Id}");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            await _modalService.CloseAsync(ModalResult.Cancel());
            return;
        }

        _ServiceCategory = responseHttp.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || _ServiceCategory is null)
            return;

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PutAsync("/api/v1/servicecategories", _ServiceCategory);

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
