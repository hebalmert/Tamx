using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class EditOrderPart
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private const string BaseUrl = "api/v1/workorderdetailparts";

    private PartEditDTO? Part;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<PartEditDTO>($"{BaseUrl}/{Id}");

        if (await Responses.HandleErrorAsync(response))
        {
            await Modal.CloseAsync(ModalResult.Cancel());
            return;
        }

        Part = response.Response;
    }

    private void StorageChanged(ChangeEventArgs args)
    {
        Part!.ProductStorageId = Guid.TryParse(args.Value?.ToString(), out Guid id) ? id : Guid.Empty;
    }

    private void PriceChanged(ChangeEventArgs args)
    {
        Part!.PriceLevel = int.TryParse(args.Value?.ToString(), out int level) ? level : 0;
    }

    private async Task SaveAsync()
    {
        if (IsSaving) return;
        IsSaving = true;

        try
        {
            var model = new WorkOrderDetailPart
            {
                WorkOrderDetailPartId = Part!.WorkOrderDetailPartId,
                ProductId = Part.ProductId,
                ProductStorageId = Part.ProductStorageId,
                Quantity = Part.Quantity,
                PriceLevel = Part.PriceLevel
            };

            var response = await Repository.PutAsync(BaseUrl, model);
            if (await Responses.HandleErrorAsync(response)) return;

            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Cancel() => Modal.CloseAsync(ModalResult.Cancel());
}
