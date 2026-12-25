using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class AvatarImage
{
    [Parameter] public string? Url { get; set; }

    //Icono cuando no hay foto: cambia segun la entidad (fa fa-truck, fa fa-user, fa fa-building...)
    [Parameter] public string Icon { get; set; } = "fa fa-image";

    [Parameter] public int Size { get; set; } = 90;

    [Parameter] public string? Alt { get; set; }

    //El backend manda la URL de "NoImage" cuando el registro no tiene foto: eso cuenta como sin foto,
    //asi se ve el icono y no el dibujo de la camara tachada.
    private bool HasPhoto =>
        !string.IsNullOrWhiteSpace(Url) &&
        Url!.IndexOf("NoImage", StringComparison.OrdinalIgnoreCase) < 0;
}
