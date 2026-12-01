namespace glossaryApi.Models
{
    public class NotificationSetting
    {
        public int NotificationSettingId { get; set; }
        public string? SuggestionNotificationEmail { get; set; }
        public string? SenderEmail { get; set; }
    }
}

