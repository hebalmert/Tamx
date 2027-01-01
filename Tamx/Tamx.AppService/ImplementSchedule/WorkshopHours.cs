using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesSoft;

namespace Tamx.AppService.ImplementSchedule;

// Cuentas sobre el horario de atencion del taller. Las fechas entran y salen en UTC.
public static class WorkshopHours
{
    public static TimeZoneInfo Zone(Workshop? workshop)
    {
        return TimeZoneInfo.TryFindSystemTimeZoneById(workshop?.TimeZoneId ?? string.Empty, out var zone)
            ? zone
            : TimeZoneInfo.Utc;
    }

    public static bool IsOpen(Workshop workshop, DayOfWeek day)
    {
        //El rango puede dar la vuelta a la semana (ej. sabado a jueves)
        return workshop.DayFrom <= workshop.DayTo
            ? day >= workshop.DayFrom && day <= workshop.DayTo
            : day >= workshop.DayFrom || day <= workshop.DayTo;
    }

    // Horas de la orden: las escritas a mano o la suma de sus servicios (minimo una)
    public static int Hours(WorkOrder order)
    {
        int hours = order.EstimatedHours
            ?? order.Details?.Sum(detail => detail.ServiceClient?.EstimatedHours ?? 0)
            ?? 0;

        return Math.Max(hours, 1);
    }

    // Cuando termina un trabajo contando solo las horas en que el taller esta abierto
    public static DateTime End(DateTime startUtc, int hours, Workshop? workshop)
    {
        if (workshop == null || workshop.CloseTime <= workshop.OpenTime) return startUtc.AddHours(hours);

        TimeZoneInfo zone = Zone(workshop);
        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), zone);
        TimeSpan remaining = TimeSpan.FromHours(hours);

        while (true)
        {
            DateTime open = local.Date + workshop.OpenTime.ToTimeSpan();
            DateTime close = local.Date + workshop.CloseTime.ToTimeSpan();

            if (IsOpen(workshop, local.DayOfWeek) && local < close)
            {
                if (local < open) local = open;
                if (remaining <= close - local) break;
                remaining -= close - local;
            }

            local = local.Date.AddDays(1);
        }

        DateTime end = DateTime.SpecifyKind(local + remaining, DateTimeKind.Unspecified);
        return zone.IsInvalidTime(end)
            ? TimeZoneInfo.ConvertTimeToUtc(end.AddHours(1), zone)
            : TimeZoneInfo.ConvertTimeToUtc(end, zone);
    }
}
