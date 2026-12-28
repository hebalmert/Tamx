using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.SecretProtection;
using Tamx.AppService.InterfacesEmails;
using Tamx.DomainLogic.EntitiesEmailDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xLanguage.Resources;
using Tamx.xNotification.Interfaces;
using Tamx.xNotification.Templates;

namespace Tamx.AppService.ImplementEmails;

//Envia un PDF al cliente con el proveedor de correo de la corporacion. Un fallo nunca tumba la aplicacion
public class DocumentMailService : IDocumentMailService
{
    private readonly DataContext _context;
    private readonly IEmailDeliveryService _delivery;
    private readonly ISecretProtector _protector;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public DocumentMailService(
        DataContext context,
        IEmailDeliveryService delivery,
        ISecretProtector protector,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _delivery = delivery;
        _protector = protector;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<bool>> SendPdfAsync(int corporationId, string? email, string name, string subject, string message, string fileName, byte[] pdf)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email)) return Fail(_localizer[nameof(Resource.Mail_ClientWithoutEmail)]);

            var provider = await _context.EmailProviderSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CorporationId == corporationId && item.Active && item.IsDefault);

            if (provider == null) return Fail(_localizer[nameof(Resource.Generic_CorporationEmailProviderRequired)]);

            string company = await _context.Corporations
                .Where(item => item.CorporationId == corporationId)
                .Select(item => item.Name)
                .FirstOrDefaultAsync() ?? string.Empty;

            var response = await _delivery.SendAsync(new EmailDeliveryDTO
            {
                ProviderType = provider.ProviderType,
                SendGridApiKey = _protector.Unprotect(provider.SendGridApiKeyEncrypted),
                SmtpHost = provider.SmtpHost,
                SmtpPort = provider.SmtpPort ?? 0,
                SmtpUseSsl = provider.SmtpUseSsl,
                SmtpUser = provider.SmtpUser,
                SmtpPassword = _protector.Unprotect(provider.SmtpPasswordEncrypted),
                FromEmail = provider.FromEmail,
                FromName = provider.FromName,
                To = email.Trim(),
                NameTo = name,
                Subject = $"{subject} - {company}",
                Body = DocumentEmailTemplate.Build(company, name, message),
                Attachment = pdf,
                AttachmentName = fileName
            });

            return response.IsSuccess
                ? new ActionResponse<bool> { WasSuccess = true, Result = true }
                : Fail($"{_localizer[nameof(Resource.Mail_NotSent)]} {response.Message}");
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private static ActionResponse<bool> Fail(string message) => new() { WasSuccess = false, Message = message };
}
