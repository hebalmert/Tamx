using System.Net;

namespace Tamx.xNotification.Templates;

/// <summary>
/// Datos y textos ya localizados requeridos por el correo de activacion.
/// </summary>
public sealed class AccountActivationEmailTemplateModel
{
    public required string Subject { get; init; }
    public required string Title { get; init; }
    public required string Welcome { get; init; }
    public required string UserNameLabel { get; init; }
    public required string TemporaryPasswordLabel { get; init; }
    public required string CaseNotice { get; init; }
    public required string ButtonText { get; init; }
    public required string SecurityNotice { get; init; }
    public required string Footer { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? UserName { get; init; }
    public string? TemporaryPassword { get; init; }
    public required string ConfirmationLink { get; init; }
}

/// <summary>
/// Correo de activacion: entrega las credenciales y el enlace para confirmar.
/// </summary>
public static class AccountActivationEmailTemplate
{
    public static string Build(AccountActivationEmailTemplateModel model)
    {
        string userName = WebUtility.HtmlEncode(model.UserName ?? string.Empty);
        string password = WebUtility.HtmlEncode(model.TemporaryPassword ?? string.Empty);

        string credentials = $"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border:1px solid #c5d3ea;border-radius:10px;">
                <tr>
                    <td style="padding:14px 18px;color:#0b1f44;font-size:14px;font-weight:700;">{model.UserNameLabel}</td>
                    <td align="right" style="padding:14px 18px;color:#0b1f44;font-size:21px;font-weight:800;font-family:Consolas,Menlo,monospace;">{userName}</td>
                </tr>
                <tr>
                    <td style="padding:14px 18px;color:#0b1f44;font-size:14px;font-weight:700;border-top:1px solid #c5d3ea;">{model.TemporaryPasswordLabel}</td>
                    <td align="right" style="padding:14px 18px;color:#0b1f44;font-size:21px;font-weight:800;font-family:Consolas,Menlo,monospace;border-top:1px solid #c5d3ea;">{password}</td>
                </tr>
            </table>
            <div style="margin-top:8px;color:#6b7690;font-size:12px;">{model.CaseNotice}</div>
            """;

        return EmailLayout.Build(
            model.Subject,
            model.Title,
            $"{model.FirstName} {model.LastName}".Trim(),
            model.Welcome,
            credentials,
            model.ButtonText,
            model.ConfirmationLink,
            model.SecurityNotice,
            model.Footer);
    }
}
