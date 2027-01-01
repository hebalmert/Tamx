using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.ProductPage;

public partial class ProductPhotos
{
    private const long MaxSize = 10 * 1024 * 1024; // 10MB

    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter] public string? ImageUrl1 { get; set; }
    [Parameter] public string? ImageUrl2 { get; set; }
    [Parameter] public EventCallback<string> Image1Selected { get; set; }
    [Parameter] public EventCallback<string> Image2Selected { get; set; }

    private string? NewImage1;
    private string? NewImage2;
    private int Selected = 1;
    private bool IsZoomed;

    private void Select(int number)
    {
        Selected = number;
    }

    private void OpenZoom()
    {
        IsZoomed = true;
    }

    private void CloseZoom()
    {
        IsZoomed = false;
    }

    //La foto recien cargada manda sobre la del registro. La URL "NoImage" cuenta como sin foto.
    private string? Source(int number)
    {
        string? base64 = number == 1 ? NewImage1 : NewImage2;
        if (!string.IsNullOrWhiteSpace(base64)) return $"data:image/jpeg;base64,{base64}";

        string? url = number == 1 ? ImageUrl1 : ImageUrl2;
        if (string.IsNullOrWhiteSpace(url) || url.Contains("NoImage", StringComparison.OrdinalIgnoreCase)) return null;

        return url;
    }

    private async Task OnFileChange(InputFileChangeEventArgs eventArgs)
    {
        IBrowserFile file = eventArgs.File;
        if (file.Size == 0 || file.Size > MaxSize) return;

        string extension = Path.GetExtension(file.Name).ToLowerInvariant();
        if (extension != ".jpg" && extension != ".jpeg" && extension != ".png") return;

        using Stream stream = file.OpenReadStream(MaxSize);
        using MemoryStream memory = new();
        await stream.CopyToAsync(memory);
        string base64 = Convert.ToBase64String(memory.ToArray());

        if (Selected == 1)
        {
            NewImage1 = base64;
            await Image1Selected.InvokeAsync(base64);
        }
        else
        {
            NewImage2 = base64;
            await Image2Selected.InvokeAsync(base64);
        }
    }
}
