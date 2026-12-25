using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront;

public partial class App
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
}
