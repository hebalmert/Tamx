namespace Tamx.xNotification.Templates;

public sealed class PasswordRecoveryEmailTemplateModel
{
    public required string Subject { get; init; }
    public required string Title { get; init; }
    public required string Introduction { get; init; }
    public required string Instruction { get; init; }
    public required string ButtonText { get; init; }
    public required string SecurityNotice { get; init; }
    public required string Footer { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string RecoveryLink { get; init; }
}

/// <summary>
/// Correo de recuperacion de clave.
/// </summary>
public static class PasswordRecoveryEmailTemplate
{
    public static string Build(PasswordRecoveryEmailTemplateModel model)
    {
        string instruction = $"""
            <p style="margin:0;color:#0b1f44;font-size:15px;line-height:1.6;text-align:center;">{model.Instruction}</p>
            """;

        return EmailLayout.Build(
            model.Subject,
            model.Title,
            $"{model.FirstName} {model.LastName}".Trim(),
            model.Introduction,
            instruction,
            model.ButtonText,
            model.RecoveryLink,
            model.SecurityNotice,
            model.Footer);
    }
}
