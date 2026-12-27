using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPersonas;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPersonas.ClientPage;

public partial class EditClient
{
    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;
    [Inject] private SweetAlertService Alerts { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private Client? Client;
    private bool isLoading;
    private bool IsSaving;
    private bool IsSendingEmail;

    protected override async Task OnInitializedAsync()
    {
        isLoading = true;

        var response = await Repository.GetAsync<Client>($"/api/v1/clients/{Id}");

        isLoading = false;

        if (await Responses.HandleErrorAsync(response))
        {
            await Modal.CloseAsync(ModalResult.Cancel());
            return;
        }

        Client = response.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Client is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            if (!Client.Active)
            {
                Client.CreateAccount = false;
            }

            var response = await Repository.PutAsync("/api/v1/clients", Client);

            if (await Responses.HandleErrorAsync(response))
            {
                return;
            }

            await Modal.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task ResendActivationEmailAsync()
    {
        if (IsSendingEmail || Client is null)
        {
            return;
        }

        IsSendingEmail = true;

        try
        {
            var response = await Repository.PostAsync(
                $"/api/v1/clients/{Client.ClientId}/re-email",
                new { });

            if (await Responses.HandleErrorAsync(response))
            {
                return;
            }

            await Alerts.FireAsync(
                Localizer[nameof(Resource.ButtonResendEmail)],
                Localizer[nameof(Resource.ResendEmail_Success)],
                SweetAlertIcon.Success);
        }
        finally
        {
            IsSendingEmail = false;
        }
    }

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
