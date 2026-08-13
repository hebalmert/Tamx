using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayroll;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPayroll.EmployeePage;

public partial class EditEmployee
{
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private Employee? Employee;

    private const string BaseUrl = "/api/v1/employees";
    private bool isLoading;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        isLoading = true;
        StateHasChanged();

        var responseHttp = await _repository.GetAsync<Employee>($"{BaseUrl}/{Id}");
        isLoading = false;

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            await _modalService.CloseAsync(ModalResult.Cancel());
            return;
        }

        Employee = responseHttp.Response;
    }

    private async Task Edit()
    {
        if (IsSaving || Employee is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PutAsync(BaseUrl, Employee);

            if (await _responseHandler.HandleErrorAsync(responseHttp))
            {
                await _modalService.CloseAsync(ModalResult.Cancel());
                return;
            }

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await _modalService.CloseAsync(ModalResult.Cancel());
    }
}
