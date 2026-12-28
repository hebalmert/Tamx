using System.Net;

namespace Tamx.xNotification.Templates;

//Correo que acompana un documento adjunto
public static class DocumentEmailTemplate
{
    public static string Build(string company, string recipientName, string message)
    {
        string title = WebUtility.HtmlEncode(company);
        string name = WebUtility.HtmlEncode(recipientName);
        string text = WebUtility.HtmlEncode(message);

        return $"""
            <!doctype html>
            <html>
            <head><meta charset="utf-8"></head>
            <body style="margin:0;padding:30px 12px;background-color:#dfe6f2;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0"><tr><td align="center">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#ffffff" style="max-width:600px;border-radius:14px;overflow:hidden;">
                        <tr><td bgcolor="#0e2a5e" style="padding:28px 32px;color:#ffc345;font-size:23px;font-weight:800;">{title}</td></tr>
                        <tr><td style="padding:26px 32px;color:#0b1f44;">
                            <div style="font-size:22px;font-weight:700;padding-bottom:6px;border-bottom:2px solid #c5d3ea;">{name}</div>
                            <p style="margin:14px 0 0;font-size:15px;line-height:1.6;">{text}</p>
                        </td></tr>
                    </table>
                </td></tr></table>
            </body></html>
            """;
    }
}
