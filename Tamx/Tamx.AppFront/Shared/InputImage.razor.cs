using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Tamx.AppFront.Shared;

public partial class InputImage
{
    private string? ImageBase64;
    private string? FileName;
    private bool IsZoomed;

    [Parameter] public string? Label { get; set; }
    [Parameter] public string? ImageUrl { get; set; }
    [Parameter] public EventCallback<string> ImageSelected { get; set; }
    [Parameter] public string PlaceholderIcon { get; set; } = "fa fa-camera";

    protected override void OnInitialized()
    {
        if (string.IsNullOrWhiteSpace(Label))
        {
            Label = "Imagen";
        }
    }

    private void OpenZoom()
    {
        IsZoomed = true;
    }

    private void CloseZoom()
    {
        IsZoomed = false;
    }

    private async Task OnChange(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null || file.Size == 0)
            return;

        var extension = Path.GetExtension(file.Name).ToLowerInvariant();
        if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            return;

        FileName = file.Name;

        try
        {
            using var stream = file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024); // 10MB
            var arrBytes = new byte[file.Size];
            await stream.ReadAsync(arrBytes);
            ImageBase64 = Convert.ToBase64String(arrBytes);
            ImageUrl = null;
            await ImageSelected.InvokeAsync(ImageBase64);
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error leyendo imagen: {ex.Message}");
            ImageBase64 = null;
            FileName = null;
        }
    }

    //La foto recien cargada manda sobre la que llega del registro. La URL "NoImage" del backend
    //cuenta como sin foto: se ve el icono local y no esa imagen.
    private string GetImageSource()
    {
        if (!string.IsNullOrWhiteSpace(ImageBase64))
            return $"data:image/jpeg;base64,{ImageBase64}";

        if (string.IsNullOrWhiteSpace(ImageUrl) || ImageUrl.Contains("NoImage", StringComparison.OrdinalIgnoreCase))
            return string.Empty;

        return ImageUrl;
    }
}
