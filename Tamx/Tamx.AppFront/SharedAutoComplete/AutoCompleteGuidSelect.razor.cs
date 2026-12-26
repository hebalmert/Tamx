using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;

namespace Tamx.AppFront.SharedAutoComplete;

public partial class AutoCompleteGuidSelect
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler ResponseHandler { get; set; } = null!;

    [Parameter] public string Label { get; set; } = "Buscar";
    [Parameter] public string ApiUrl { get; set; } = null!;
    [Parameter] public int MinLength { get; set; } = 3;
    [Parameter] public EventCallback<GuidItemModel> OnSelected { get; set; }
    [Parameter] public EventCallback OnCleared { get; set; }
    [Parameter] public string LabelWidth { get; set; } = "150px";
    [Parameter] public string? Icon { get; set; }
    [Parameter] public string Placeholder { get; set; } = "Escriba para buscar...";

    //Para cargar desde Edit un dato ya existente
    [Parameter] public Guid? Value { get; set; }
    [Parameter] public string? ValueText { get; set; }

    private string SearchText = "";
    private int SelectedIndex = -1;
    private List<GuidItemModel>? Results;
    private CancellationTokenSource? cts;

    protected override void OnParametersSet()
    {
        if (Value != null && !string.IsNullOrWhiteSpace(ValueText))
        {
            SearchText = ValueText;
        }
    }

    private async Task OnSearchChanged()
    {
        if (SearchText.Length < MinLength)
        {
            cts?.Cancel();
            Results = null;

            if (SearchText.Length == 0)
            {
                await OnCleared.InvokeAsync();
            }

            return;
        }

        cts?.Cancel();
        cts = new CancellationTokenSource();

        try
        {
            var response = await Repository.GetAsync<List<GuidItemModel>>(
                $"{ApiUrl}?filter={Uri.EscapeDataString(SearchText)}",
                cts.Token
            );

            if (!await ResponseHandler.HandleErrorAsync(response))
            {
                Results = response.Response;
            }
        }
        catch
        {
            // Ignorar cancelaciones
        }
    }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        if (Results == null || Results.Count == 0)
            return;

        if (e.Key == "ArrowDown")
        {
            SelectedIndex = (SelectedIndex + 1) % Results.Count;
        }
        else if (e.Key == "ArrowUp")
        {
            SelectedIndex = (SelectedIndex - 1 + Results.Count) % Results.Count;
        }
        else if (e.Key == "Enter")
        {
            if (SelectedIndex >= 0)
            {
                await SelectItem(Results[SelectedIndex]);
            }
        }
    }

    private async Task SelectItem(GuidItemModel item)
    {
        SearchText = item.Name!;
        Results = null;
        await OnSelected.InvokeAsync(item);
    }
}
