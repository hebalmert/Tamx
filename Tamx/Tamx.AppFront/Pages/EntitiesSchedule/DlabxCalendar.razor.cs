using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSchedule;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSchedule;

public partial class TamxCalendar : IAsyncDisposable
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Parameter, EditorRequired]
    public string Endpoint { get; set; } = null!;

    [Parameter, EditorRequired]
    public string SourceRoute { get; set; } = null!;

    [Parameter]
    public bool AppendSourceId { get; set; } = true;

    [Parameter]
    public bool ShowTechnicianFilter { get; set; }

    [Parameter]
    public EventCallback<Guid> OnEventSelected { get; set; }

    private readonly string ElementId = $"dlabx-calendar-{Guid.NewGuid():N}";
    private DotNetObjectReference<TamxCalendar>? ObjectReference;
    private List<CalendarEventDTO> Events = [];
    private List<GuidItemModel>? Technicians;
    private Guid SelectedTechnicianId;
    private bool DataLoaded;
    private bool CalendarInitialized;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!DataLoaded)
        {
            if (ShowTechnicianFilter)
            {
                await LoadTechniciansAsync();
            }

            await LoadEventsAsync();
            DataLoaded = true;
            await InvokeAsync(StateHasChanged);
            return;
        }

        if (CalendarInitialized)
        {
            return;
        }

        CalendarInitialized = true;
        ObjectReference = DotNetObjectReference.Create(this);
        await JavaScript.InvokeVoidAsync(
            "SpixCalendar.init",
            ElementId,
            ObjectReference,
            Events);
    }

    [JSInvokable]
    public Task OnDateClick(string date)
    {
        return Task.CompletedTask;
    }

    [JSInvokable]
    public async Task OnEventClick(string id)
    {
        CalendarEventDTO? selectedEvent = Events.FirstOrDefault(item =>
            item.id == id);

        if (selectedEvent == null)
        {
            return;
        }

        if (OnEventSelected.HasDelegate)
        {
            await OnEventSelected.InvokeAsync(selectedEvent.sourceId);
            return;
        }

        string destination = AppendSourceId
            ? $"{SourceRoute}/{selectedEvent.sourceId}"
            : SourceRoute;

        Navigation.NavigateTo(destination);
    }

    public async Task ReloadAsync()
    {
        await LoadEventsAsync();
        await JavaScript.InvokeVoidAsync(
            "SpixCalendar.refreshEvents",
            ElementId,
            Events);
    }

    private async Task TechnicianChangedAsync(ChangeEventArgs eventArgs)
    {
        Guid.TryParse(eventArgs.Value?.ToString(), out Guid technicianId);
        SelectedTechnicianId = technicianId;
        await ReloadAsync();
    }

    private async Task LoadTechniciansAsync()
    {
        var response = await Repository.GetAsync<List<GuidItemModel>>(
            "/api/v1/schedule/technician-options");

        if (await Responses.HandleErrorAsync(response))
        {
            Technicians = [];
            return;
        }

        Technicians = response.Response ?? [];
    }

    private async Task LoadEventsAsync()
    {
        DateTime fromUtc = DateTime.UtcNow.AddMonths(-2);
        DateTime toUtc = DateTime.UtcNow.AddMonths(4);
        string url = $"{Endpoint}?fromUtc={fromUtc:o}&toUtc={toUtc:o}";

        if (SelectedTechnicianId != Guid.Empty)
        {
            url += $"&technicianId={SelectedTechnicianId}";
        }
        var response = await Repository.GetAsync<IEnumerable<ScheduleEventDTO>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Events = [];
            return;
        }

        Events = response.Response?
            .Select(item => new CalendarEventDTO
            {
                id = item.Id.ToString(),
                sourceId = item.SourceId,
                title = item.Title,
                start = DateTime.SpecifyKind(item.StartUtc, DateTimeKind.Utc)
                    .ToLocalTime()
                    .Date,
                end = DateTime.SpecifyKind(item.EndUtc, DateTimeKind.Utc)
                    .ToLocalTime()
                    .Date
                    .AddDays(1),
                allDay = item.IsAllDay,
                color = item.Color,
                textColor = item.TextColor
            })
            .ToList() ?? [];
    }

    public ValueTask DisposeAsync()
    {
        ObjectReference?.Dispose();
        return ValueTask.CompletedTask;
    }

    private class CalendarEventDTO
    {
        public string id { get; set; } = string.Empty;
        public Guid sourceId { get; set; }
        public string title { get; set; } = string.Empty;
        public DateTime start { get; set; }
        public DateTime end { get; set; }
        public bool allDay { get; set; }
        public string color { get; set; } = string.Empty;
        public string textColor { get; set; } = string.Empty;
    }
}
