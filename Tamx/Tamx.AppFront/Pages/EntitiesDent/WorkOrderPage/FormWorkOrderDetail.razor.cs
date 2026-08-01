using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

public partial class FormWorkOrderDetail
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrderDetail Detail { get; set; } = null!;

    [Parameter, EditorRequired]
    public WorkOrderDetailFormDataDTO? FormData { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    private void ServiceChanged(ChangeEventArgs eventArgs)
    {
        Detail.ServiceClientId = Guid.TryParse(
            eventArgs.Value?.ToString(),
            out Guid id)
            ? id
            : Guid.Empty;
        Detail.ProductId = null;
        Detail.ShadeOptionId = null;
        Detail.Teeth = [];
    }

    private void ProductChanged(ChangeEventArgs eventArgs)
    {
        Detail.ProductId = ParseOptionalGuid(eventArgs.Value);
    }

    private void ProductStorageChanged(ChangeEventArgs eventArgs)
    {
        Detail.ProductStorageId = ParseOptionalGuid(eventArgs.Value);
    }

    private void ShadeChanged(ChangeEventArgs eventArgs)
    {
        Detail.ShadeOptionId = ParseOptionalGuid(eventArgs.Value);
    }

    private void TechnicianChanged(ChangeEventArgs eventArgs)
    {
        Detail.TechnicianId = ParseOptionalGuid(eventArgs.Value);
    }

    private void TeethChanged(ChangeEventArgs eventArgs)
    {
        Detail.Teeth = (eventArgs.Value?.ToString() ?? string.Empty)
            .Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries
                | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(number => new WorkOrderDetailTooth
            {
                ToothNumber = number
            })
            .ToList();
    }

    private bool RequiresProduct()
    {
        return GetService()?.RequiresProduct == true;
    }

    private bool RequiresShade()
    {
        return GetService()?.RequiresShade == true;
    }

    private bool RequiresTeeth()
    {
        return GetService()?.RequiresToothSelection == true;
    }

    private ServiceClient? GetService()
    {
        return FormData?.Services.FirstOrDefault(item =>
            item.ServiceClientId == Detail.ServiceClientId);
    }

    private string GetTeeth()
    {
        return string.Join(
            ", ",
            Detail.Teeth?.Select(item => item.ToothNumber) ?? []);
    }

    private static string GetShadeName(ShadeOption shade)
    {
        return string.IsNullOrWhiteSpace(shade.Code)
            ? shade.Name
            : $"{shade.Code} - {shade.Name}";
    }

    private static Guid? ParseOptionalGuid(object? value)
    {
        return Guid.TryParse(value?.ToString(), out Guid id)
            && id != Guid.Empty
            ? id
            : null;
    }
}
