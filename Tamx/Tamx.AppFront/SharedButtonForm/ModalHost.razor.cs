using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.SharedButtonForm;

public partial class ModalHost
{
    [Parameter] public Type? ComponentType { get; set; }

    [Parameter] public IDictionary<string, object>? Parameters { get; set; }
}
