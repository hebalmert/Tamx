using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayroll;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayroll.EmployeePage;

public partial class FormEmployee
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    [Parameter, EditorRequired] public Employee Employee { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter, EditorRequired] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }

    private bool FromUsers;

    private string DisplayName
    {
        get
        {
            string name = $"{Employee.FirstName} {Employee.LastName}".Trim();
            return name.Length > 0 ? name : Localizer[nameof(Resource.Employee_New)];
        }
    }

    private string Subtitle
    {
        get
        {
            if (IsEditControl) return Employee.Position ?? string.Empty;
            return Localizer[FromUsers ? nameof(Resource.Employee_Brought) : nameof(Resource.Employee_NotLinked)];
        }
    }

    private async Task UserSelected(GuidItemModel item)
    {
        var response = await _repository.GetAsync<Employee>($"api/v1/employees/users/{item.Value}");
        if (await _responseHandler.HandleErrorAsync(response)) return;

        Employee data = response.Response!;
        Employee.FirstName = data.FirstName;
        Employee.LastName = data.LastName;
        Employee.Document = data.Document;
        Employee.Position = data.Position;
        Employee.Email = data.Email;
        Employee.CodeCountry = data.CodeCountry;
        Employee.CodeNumber = data.CodeNumber;
        Employee.PhoneNumber = data.PhoneNumber;
        FromUsers = true;
    }

    private void UserCleared()
    {
        FromUsers = false;
    }
}
