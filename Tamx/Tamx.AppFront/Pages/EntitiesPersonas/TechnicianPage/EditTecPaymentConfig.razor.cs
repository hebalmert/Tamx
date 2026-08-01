using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesTechnical;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPersonas.TechnicianPage;

public partial class EditTecPaymentConfig
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Parameter]
    public Guid TechnicianId { get; set; }

    [Parameter]
    public string? TechnicianName { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private const string BaseUrl = "/api/v1/tecPaymentConfigs";
    private TecPaymentConfig? PaymentConfig;
    private bool IsLoading = true;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var response = await Repository.GetAsync<TecPaymentConfig>($"{BaseUrl}/technician/{TechnicianId}");
            if (await Responses.HandleErrorAsync(response))
            {
                await Modal.CloseAsync(ModalResult.Cancel());
                return;
            }
            PaymentConfig = response.Response;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task EditAsync()
    {
        if (IsSaving || PaymentConfig is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PutAsync(BaseUrl, PaymentConfig);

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

    private Task Return()
    {
        return Modal.CloseAsync(ModalResult.Cancel());
    }
}
