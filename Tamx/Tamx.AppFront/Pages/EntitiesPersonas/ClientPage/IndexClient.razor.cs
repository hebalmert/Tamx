using Tamx.AppFront.Pages.Entities.SoftSecPage;
using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPersonas;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPage;

public partial class IndexClient
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private const string BaseUrl = "api/v1/clients";
    private const int PageSize = 15;

    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;

    public List<Client>? Clients { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private async Task SelectedPage(int page)
    {
        CurrentPage = page;
        await LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter)
                ? string.Empty
                : $"&filter={Filter}");

        var response = await Repository.GetAsync<List<Client>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        Clients = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.TryParse(response.HttpResponseMessage.Headers.TryGetValues("Counting", out var counting) ? counting.FirstOrDefault() : null, out int records) ? records : 0;

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component = isEdit ? typeof(EditClient) : typeof(CreateClient);
        var parameters = new Dictionary<string, object>
        {
            ["Title"] = Localizer[isEdit ? nameof(Resource.Client_Edit) : nameof(Resource.Client_New)].Value
        };

        if (isEdit)
        {
            parameters["Id"] = id!;
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[isEdit
                        ? nameof(Resource.msg_UpdateSuccessTitle)
                        : nameof(Resource.msg_CreateSuccessTitle)],
                    Localizer[isEdit
                        ? nameof(Resource.msg_UpdateSuccessMessage)
                        : nameof(Resource.msg_CreateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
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
            Localizer[nameof(Resource.msg_DeleteConfirmationTitle)],
            Localizer[nameof(Resource.msg_DeleteConfirmationText)],
            SweetAlertIcon.Success);
    }

    private async Task ResendActivationEmailAsync(Guid id)
    {
        var response = await Repository.PostAsync($"{BaseUrl}/{id}/re-email", new { });

        if (await Responses.HandleErrorAsync(response))
        {
            return;
        }

        await Alerts.FireAsync(
            Localizer[nameof(Resource.ButtonResendEmail)],
            Localizer[nameof(Resource.Client_ActivationSent)],
            SweetAlertIcon.Success);
    }

    private static string GetDisplayName(Client client)
    {
        return string.IsNullOrWhiteSpace(client.BusinessName)
            ? $"{client.FirstName} {client.LastName}".Trim()
            : client.BusinessName;
    }

    //El administrador le apaga la verificacion a quien perdio el telefono
    private async Task ShowModalDosPasosAsync(string userName, string firstName, string lastName)
    {
        var parameters = new Dictionary<string, object>
        {
            { "UserName", userName },
            { "FullName", $"{firstName} {lastName}" }
        };

        await Modal.ShowAsync(typeof(TwoFactorReset), parameters, async result =>
        {
            if (result.Succeeded)
                await LoadAsync(CurrentPage);
        });
    }
}
