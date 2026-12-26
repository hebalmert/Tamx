using Tamx.Domain.EntitiesSoft;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesSoft.ProductPage;

public partial class FormProductCategory
{
    [Parameter, EditorRequired]
    public ProductCategory ProductCategory { get; set; } = null!;

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback ReturnAction { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }
}
