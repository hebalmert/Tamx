using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

public partial class WorkOrderPayments
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid WorkOrderId { get; set; }
    [Parameter] public decimal Total { get; set; }

    private const string BaseUrl = "api/v1/workorderpayments";

    private List<WorkOrderPayment>? Payments { get; set; }
    private WorkOrderPayment Model { get; set; } = new() { PaymentMethod = PaymentMethod.Cash };
    private bool IsSaving { get; set; }

    private decimal Abonado => Payments?.Sum(item => item.Amount) ?? 0;
    private decimal Saldo => Total - Abonado;

    protected override async Task OnInitializedAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<List<WorkOrderPayment>>($"{BaseUrl}/{WorkOrderId}");
        if (!await Responses.HandleErrorAsync(response))
        {
            Payments = response.Response ?? [];
        }
    }

    private void MethodChanged(ChangeEventArgs args)
    {
        if (int.TryParse(args.Value?.ToString(), out int value))
        {
            Model.PaymentMethod = (PaymentMethod)value;
        }
    }

    private async Task AddAsync()
    {
        if (IsSaving) return;
        IsSaving = true;

        try
        {
            Model.WorkOrderId = WorkOrderId;
            var response = await Repository.PostAsync(BaseUrl, Model);
            if (await Responses.HandleErrorAsync(response)) return;

            Model = new WorkOrderPayment { PaymentMethod = PaymentMethod.Cash };
            await LoadAsync();
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task DeleteAsync(Guid id)
    {
        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");
        if (!await Responses.HandleErrorAsync(response))
        {
            await LoadAsync();
        }
    }

    private static string MethodName(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.Card => "Tarjeta",
        PaymentMethod.Transfer => "Transferencia",
        PaymentMethod.Check => "Cheque",
        _ => "Otro"
    };

    private async Task Return() => await Modal.CloseAsync(ModalResult.Cancel());
}
