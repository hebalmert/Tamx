using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;

namespace Tamx.AppFront.Pages.EntitiesGen.DocumentTypePage;

public partial class IndexDocumentType
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    private const string BaseUrl = "api/v1/documenttypes";
    private const int PageSize = 15;

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;

    public List<DocumentType>? DocumentTypes { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private Task SelectedPage(int page)
    {
        return LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;

        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter)
                ? string.Empty
                : $"&filter={Uri.EscapeDataString(Filter)}");

        var response = await Repository.GetAsync<List<DocumentType>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        DocumentTypes = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.Parse(response.HttpResponseMessage.Headers.GetValues("Counting").FirstOrDefault()!);

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component = isEdit ? typeof(EditDocumentType) : typeof(CreateDocumentType);
        Dictionary<string, object> parameters = new()
        {
            { "Title", isEdit ? "Editar tipo de documento" : "Nuevo tipo de documento" }
        };

        if (isEdit)
        {
            parameters.Add("Id", id!);
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (!result.Succeeded)
            {
                return;
            }

            await LoadAsync(CurrentPage);
            await Alerts.FireAsync(
                isEdit ? "Tipo de documento actualizado" : "Tipo de documento creado",
                isEdit
                    ? "El tipo de documento fue actualizado correctamente."
                    : "El tipo de documento fue creado correctamente.",
                SweetAlertIcon.Success);
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = "Eliminar tipo de documento",
            Text = "¿Desea eliminar este tipo de documento?",
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = "Sí, eliminar",
            CancelButtonText = "Cancelar"
        });

        if (confirm.IsDismissed || confirm.Value != "true")
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await LoadAsync(CurrentPage);
        await Alerts.FireAsync(
            "Tipo de documento eliminado",
            "El tipo de documento fue eliminado correctamente.",
            SweetAlertIcon.Success);
    }
}
