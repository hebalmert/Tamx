using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Shared;

public partial class InputDecimal
{
    [Parameter] public decimal Value { get; set; }
    [Parameter] public EventCallback<decimal> ValueChanged { get; set; }
    [Parameter] public string Format { get; set; } = "N2";
    [Parameter] public string? Suffix { get; set; }
    [Parameter] public string CssClass { get; set; } = "form-control";
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public bool ReadOnly { get; set; }

    private string Text => Value.ToString(Format) + Suffix;

    private async Task SetText(string? text)
    {
        if (!TryRead(text, out decimal value)) return;

        Value = value;
        await ValueChanged.InvokeAsync(value);
    }

    //El ultimo punto o coma seguido de 1 o 2 digitos es el decimal; los demas son de miles.
    //Asi "10.000,50", "10,000.50", "10000.5" y "10.000" se entienden igual en cualquier idioma.
    private static bool TryRead(string? text, out decimal value)
    {
        string clean = new((text ?? string.Empty).Where(c => char.IsDigit(c) || c is '.' or ',' or '-').ToArray());

        int last = clean.LastIndexOfAny(['.', ',']);
        bool hasDecimals = last >= 0 && clean.Length - last - 1 is 1 or 2;

        string whole = (hasDecimals ? clean[..last] : clean).Replace(".", "").Replace(",", "");
        string number = hasDecimals ? $"{whole}.{clean[(last + 1)..]}" : whole;

        return decimal.TryParse(number, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
