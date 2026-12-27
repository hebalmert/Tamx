using Microsoft.AspNetCore.Components;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.Shared;

public partial class WorkshopSelect
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;

    [Parameter] public Guid? Value { get; set; }
    [Parameter] public EventCallback<Guid?> ValueChanged { get; set; }

    private List<GuidItemModel>? Workshops;

    protected override async Task OnInitializedAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>("api/v1/workshops/loadCombo");
        if (await Responses.HandleErrorAsync(response)) return;

        Workshops = response.Response;
    }

    private Task Changed(ChangeEventArgs args)
    {
        Guid? id = Guid.TryParse(args.Value?.ToString(), out Guid value) && value != Guid.Empty ? value : null;

        return ValueChanged.InvokeAsync(id);
    }
}
