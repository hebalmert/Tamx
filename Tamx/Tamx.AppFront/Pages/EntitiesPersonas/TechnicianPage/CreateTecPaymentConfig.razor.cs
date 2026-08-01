using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPersonas.TechnicianPage;

public partial class CreateTecPaymentConfig
{
    [Inject] private IRepository Repository { get; set; } = null!;

    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid TechnicianId { get; set; }

    [Parameter] public string? TechnicianName { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private const string BaseUrl = "/api/v1/tecPaymentConfigs";
    private TecPaymentConfig PaymentConfig = null!;
    private bool IsSaving;

    protected override void OnInitialized()
    {
        PaymentConfig = new TecPaymentConfig
        {
            TechnicianId = TechnicianId,
            Active = true,
            PaymentMethod = TecPaymentMethod.PercentagePerWork
        };
    }

    private async Task CreateAsync()
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync(BaseUrl, PaymentConfig);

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
