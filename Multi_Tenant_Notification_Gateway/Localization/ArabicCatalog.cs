using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Common;
using NotificationGateway.Domain.Enums;
using D = NotificationGateway.Domain.Common.DomainMessages;
using A = NotificationGateway.Application.Common.AppMessages;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// Arabic text of every user-facing catalog message, keyed by its code. Placeholders are the same positions as the
/// English template ({0}, {1}, ...); an Arabic text may leave a placeholder out but never add one.
/// </summary>
public static class ArabicCatalog
{
    public static readonly IReadOnlyDictionary<string, string> Messages = Build(new (CatalogMessage Message, string Arabic)[]
    {
        // ---- domain rules
        (D.Tenant.CodeRequired, "كود الجهة مطلوب."),
        (D.Tenant.RateLimitInvalid, "عدد الطلبات في الدقيقة يجب أن يكون أكبر من صفر."),
        (D.Notification.TypeRequired, "نوع الإشعار مطلوب."),
        (D.Notification.TemplateRequired, "كود القالب مطلوب."),
        (D.Notification.DuplicateDelivery, "قناة {0} مضافة بالفعل لهذا المستلم."),
        (D.Delivery.CannotStartProcessing, "لا يمكن تنفيذ هذا الإجراء والحالة الحالية {0}."),
        (D.Delivery.LeaseNotExpired, "مدة حجز عملية التوصيل لم تنتهِ بعد."),
        (D.Delivery.NotProcessing, "عملية التوصيل حالتها {0} والمتوقع جاري الإرسال."),
        (D.Attempt.NegativeUnits, "عدد الوحدات المحاسبية لا يمكن أن يكون سالباً."),
        (D.Attempt.AlreadyCompleted, "المحاولة انتهت بالفعل."),
        (D.Pricing.CostRequired, "تم إرسال عملة بدون سعر للرسالة."),
        (D.Pricing.Negative, "سعر الرسالة لا يمكن أن يكون سالباً."),
        (D.Pricing.Precision, "سعر الرسالة يقبل 6 أرقام عشرية كحد أقصى."),
        (D.Pricing.CurrencyRequired, "العملة مطلوبة عند تحديد سعر (مثل EGP أو USD)."),
        (D.Pricing.CurrencyInvalid, "العملة يجب أن تكون كوداً من 3 حروف حسب ISO 4217 (مثل EGP أو USD)."),
        (D.Provider.KeyRequired, "مفتاح مزوّد الخدمة مطلوب."),
        (D.Provider.NameRequired, "اسم الإعداد مطلوب."),
        (D.Provider.SecretRequired, "الأسرار المشفّرة مطلوبة."),
        (D.Provider.NegativeOrder, "الترتيب يجب أن يكون صفراً أو أكثر."),
        (D.Channel.MaxAttempts, "أقصى عدد للمحاولات يجب أن يكون بين 1 و20."),
        (D.Channel.RetryDelay, "أوقات الانتظار بين المحاولات غير صحيحة."),
        (D.Channel.Timeout, "مهلة مزوّد الخدمة يجب أن تكون بين 1 و120 ثانية."),
        (D.Routing.ChannelsRequired, "قاعدة التوجيه تحتاج قناة واحدة على الأقل."),
        (D.Template.CodeRequired, "كود القالب مطلوب."),
        (D.Template.BodyRequired, "نص القالب مطلوب."),
        (D.Template.InvalidVersion, "رقم الإصدار يجب أن يكون 1 أو أكثر."),
        (D.Preference.QuietHoursIncomplete, "ساعات الهدوء تحتاج وقت بداية ووقت نهاية."),
        (D.Preference.ChannelConflict, "لا يمكن أن تكون القناة مفضّلة ومعطّلة في نفس الوقت."),
        (D.Quota.NegativeLimit, "حد الحصة يجب أن يكون صفراً أو أكثر."),
        (D.Quota.LimitBelowZero, "تقليل الحد بمقدار {0} هيخليه بالسالب (الحد الحالي {1})."),

        // ---- request validation
        (A.Validation.Failed, "يوجد خطأ أو أكثر في البيانات المرسلة."),
        (A.Validation.Required, "الحقل {0} مطلوب."),
        (A.Validation.TooLong, "الحقل {0} طويل جداً."),
        (A.Validation.MaxLength, "الحقل {0} يجب ألا يزيد عن {1} حرفاً."),
        (A.Validation.JsonObjectRequired, "الحقل {0} يجب أن يكون JSON object."),
        (A.Validation.UnknownTimeZone, "المنطقة الزمنية '{0}' غير معروفة."),
        (A.NotFound.Resource, "{0} '{1}' غير موجود."),

        // ---- access
        (A.Access.SystemAdminOnly, "متاح لمدير النظام فقط."),
        (A.Access.SharedTemplatesAdminOnly, "إنشاء قوالب مشتركة متاح لمدير النظام فقط."),
        (A.Access.SharedProvidersAdminOnly, "إنشاء إعدادات مزوّدين مشتركة متاح لمدير النظام فقط."),
        (A.Access.ReencryptAdminOnly, "إعادة تشفير الأسرار متاحة لمدير النظام فقط."),
        (A.Access.UnknownTenant, "جهة غير معروفة."),
        (A.Access.NoTenant, "لا توجد جهة مرتبطة بهذا الطلب."),
        (A.Access.NoUserId, "التوكن لا يحتوي على معرّف المستخدم (sub)."),
        (A.Access.TenantMismatch, "قيمة tenantId في الطلب لا تطابق الجهة المسجّل بها."),
        (A.Access.ForeignTenantWrite, "تم رفض تعديل بيانات ({0}) تخص جهة أخرى."),
        (A.Access.SharedRowWrite, "تعديل البيانات المشتركة ({0}) متاح لمدير النظام فقط."),

        // ---- idempotency
        (A.Idempotency.KeyReused, "مفتاح Idempotency-Key ده اتستخدم قبل كده مع محتوى طلب مختلف."),
        (A.Idempotency.Concurrent, "فيه طلب بنفس Idempotency-Key جاري تنفيذه. أعد المحاولة لتحصل على نتيجته."),
        (A.Idempotency.HeaderBodyMismatch, "قيمة Idempotency-Key في الـ header مختلفة عن القيمة في الـ body."),

        // ---- sending
        (A.Notifications.NoEnabledChannel, "لا توجد قناة مفعّلة تناسب هذا الإشعار (راجع قواعد التوجيه وإعدادات القنوات)."),
        (A.Notifications.TemplateNotFound, "لا يوجد قالب مفعّل '{0}' لقناة {1} (باللغة {2} أو {3})."),
        (A.Notifications.NoReachableRecipient, "لا يمكن الوصول لأي مستلم على القنوات المختارة."),
        (A.Notifications.RecipientRequired, "مطلوب مستلم واحد على الأقل."),
        (A.Notifications.TooManyRecipients, "الحد الأقصى {0} مستلم في الطلب الواحد."),
        (A.Notifications.RecipientAddressRequired, "كل مستلم يحتاج userId أو email أو phone أو deviceToken."),
        (A.Templates.MissingValues, "القالب {0} ({1}/{2}) ناقصه قيم لـ: {3}."),

        // ---- quotas
        (A.Quotas.Exceeded, "الحصة {0} لـ {1} ({2}) هتتجاوز بعدد {3} عملية توصيل."),
        (A.Quotas.AdjustExactlyOne, "ابعت قيمة واحدة بس: Limit أو AdjustBy."),
        (A.Quotas.AdjustByZero, "قيمة AdjustBy لا يمكن أن تكون صفراً."),

        // ---- providers
        (A.Providers.Unknown, "مزوّد الخدمة '{0}' غير معروف."),
        (A.Providers.DisabledByPlatform, "مزوّد الخدمة '{0}' موقوف من إدارة المنصة."),
        (A.Providers.DuplicateInChain, "الإعداد لا يمكن أن يتكرر في سلسلة المزوّدين."),
        (A.Providers.WrongChannel, "الإعداد {0} خاص بقناة {1} وليس {2}."),
        (A.Providers.Inactive, "الإعداد {0} غير مفعّل."),
        (A.Providers.SettingRequired, "الإعداد '{0}' مطلوب."),
        (A.Providers.SecretRequired, "السر '{0}' مطلوب."),
        (A.Providers.SecretsTogether, "السرّين '{0}' و'{1}' لازم يتبعتوا مع بعض."),
        (A.Providers.EitherSettingRequired, "مطلوب الإعداد '{0}' أو '{1}'."),
        (A.Providers.SettingMustBeUrl, "الإعداد '{0}' يجب أن يكون رابطاً كاملاً (absolute URL)."),
        (A.Providers.SettingMustBeHttpsUrl, "الإعداد '{0}' يجب أن يكون رابط https."),
        (A.Providers.SettingMustBeNumber, "الإعداد '{0}' يجب أن يكون رقماً."),
        (A.Providers.SettingAllowedValues, "الإعداد '{0}' يجب أن يكون واحداً من: {1}."),
        (A.Providers.EndpointNotAbsolute, "'{0}' ليس رابطاً كاملاً (absolute URL)."),
        (A.Providers.EndpointNotHttps, "'{0}' لازم يستخدم https."),
        (A.Providers.EndpointHasCredentials, "'{0}' لا يجب أن يحتوي على بيانات دخول."),
        (A.Providers.EndpointUnresolvable, "'{0}': لا يمكن الوصول للعنوان '{1}'."),
        (A.Providers.EndpointPrivate, "'{0}': العنوان '{1}' يشير لشبكة داخلية أو محجوزة، وده غير مسموح."),
        (A.Providers.RegisteredTwice, "مفتاح المزوّد '{0}' متسجّل مرتين."),
        (A.Providers.NoAdapter, "لا يوجد adapter مسجّل للمزوّد '{0}'."),

        // ---- webhooks, tenants, reports
        (A.Webhooks.InvalidSignature, "توقيع الـ Webhook غير صالح."),
        (A.Webhooks.NoReceipts, "مزوّد الخدمة '{0}' لا يرسل إيصالات تسليم."),
        (A.Tenants.CodeTaken, "كود الجهة '{0}' موجود بالفعل."),
        (A.Reports.RangeOrder, "تاريخ البداية (from) يجب أن يكون قبل تاريخ النهاية (to)."),
        (A.Reports.RangeTooLong, "الفترة لا يمكن أن تزيد عن سنة."),
        (A.Reports.UnpricedNote, "{0} رسالة مقبولة ليس لها سعر مسجّل؛ تكلفتها غير معروفة وغير محسوبة في الإجمالي."),
        (A.Reports.ListPriceNote, "{0} رسالة اتبعتت قبل تتبّع تكلفة كل رسالة، ومحسوبة بسعر الكتالوج الحالي."),
        (A.Reports.UncertainNote, "PossibleExtraCost يغطي الرسائل اللي نتيجتها غير مؤكدة (timeout بعد الإرسال)؛ ممكن يكون المزوّد حاسب عليها."),
        (A.Reports.CurrenciesNote, "الإجماليات معروضة لكل عملة لوحدها؛ المبالغ بعملات مختلفة لا تُجمع مع بعض."),

        // ---- warnings and words
        (A.Warnings.ChannelSkipped, "قناة {0} غير مفعّلة لهذه الجهة وتم تخطيها."),
        (A.Warnings.RecipientNoAddress, "المستلم {0} ليس له عنوان على قناة {1}؛ تم تخطيه."),
        (A.Warnings.QuotaDeferred, "الحصة {0} لـ {1} خلصت؛ تم تأجيل {2} عملية توصيل حتى {3:u}."),
        (A.Phrases.AllChannels, "كل القنوات"),
        (A.Phrases.OutcomeUnknown, "النتيجة غير معروفة"),
        (A.Phrases.DeviceRecipient, "(جهاز)"),

        // ---- HTTP layer
        (ApiMessages.Titles.Validation, "البيانات غير صحيحة"),
        (ApiMessages.Titles.BusinessRule, "مخالفة لقواعد العمل"),
        (ApiMessages.Titles.NotFound, "غير موجود"),
        (ApiMessages.Titles.Forbidden, "غير مسموح"),
        (ApiMessages.Titles.TenantAccessDenied, "غير مسموح بالوصول لهذه الجهة"),
        (ApiMessages.Titles.InvalidSignature, "توقيع غير صالح"),
        (ApiMessages.Titles.Conflict, "تعارض"),
        (ApiMessages.Titles.QuotaExceeded, "تم تجاوز الحصة"),
        (ApiMessages.Titles.Unexpected, "خطأ غير متوقع"),
        (ApiMessages.Titles.RateLimited, "تم تجاوز حد الطلبات"),
        (ApiMessages.Titles.Unauthorized, "غير مصرح"),
        (ApiMessages.Titles.InvalidUtf8, "محتوى الطلب ليس UTF-8 صالحاً"),
        (ApiMessages.Auth.Required, "لازم تسجّل دخول (Bearer token)."),
        (ApiMessages.Auth.RoleForbidden, "الصلاحيات بتاعتك لا تسمح بهذا الإجراء."),
        (ApiMessages.Auth.SigningKeyMissing, "لازم يتضبط Jwt:SigningKey (32 حرف على الأقل)."),
        (ApiMessages.Tenancy.UnknownOrInactive, "الجهة غير معروفة أو غير مفعّلة."),
        (ApiMessages.Tenancy.AdminHeaderNotFound, "الجهة المحددة في X-Tenant-Id غير موجودة."),
        (ApiMessages.Tenancy.OwnTenantOnly, "مسموح لك بالوصول لجهتك فقط."),
        (ApiMessages.Tenancy.NotInToken, "التوكن غير مرتبط بأي جهة."),
        (ApiMessages.Tenancy.Inactive, "الجهة غير مفعّلة."),
        (ApiMessages.RateLimits.Tenant, "طلبات كثيرة لهذه الجهة. حاول مرة أخرى بعد قليل."),
        (ApiMessages.RateLimits.Webhook, "طلبات كثيرة. حاول مرة أخرى بعد قليل."),
        (ApiMessages.Concurrency, "البيانات اتعدلت من طلب آخر في نفس الوقت. أعد تحميلها وحاول مرة أخرى.")
    });

    /// <summary>Arabic words for enum values used as message arguments ("قناة البريد الإلكتروني", "الحصة اليومية").</summary>
    public static readonly IReadOnlyDictionary<Enum, string> Words = new Dictionary<Enum, string>
    {
        [NotificationChannel.InApp] = "داخل التطبيق",
        [NotificationChannel.SignalR] = "اللحظي (SignalR)",
        [NotificationChannel.Email] = "البريد الإلكتروني",
        [NotificationChannel.Sms] = "الرسائل النصية",
        [NotificationChannel.WhatsApp] = "واتساب",
        [NotificationChannel.Push] = "الإشعارات الفورية",
        [NotificationChannel.Voice] = "المكالمات الصوتية",
        [QuotaPeriod.Daily] = "اليومية",
        [QuotaPeriod.Monthly] = "الشهرية",
        [ResourceType.Tenant] = "الجهة",
        [ResourceType.Notification] = "الإشعار",
        [ResourceType.Delivery] = "عملية التوصيل",
        [ResourceType.InboxItem] = "عنصر صندوق الوارد",
        [ResourceType.Template] = "القالب",
        [ResourceType.Provider] = "مزوّد الخدمة",
        [ResourceType.ProviderConfiguration] = "إعداد مزوّد الخدمة",
        [ResourceType.RoutingRule] = "قاعدة التوجيه",
        [ResourceType.Quota] = "الحصة",
        [ResourceType.Webhook] = "الـ Webhook",
        [DeliveryStatus.Accepted] = "تم الاستلام",
        [DeliveryStatus.Queued] = "في الانتظار",
        [DeliveryStatus.Processing] = "جاري الإرسال",
        [DeliveryStatus.Sent] = "تم الإرسال",
        [DeliveryStatus.Delivered] = "تم التسليم",
        [DeliveryStatus.Failed] = "فشل",
        [DeliveryStatus.Retrying] = "إعادة محاولة",
        [DeliveryStatus.DeadLettered] = "متوقف (Dead letter)",
        [DeliveryStatus.Cancelled] = "ملغي",
        [DeliveryStatus.Suppressed] = "لم يُرسل",
        [DeliveryStatus.Uncertain] = "غير مؤكد",
        [TemplateLanguage.Ar] = "العربية",
        [TemplateLanguage.En] = "الإنجليزية"
    };

    private static IReadOnlyDictionary<string, string> Build((CatalogMessage Message, string Arabic)[] entries)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (message, arabic) in entries) map[message.Code] = arabic;   // a shared code is translated once
        return map;
    }
}
