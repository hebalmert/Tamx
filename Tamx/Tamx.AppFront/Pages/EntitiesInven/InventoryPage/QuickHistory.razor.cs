using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class QuickHistory
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService Enums { get; set; } = null!;
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter] public Guid ProductId { get; set; }
    [Parameter] public Guid StorageId { get; set; }
    [Parameter] public string? ProductName { get; set; }
    [Parameter] public string? StorageName { get; set; }
    [Parameter] public decimal Stock { get; set; }

    private const string BaseUrl = "api/v1/inventory";

    private List<InventoryMovementDTO>? Movements { get; set; }

    //Solo los ultimos 5 de este producto en esta bodega
    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<InventoryMovementDTO>>($"{BaseUrl}/movements?page=1&recordsnumber=5&guidid={ProductId}&productstorageid={StorageId}");
        if (await Responses.HandleErrorAsync(response))
        {
            Movements = [];
            return;
        }

        Movements = response.Response ?? [];
    }

    private async Task CloseAsync()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }

    //La pantalla que abrio el modal hace la navegacion
    private async Task ViewAllAsync()
    {
        await Modal.CloseAsync(ModalResult.Ok());
    }
}
