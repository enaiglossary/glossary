using System;
using System.Text;
using Azure;
using Azure.Communication.Email;
using Azure.Core;
using glossaryApi.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
namespace glossaryApi.Services
{
    public class EmailNotificationService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailNotificationService> _logger;

        public EmailNotificationService(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<EmailNotificationService> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task NotifySuggestionSubmittedAsync(Suggestions suggestion)
        {
            using var scope = _scopeFactory.CreateScope();
            var settingsService =
                scope.ServiceProvider.GetRequiredService<NotificationSettingsService>();
            var settings = await settingsService.GetNotificationSettingsAsync();
            var recipient = settings.SuggestionNotificationEmail;
            if (string.IsNullOrWhiteSpace(recipient))
            {
                return;
            }

            var connectionString = _configuration["ACS_EMAIL_CONNECTION_STRING"];
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                _logger.LogInformation("Azure Communication Services Email is not configured. Skipping email delivery.");
                return;
            }

            if (string.IsNullOrWhiteSpace(settings.SenderEmail))
            {
                _logger.LogWarning("Azure Communication Services Email sender address is not configured. Skipping email delivery.");
                return;
            }

            try
            {
                var client = new EmailClient(connectionString);
                var message = new EmailMessage(
                    senderAddress: settings.SenderEmail,
                    recipientAddress: recipient,
                    content: new EmailContent("New glossary suggestion received")
                    {
                        PlainText = BuildEmailBody(suggestion)
                    });

                var operation = await client.SendAsync(WaitUntil.Completed, message);
                if (operation.Value.Status == EmailSendStatus.Failed)
                {
                    _logger.LogWarning(
                        "Azure Communication Services Email did not deliver the notification for suggestion {SuggestionId}.",
                        suggestion.SuggestionId);
                    return;
                }

                _logger.LogInformation(
                    "Azure Communication Services Email notification for suggestion {SuggestionId} completed with status {Status}.",
                    suggestion.SuggestionId,
                    operation.Value.Status);
            }
            catch (RequestFailedException ex)
            {
                _logger.LogError(
                    ex,
                    "Azure Communication Services Email failed for suggestion {SuggestionId} with code {ErrorCode}.",
                    suggestion.SuggestionId,
                    ex.ErrorCode);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(
                    ex,
                    "Azure Communication Services Email configuration is invalid for suggestion {SuggestionId}.",
                    suggestion.SuggestionId);
            }
        }

        private static string BuildEmailBody(Suggestions suggestion)
        {
            var builder = new StringBuilder();
            builder.AppendLine("A new glossary suggestion was submitted.");
            builder.AppendLine();

            builder.AppendLine($"Language Code: {suggestion.LanguageCode}");

            if (!string.IsNullOrWhiteSpace(suggestion.SuggestedName))
            {
                builder.AppendLine($"Suggested Name: {suggestion.SuggestedName}");
            }

            if (!string.IsNullOrWhiteSpace(suggestion.Description))
            {
                builder.AppendLine($"Description: {suggestion.Description}");
            }

            if (!string.IsNullOrWhiteSpace(suggestion.Reference))
            {
                builder.AppendLine($"Reference: {suggestion.Reference}");
            }

            if (!string.IsNullOrWhiteSpace(suggestion.Reasoning))
            {
                builder.AppendLine($"Reasoning: {suggestion.Reasoning}");
            }

            if (!string.IsNullOrWhiteSpace(suggestion.Fullname))
            {
                builder.AppendLine($"Fullname: {suggestion.Fullname}");
            }

            if (!string.IsNullOrWhiteSpace(suggestion.Email))
            {
                builder.AppendLine($"Contributor Email: {suggestion.Email}");
            }

            return builder.ToString();
        }
    }
}
