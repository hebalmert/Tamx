using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Helper;

//Fechas de los filtros "desde - hasta" de las listas
public static class DateFilter
{
    //Las fechas viajan en UTC; el final es el comienzo del dia siguiente
    public static string Query(DateTime? from, DateTime? to)
    {
        string query = string.Empty;
        if (from is { } start) query += $"&datestart={ToUtc(start)}";
        if (to is { } end) query += $"&dateend={ToUtc(end.AddDays(1))}";

        return query;
    }

    public static DateTime? Parse(ChangeEventArgs args)
    {
        return DateTime.TryParseExact(args.Value?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    private static string ToUtc(DateTime localDate)
    {
        DateTime utc = DateTime.SpecifyKind(localDate, DateTimeKind.Local).ToUniversalTime();

        return Uri.EscapeDataString(utc.ToString("o", CultureInfo.InvariantCulture));
    }
}
