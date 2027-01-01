using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages;

public partial class Dashboard
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;
}
