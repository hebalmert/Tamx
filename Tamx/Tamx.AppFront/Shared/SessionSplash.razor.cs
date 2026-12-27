using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Shared;

public partial class SessionSplash
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
}
