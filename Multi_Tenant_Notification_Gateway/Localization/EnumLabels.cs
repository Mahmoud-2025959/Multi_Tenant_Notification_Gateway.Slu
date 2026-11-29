using NotificationGateway.Application.Notifications;
using NotificationGateway.Domain.Enums;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// Display labels for the enum values the API returns (GET /api/meta/labels). Keys are the enum names, so a renamed enum
/// value breaks the build here instead of silently losing its label.
/// </summary>
public static class EnumLabels
{
    /// <summary>Group names in the labels response.</summary>
    public static class Groups
    {
        public const string DeliveryStatus = "deliveryStatus";
        public const string Channel = "channel";
        public const string Priority = "priority";
        public const string AttemptOutcome = "attemptOutcome";
        public const string QuotaPeriod = "quotaPeriod";
        public const string Language = "language";
        public const string OverallStatus = "overallStatus";
    }

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> For(bool arabic) => arabic ? Arabic : English;

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Arabic = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
        [Groups.DeliveryStatus] = new Dictionary<string, string>
        {
            [nameof(DeliveryStatus.Accepted)] = "تم الاستلام", [nameof(DeliveryStatus.Queued)] = "في الانتظار",
            [nameof(DeliveryStatus.Processing)] = "جاري الإرسال", [nameof(DeliveryStatus.Sent)] = "تم الإرسال",
            [nameof(DeliveryStatus.Delivered)] = "تم التسليم", [nameof(DeliveryStatus.Failed)] = "فشل",
            [nameof(DeliveryStatus.Retrying)] = "إعادة محاولة", [nameof(DeliveryStatus.DeadLettered)] = "متوقف (Dead letter)",
            [nameof(DeliveryStatus.Cancelled)] = "ملغي", [nameof(DeliveryStatus.Suppressed)] = "لم يُرسل (حسب التفضيلات أو السياسة)",
            [nameof(DeliveryStatus.Uncertain)] = "غير مؤكد"
        },
        [Groups.Channel] = new Dictionary<string, string>
        {
            [nameof(NotificationChannel.InApp)] = "داخل التطبيق", [nameof(NotificationChannel.SignalR)] = "لحظي (SignalR)",
            [nameof(NotificationChannel.Email)] = "البريد الإلكتروني", [nameof(NotificationChannel.Sms)] = "رسالة نصية",
            [nameof(NotificationChannel.WhatsApp)] = "واتساب", [nameof(NotificationChannel.Push)] = "إشعار فوري",
            [nameof(NotificationChannel.Voice)] = "مكالمة صوتية"
        },
        [Groups.Priority] = new Dictionary<string, string>
        {
            [nameof(NotificationPriority.Low)] = "منخفضة", [nameof(NotificationPriority.Normal)] = "عادية",
            [nameof(NotificationPriority.High)] = "عالية", [nameof(NotificationPriority.Critical)] = "حرجة"
        },
        [Groups.AttemptOutcome] = new Dictionary<string, string>
        {
            [nameof(AttemptOutcome.Accepted)] = "قبلها المزوّد", [nameof(AttemptOutcome.TransientFailure)] = "فشل مؤقت",
            [nameof(AttemptOutcome.ProviderFailure)] = "خطأ من المزوّد", [nameof(AttemptOutcome.RecipientRejected)] = "المستلم مرفوض",
            [nameof(AttemptOutcome.Uncertain)] = "غير مؤكد", [nameof(AttemptOutcome.Skipped)] = "تم تخطيه (Circuit مفتوح)"
        },
        [Groups.QuotaPeriod] = new Dictionary<string, string> { [nameof(QuotaPeriod.Daily)] = "يومي", [nameof(QuotaPeriod.Monthly)] = "شهري" },
        [Groups.Language] = new Dictionary<string, string> { [nameof(TemplateLanguage.Ar)] = "العربية", [nameof(TemplateLanguage.En)] = "الإنجليزية" },
        [Groups.OverallStatus] = new Dictionary<string, string>
        {
            [OverallStatuses.Delivered] = "تم التسليم", [OverallStatuses.Sent] = "تم الإرسال", [OverallStatuses.InProgress] = "جاري التنفيذ",
            [OverallStatuses.PartiallyDelivered] = "تسليم جزئي", [OverallStatuses.Failed] = "فشل", [OverallStatuses.Empty] = "بدون عمليات توصيل"
        }
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> English = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
        [Groups.DeliveryStatus] = new Dictionary<string, string>
        {
            [nameof(DeliveryStatus.Accepted)] = "Accepted", [nameof(DeliveryStatus.Queued)] = "Queued", [nameof(DeliveryStatus.Processing)] = "Processing",
            [nameof(DeliveryStatus.Sent)] = "Sent", [nameof(DeliveryStatus.Delivered)] = "Delivered", [nameof(DeliveryStatus.Failed)] = "Failed",
            [nameof(DeliveryStatus.Retrying)] = "Retrying", [nameof(DeliveryStatus.DeadLettered)] = "Dead-lettered",
            [nameof(DeliveryStatus.Cancelled)] = "Cancelled", [nameof(DeliveryStatus.Suppressed)] = "Suppressed (preference or policy)",
            [nameof(DeliveryStatus.Uncertain)] = "Uncertain"
        },
        [Groups.Channel] = new Dictionary<string, string>
        {
            [nameof(NotificationChannel.InApp)] = "In-app", [nameof(NotificationChannel.SignalR)] = "Real-time (SignalR)",
            [nameof(NotificationChannel.Email)] = "E-mail", [nameof(NotificationChannel.Sms)] = "SMS", [nameof(NotificationChannel.WhatsApp)] = "WhatsApp",
            [nameof(NotificationChannel.Push)] = "Push", [nameof(NotificationChannel.Voice)] = "Voice call"
        },
        [Groups.Priority] = new Dictionary<string, string>
        {
            [nameof(NotificationPriority.Low)] = "Low", [nameof(NotificationPriority.Normal)] = "Normal",
            [nameof(NotificationPriority.High)] = "High", [nameof(NotificationPriority.Critical)] = "Critical"
        },
        [Groups.AttemptOutcome] = new Dictionary<string, string>
        {
            [nameof(AttemptOutcome.Accepted)] = "Accepted by provider", [nameof(AttemptOutcome.TransientFailure)] = "Transient failure",
            [nameof(AttemptOutcome.ProviderFailure)] = "Provider error", [nameof(AttemptOutcome.RecipientRejected)] = "Recipient rejected",
            [nameof(AttemptOutcome.Uncertain)] = "Uncertain", [nameof(AttemptOutcome.Skipped)] = "Skipped (circuit open)"
        },
        [Groups.QuotaPeriod] = new Dictionary<string, string> { [nameof(QuotaPeriod.Daily)] = "Daily", [nameof(QuotaPeriod.Monthly)] = "Monthly" },
        [Groups.Language] = new Dictionary<string, string> { [nameof(TemplateLanguage.Ar)] = "Arabic", [nameof(TemplateLanguage.En)] = "English" },
        [Groups.OverallStatus] = new Dictionary<string, string>
        {
            [OverallStatuses.Delivered] = "Delivered", [OverallStatuses.Sent] = "Sent", [OverallStatuses.InProgress] = "In progress",
            [OverallStatuses.PartiallyDelivered] = "Partially delivered", [OverallStatuses.Failed] = "Failed", [OverallStatuses.Empty] = "No deliveries"
        }
    };
}
