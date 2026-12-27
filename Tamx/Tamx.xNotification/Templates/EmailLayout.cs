using System.Net;

namespace Tamx.xNotification.Templates;

/// <summary>
/// Marco comun de los correos: encabezado, nombre, contenido propio, boton, aviso y pie.
/// Usa tablas y estilos en linea porque los clientes de correo no leen hojas de estilo.
/// </summary>
internal static class EmailLayout
{
    public static string Build(
        string subject,
        string title,
        string recipientName,
        string introduction,
        string content,
        string buttonText,
        string buttonLink,
        string notice,
        string footer)
    {
        string name = WebUtility.HtmlEncode(recipientName);
        string link = WebUtility.HtmlEncode(buttonLink);

        return $"""
            <!doctype html>
            <html>
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{subject}</title></head>
            <body style="margin:0;padding:0;background-color:#dfe6f2;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#dfe6f2"><tr><td align="center" style="padding:30px 12px;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#ffffff" style="max-width:600px;background:#ffffff;border-radius:14px;overflow:hidden;">
                        <tr><td bgcolor="#0e2a5e" style="padding:28px 32px;background-color:#0e2a5e;background-image:repeating-linear-gradient(100deg,transparent 0 74px,rgba(47,123,246,.13) 74px 122px,transparent 122px 168px,rgba(255,255,255,.035) 168px 214px,transparent 214px 300px),linear-gradient(155deg,#0a1c3d 0%,#0e2a5e 48%,#173f82 100%);">
                            <div style="color:#ffc345;font-size:23px;font-weight:800;">{title}</div>
                        </td></tr>
                        <tr><td style="padding:26px 32px 0;">
                            <div style="font-size:26px;font-weight:700;color:#0b1f44;padding-bottom:6px;border-bottom:2px solid #c5d3ea;">{name}</div>
                            <p style="margin:14px 0 16px;color:#0b1f44;font-size:15px;line-height:1.6;">{introduction}</p>
                        </td></tr>
                        <tr><td style="padding:0 32px;">{content}</td></tr>
                        <tr><td align="center" style="padding:22px 32px 8px;">
                            <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="border:1px solid #d7deec;border-radius:8px;box-shadow:3px 3px 0 #7c8ca8;"><tr>
                                <td bgcolor="#2b5fad" style="width:48px;height:46px;text-align:center;color:#ffffff;font-size:20px;border-radius:7px 0 0 7px;"><a href="{link}" style="color:#ffffff;text-decoration:none;">&#10003;</a></td>
                                <td bgcolor="#ffffff" style="padding:0 34px;border-radius:0 7px 7px 0;"><a href="{link}" style="color:#16305e;font-size:15px;font-weight:600;text-decoration:none;line-height:46px;">{buttonText}</a></td>
                            </tr></table>
                        </td></tr>
                        <tr><td style="padding:14px 32px 22px;">
                            <div style="padding:12px 16px;border-radius:10px;background:#eaf1ff;border:1px solid #c5d3ea;color:#0b1f44;font-size:13px;line-height:1.55;">{notice}</div>
                        </td></tr>
                        <tr><td style="padding:14px 32px;border-top:1px solid #c5d3ea;text-align:center;color:#6b7690;font-size:12px;">{footer}</td></tr>
                    </table>
                </td></tr></table>
            </body></html>
            """;
    }
}
