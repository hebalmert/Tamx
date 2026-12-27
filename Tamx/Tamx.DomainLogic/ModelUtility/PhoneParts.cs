namespace Tamx.DomainLogic.ModelUtility;

public static class PhoneParts
{
    public static bool IsComplete(string? codeCountry, string? codeNumber, string? number)
    {
        return !string.IsNullOrWhiteSpace(codeCountry)
            && !string.IsNullOrWhiteSpace(codeNumber)
            && !string.IsNullOrWhiteSpace(number);
    }
}
