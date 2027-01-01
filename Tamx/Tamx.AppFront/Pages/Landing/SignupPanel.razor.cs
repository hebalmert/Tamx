using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.Helper;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Landing;

public partial class SignupPanel
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    [Parameter, EditorRequired] public EventCallback OnClose { get; set; }
    [Parameter, EditorRequired] public EventCallback OnLogin { get; set; }

    private const string BaseUrl = "api/v1/public-signup";

    private readonly SignupRequestDTO Model = new();
    private List<Country>? Countries;
    private PlatformTermsDTO? Terms;
    private SignupResultDTO? Done;
    private bool? EmailFree;
    private bool IsSaving;
    private int Step = 1;

    protected override async Task OnInitializedAsync()
    {
        var countries = await _repository.GetAsync<List<Country>>($"{BaseUrl}/countries");
        if (await _responseHandler.HandleErrorAsync(countries)) return;
        Countries = countries.Response;

        var terms = await _repository.GetAsync<PlatformTermsDTO>($"{BaseUrl}/terms");
        if (await _responseHandler.HandleErrorAsync(terms)) return;
        Terms = terms.Response;
    }

    private void CountryChanged(ChangeEventArgs e) => Model.CountryId = int.TryParse(e.Value?.ToString(), out int id) ? id : 0;

    private async Task CheckEmailAsync()
    {
        EmailFree = null;
        if (string.IsNullOrWhiteSpace(Model.Email)) return;

        var response = await _repository.GetAsync<bool>($"{BaseUrl}/email-check?email={Uri.EscapeDataString(Model.Email)}");
        if (await _responseHandler.HandleErrorAsync(response)) return;

        EmailFree = response.Response;
    }

    //El mismo envio sirve para los dos pasos: en el primero solo avanza
    private async Task SubmitAsync()
    {
        if (Step == 1)
        {
            Step = 2;
            return;
        }

        if (IsSaving || !Model.AcceptedTerms) return;

        IsSaving = true;
        try
        {
            Model.AcceptedTermsVersion = Terms?.Version;

            var response = await _repository.PostAsync<SignupRequestDTO, SignupResultDTO>($"{BaseUrl}/register", Model);
            if (await _responseHandler.HandleErrorAsync(response)) return;

            Done = response.Response;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Close() => await OnClose.InvokeAsync();
}
