using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Localization;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// Arabic / English API messages. The language is chosen per request (see <see cref="ApiLocalization"/>):
/// <c>?lang=ar|en</c>, then the <c>Accept-Language</c> header, then English.
/// <para>
/// Application code keeps throwing English messages (they are also what goes to the logs). They are translated here, at
/// the HTTP edge only: titles by error code, domain errors by their stable code, and the remaining messages by pattern,
/// so values inside a message (ids, names, numbers) survive the translation. A message without an Arabic entry is
/// returned in English rather than dropped.
/// </para>
/// </summary>
public static class ApiMessages
{
    public static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    public static string Language => IsArabic ? "ar" : "en";

    // ------------------------------------------------------------------ problem titles (by error code / status)

    private static readonly Dictionary<string, string> TitlesAr = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Validation failed"] = "البيانات غير صحيحة",
        ["Business rule violated"] = "مخالفة لقواعد العمل",
        ["Not found"] = "غير موجود",
        ["Forbidden"] = "غير مسموح",
        ["Tenant access denied"] = "غير مسموح بالوصول لهذه الجهة",
        ["Invalid signature"] = "توقيع غير صالح",
        ["Conflict"] = "تعارض",
        ["Quota exceeded"] = "تم تجاوز الحصة",
        ["Unexpected error"] = "خطأ غير متوقع",
        ["Rate limit exceeded"] = "تم تجاوز حد الطلبات",
        ["Unauthorized"] = "غير مصرح",
        ["Body is not valid UTF-8"] = "محتوى الطلب ليس UTF-8 صالحاً",
        ["One or more validation errors occurred."] = "يوجد خطأ أو أكثر في البيانات المرسلة."
    };

    public static string Title(string english) => IsArabic && TitlesAr.TryGetValue(english, out var ar) ? ar : english;

    // ------------------------------------------------------------------ domain errors (stable codes)

    private static readonly Dictionary<string, string> DomainAr = new(StringComparer.OrdinalIgnoreCase)
    {
        ["quota.limit"] = "حد الحصة يجب أن يكون صفراً أو أكثر.",
        ["preference.quiet_hours"] = "ساعات الهدوء تحتاج وقت بداية ووقت نهاية.",
        ["preference.conflict"] = "لا يمكن أن تكون القناة مفضّلة ومعطّلة في نفس الوقت.",
        ["template.code_required"] = "كود القالب مطلوب.",
        ["template.body_required"] = "نص القالب مطلوب.",
        ["template.version"] = "رقم الإصدار يجب أن يكون 1 أو أكثر.",
        ["attempt.already_completed"] = "المحاولة انتهت بالفعل.",
        ["attempt.units"] = "عدد الوحدات المحاسبية لا يمكن أن يكون سالباً.",
        ["notification.type_required"] = "نوع الإشعار مطلوب.",
        ["notification.template_required"] = "كود القالب مطلوب.",
        ["assignment.order"] = "الترتيب يجب أن يكون صفراً أو أكثر.",
        ["routing.channels_required"] = "قاعدة التوجيه تحتاج قناة واحدة على الأقل.",
        ["tenant.code_required"] = "كود الجهة مطلوب.",
        ["tenant.rate_limit_invalid"] = "عدد الطلبات في الدقيقة يجب أن يكون أكبر من صفر.",
        ["delivery.lease_not_expired"] = "مدة حجز عملية التوصيل لم تنتهِ بعد.",
        ["provider.key_required"] = "مفتاح مزوّد الخدمة مطلوب.",
        ["provider.name_required"] = "اسم الإعداد مطلوب.",
        ["provider.secret_required"] = "الأسرار المشفّرة مطلوبة.",
        ["channel.max_attempts"] = "أقصى عدد للمحاولات يجب أن يكون بين 1 و20.",
        ["channel.retry_delay"] = "أوقات الانتظار بين المحاولات غير صحيحة.",
        ["channel.timeout"] = "مهلة مزوّد الخدمة يجب أن تكون بين 1 و120 ثانية.",
        ["pricing.cost_required"] = "تم إرسال عملة بدون سعر للرسالة.",
        ["pricing.negative"] = "سعر الرسالة لا يمكن أن يكون سالباً.",
        ["pricing.precision"] = "سعر الرسالة يقبل 6 أرقام عشرية كحد أقصى.",
        ["pricing.currency_required"] = "العملة مطلوبة عند تحديد سعر (مثل EGP أو USD).",
        ["pricing.currency_invalid"] = "العملة يجب أن تكون كوداً من 3 حروف حسب ISO 4217 (مثل EGP أو USD).",
        ["idempotency.key_reused"] = "مفتاح Idempotency-Key ده اتستخدم قبل كده مع محتوى طلب مختلف.",
        ["idempotency.concurrent"] = "فيه طلب بنفس Idempotency-Key جاري تنفيذه. أعد المحاولة لتحصل على نتيجته.",
        ["concurrency"] = "البيانات اتعدلت من طلب آخر في نفس الوقت. أعد تحميلها وحاول مرة أخرى."
    };

    // ------------------------------------------------------------------ resource names (NotFoundException)

    private static readonly Dictionary<string, string> ResourcesAr = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Template"] = "القالب",
        ["Notification"] = "الإشعار",
        ["Delivery"] = "عملية التوصيل",
        ["Tenant"] = "الجهة",
        ["InboxItem"] = "عنصر صندوق الوارد",
        ["Provider"] = "مزوّد الخدمة",
        ["ProviderConfiguration"] = "إعداد مزوّد الخدمة",
        ["Quota"] = "الحصة",
        ["RoutingRule"] = "قاعدة التوجيه",
        ["Webhook"] = "الـ Webhook"
    };

    private static readonly Dictionary<string, string> WordsAr = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Daily"] = "اليومية", ["Monthly"] = "الشهرية", ["all channels"] = "كل القنوات",
        ["InApp"] = "داخل التطبيق", ["SignalR"] = "اللحظي (SignalR)", ["Email"] = "البريد الإلكتروني", ["Sms"] = "الرسائل النصية",
        ["WhatsApp"] = "واتساب", ["Push"] = "الإشعارات الفورية", ["Voice"] = "المكالمات الصوتية"
    };

    private static string W(string value) => WordsAr.TryGetValue(value, out var ar) ? ar : value;

    // ------------------------------------------------------------------ everything else, by pattern

    private static readonly (Regex Pattern, Func<Match, string> Arabic)[] PatternsAr =
    {
        (R(@"^(?<f>.+) must be at most (?<n>\d+) characters\.$"), m => $"الحقل {m.Groups["f"]} يجب ألا يزيد عن {m.Groups["n"]} حرفاً."),
        (R(@"^One or more validation errors occurred\.$"), _ => "يوجد خطأ أو أكثر في البيانات المرسلة."),
        (R(@"^Header and body idempotency keys differ\.$"), _ => "قيمة Idempotency-Key في الـ header مختلفة عن القيمة في الـ body."),
        (R(@"^Unknown time zone '(?<v>.+)'\.$"), m => $"المنطقة الزمنية '{m.Groups["v"]}' غير معروفة."),
        (R(@"^(?<r>\w+) '(?<k>.*)' was not found\.$"), m => $"{Resource(m.Groups["r"].Value)} '{m.Groups["k"]}' غير موجود."),
        (R(@"^No enabled channel matches this notification"), _ => "لا توجد قناة مفعّلة تناسب هذا الإشعار (راجع قواعد التوجيه وإعدادات القنوات)."),
        (R(@"^None of the recipients can be reached on the selected channels\.$"), _ => "لا يمكن الوصول لأي مستلم على القنوات المختارة."),
        (R(@"^No active template '(?<c>.+)' for channel (?<ch>\w+) \(language (?<l1>\w+) or (?<l2>\w+)\)\.$"),
            m => $"لا يوجد قالب مفعّل '{m.Groups["c"]}' لقناة {W(m.Groups["ch"].Value)} (باللغة {m.Groups["l1"]} أو {m.Groups["l2"]})."),
        (R(@"^Template (?<c>.+) \((?<ch>\w+)/(?<l>\w+)\) is missing values for: (?<v>.+)\.$"),
            m => $"القالب {m.Groups["c"]} ({W(m.Groups["ch"].Value)}/{m.Groups["l"]}) ناقصه قيم لـ: {m.Groups["v"]}."),
        (R(@"^(?<p>Daily|Monthly) quota for (?<s>.+) \((?<l>\d+)\) would be exceeded by (?<n>\d+) deliveries\.$"),
            m => $"الحصة {W(m.Groups["p"].Value)} لـ {W(m.Groups["s"].Value)} ({m.Groups["l"]}) هتتجاوز بعدد {m.Groups["n"]} عملية توصيل."),
        (R(@"^Lowering the limit by (?<d>\d+) would make it negative \(current limit (?<l>\d+)\)\.$"),
            m => $"تقليل الحد بمقدار {m.Groups["d"]} هيخليه بالسالب (الحد الحالي {m.Groups["l"]})."),
        (R(@"^Give exactly one of Limit or AdjustBy\.$"), _ => "ابعت قيمة واحدة بس: Limit أو AdjustBy."),
        (R(@"^AdjustBy cannot be 0\.$"), _ => "قيمة AdjustBy لا يمكن أن تكون صفراً."),
        (R(@"^A configuration can appear only once in the chain\.$"), _ => "الإعداد لا يمكن أن يتكرر في سلسلة المزوّدين."),
        (R(@"^Configuration (?<id>.+) is for (?<a>\w+), not (?<b>\w+)\.$"), m => $"الإعداد {m.Groups["id"]} خاص بقناة {W(m.Groups["a"].Value)} وليس {W(m.Groups["b"].Value)}."),
        (R(@"^Configuration (?<id>.+) is inactive\.$"), m => $"الإعداد {m.Groups["id"]} غير مفعّل."),
        (R(@"^Unknown provider '(?<p>.+)'\.$"), m => $"مزوّد الخدمة '{m.Groups["p"]}' غير معروف."),
        (R(@"^Provider '(?<p>.+)' is disabled by the platform\.$"), m => $"مزوّد الخدمة '{m.Groups["p"]}' موقوف من إدارة المنصة."),
        (R(@"^Provider '(?<p>.+)' does not send delivery receipts\.$"), m => $"مزوّد الخدمة '{m.Groups["p"]}' لا يرسل إيصالات تسليم."),
        (R(@"^Settings must be a JSON object\.$"), _ => "الإعدادات يجب أن تكون JSON object."),
        (R(@"^Setting '(?<n>.+)' is required\.$"), m => $"الإعداد '{m.Groups["n"]}' مطلوب."),
        (R(@"^Secret '(?<n>.+)' is required\.$"), m => $"السر '{m.Groups["n"]}' مطلوب."),
        (R(@"^'from' must be before 'to'\.$"), _ => "تاريخ البداية (from) يجب أن يكون قبل تاريخ النهاية (to)."),
        (R(@"^The range is limited to one year\.$"), _ => "الفترة لا يمكن أن تزيد عن سنة."),
        (R(@"^Tenant code '(?<c>.+)' already exists\.$"), m => $"كود الجهة '{m.Groups["c"]}' موجود بالفعل."),
        (R(@"^Cannot (?<a>.+) from (?<s>\w+)\.$"), m => $"لا يمكن تنفيذ هذا الإجراء والحالة الحالية {m.Groups["s"]}."),
        (R(@"^Delivery is (?<s>\w+), expected Processing\.$"), m => $"عملية التوصيل حالتها {m.Groups["s"]} والمتوقع Processing."),
        (R(@"^Channel (?<c>\w+) already added for this recipient\.$"), m => $"قناة {W(m.Groups["c"].Value)} مضافة بالفعل لهذا المستلم."),
        (R(@"^Invalid webhook signature\.$"), _ => "توقيع الـ Webhook غير صالح."),
        // tenant access
        (R(@"^Only system administrators can create shared templates\.$"), _ => "إنشاء قوالب مشتركة متاح لمدير النظام فقط."),
        (R(@"^Only system administrators can create shared provider configurations\.$"), _ => "إنشاء إعدادات مزوّدين مشتركة متاح لمدير النظام فقط."),
        (R(@"^Only system administrators can re-encrypt secrets\.$"), _ => "إعادة تشفير الأسرار متاحة لمدير النظام فقط."),
        (R(@"^System administrators only\.$"), _ => "متاح لمدير النظام فقط."),
        (R(@"^Unknown tenant\.$"), _ => "جهة غير معروفة."),
        (R(@"^The tenantId in the request does not match the authenticated tenant\.$"), _ => "قيمة tenantId في الطلب لا تطابق الجهة المسجّل بها."),
        (R(@"^The token has no user id \(sub\)\.$"), _ => "التوكن لا يحتوي على معرّف المستخدم (sub)."),
        (R(@"^Tenant is unknown or inactive\.$"), _ => "الجهة غير معروفة أو غير مفعّلة."),
        (R(@"^Tenant in X-Tenant-Id was not found\.$"), _ => "الجهة المحددة في X-Tenant-Id غير موجودة."),
        (R(@"^You can only access your own tenant\.$"), _ => "مسموح لك بالوصول لجهتك فقط."),
        (R(@"^The token is not associated with a tenant\.$"), _ => "التوكن غير مرتبط بأي جهة."),
        (R(@"^Tenant is inactive\.$"), _ => "الجهة غير مفعّلة."),
        (R(@"^Too many requests for this tenant\. Retry later\.$"), _ => "طلبات كثيرة لهذه الجهة. حاول مرة أخرى بعد قليل."),
        (R(@"^Too many requests\. Retry later\.$"), _ => "طلبات كثيرة. حاول مرة أخرى بعد قليل."),
        (R(@"^Authentication is required\.$"), _ => "لازم تسجّل دخول (Bearer token)."),
        (R(@"^Your role does not allow this action\.$"), _ => "الصلاحيات بتاعتك لا تسمح بهذا الإجراء."),
        // ASP.NET Core model binding
        (R(@"^The (?<f>.+) field is required\.$"), m => $"الحقل {m.Groups["f"]} مطلوب."),
        (R(@"^The value '(?<v>.*)' is not valid for (?<f>.+)\.$"), m => $"القيمة '{m.Groups["v"]}' غير صالحة للحقل {m.Groups["f"]}."),
        (R(@"^The value '(?<v>.*)' is not valid\.$"), m => $"القيمة '{m.Groups["v"]}' غير صالحة."),
        (R(@"^A non-empty request body is required\.$"), _ => "محتوى الطلب (body) مطلوب."),
        (R(@"^The JSON value could not be converted to (?<t>.+?)\.(?<rest>.*)$"), m => $"قيمة JSON لا يمكن تحويلها للنوع المطلوب ({m.Groups["t"]}).{m.Groups["rest"]}"),
        (R(@"^'(?<c>.)' is an invalid start of a value\.(?<rest>.*)$"), m => $"الـ JSON غير صحيح: الحرف '{m.Groups["c"]}' غير متوقع.{m.Groups["rest"]}"),
        // generic last: "Name is required." (after the more specific "Setting '...' is required." / "The X field is required.")
        (R(@"^(?<f>.+) is required\.$"), m => $"الحقل {m.Groups["f"]} مطلوب.")
    };

    private static Regex R(string pattern) => new(pattern, RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

    public static string Resource(string englishName) => IsArabic && ResourcesAr.TryGetValue(englishName, out var ar) ? ar : englishName;

    /// <summary>Translates an application/domain message to the request language (no-op for English).</summary>
    public static string Translate(string? message, string? code = null)
    {
        if (string.IsNullOrEmpty(message) || !IsArabic) return message ?? string.Empty;
        if (code is not null && DomainAr.TryGetValue(code, out var byCode)) return byCode;
        foreach (var (pattern, arabic) in PatternsAr)
        {
            try
            {
                var match = pattern.Match(message);
                if (match.Success) return arabic(match);
            }
            catch (RegexMatchTimeoutException) { /* never let a translation break the response */ }
        }
        return message;
    }

    // ------------------------------------------------------------------ enum labels for clients (GET /api/meta/labels)

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Labels() => IsArabic ? LabelsAr : LabelsEn;

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LabelsAr = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
        ["deliveryStatus"] = new Dictionary<string, string>
        {
            ["Accepted"] = "تم الاستلام", ["Queued"] = "في الانتظار", ["Processing"] = "جاري الإرسال", ["Sent"] = "تم الإرسال",
            ["Delivered"] = "تم التسليم", ["Failed"] = "فشل", ["Retrying"] = "إعادة محاولة", ["DeadLettered"] = "متوقف (Dead letter)",
            ["Cancelled"] = "ملغي", ["Suppressed"] = "لم يُرسل (حسب التفضيلات أو السياسة)", ["Uncertain"] = "غير مؤكد"
        },
        ["channel"] = new Dictionary<string, string>
        {
            ["InApp"] = "داخل التطبيق", ["SignalR"] = "لحظي (SignalR)", ["Email"] = "البريد الإلكتروني", ["Sms"] = "رسالة نصية",
            ["WhatsApp"] = "واتساب", ["Push"] = "إشعار فوري", ["Voice"] = "مكالمة صوتية"
        },
        ["priority"] = new Dictionary<string, string> { ["Low"] = "منخفضة", ["Normal"] = "عادية", ["High"] = "عالية", ["Critical"] = "حرجة" },
        ["attemptOutcome"] = new Dictionary<string, string>
        {
            ["Accepted"] = "قبلها المزوّد", ["TransientFailure"] = "فشل مؤقت", ["ProviderFailure"] = "خطأ من المزوّد",
            ["RecipientRejected"] = "المستلم مرفوض", ["Uncertain"] = "غير مؤكد", ["Skipped"] = "تم تخطيه (Circuit مفتوح)"
        },
        ["quotaPeriod"] = new Dictionary<string, string> { ["Daily"] = "يومي", ["Monthly"] = "شهري" },
        ["language"] = new Dictionary<string, string> { ["Ar"] = "العربية", ["En"] = "الإنجليزية" },
        ["overallStatus"] = new Dictionary<string, string>
        {
            ["Delivered"] = "تم التسليم", ["Sent"] = "تم الإرسال", ["InProgress"] = "جاري التنفيذ", ["PartiallyDelivered"] = "تسليم جزئي",
            ["Failed"] = "فشل", ["Empty"] = "بدون عمليات توصيل"
        }
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LabelsEn = new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
        ["deliveryStatus"] = new Dictionary<string, string>
        {
            ["Accepted"] = "Accepted", ["Queued"] = "Queued", ["Processing"] = "Processing", ["Sent"] = "Sent", ["Delivered"] = "Delivered",
            ["Failed"] = "Failed", ["Retrying"] = "Retrying", ["DeadLettered"] = "Dead-lettered", ["Cancelled"] = "Cancelled",
            ["Suppressed"] = "Suppressed (preference or policy)", ["Uncertain"] = "Uncertain"
        },
        ["channel"] = new Dictionary<string, string>
        {
            ["InApp"] = "In-app", ["SignalR"] = "Real-time (SignalR)", ["Email"] = "E-mail", ["Sms"] = "SMS", ["WhatsApp"] = "WhatsApp",
            ["Push"] = "Push", ["Voice"] = "Voice call"
        },
        ["priority"] = new Dictionary<string, string> { ["Low"] = "Low", ["Normal"] = "Normal", ["High"] = "High", ["Critical"] = "Critical" },
        ["attemptOutcome"] = new Dictionary<string, string>
        {
            ["Accepted"] = "Accepted by provider", ["TransientFailure"] = "Transient failure", ["ProviderFailure"] = "Provider error",
            ["RecipientRejected"] = "Recipient rejected", ["Uncertain"] = "Uncertain", ["Skipped"] = "Skipped (circuit open)"
        },
        ["quotaPeriod"] = new Dictionary<string, string> { ["Daily"] = "Daily", ["Monthly"] = "Monthly" },
        ["language"] = new Dictionary<string, string> { ["Ar"] = "Arabic", ["En"] = "English" },
        ["overallStatus"] = new Dictionary<string, string>
        {
            ["Delivered"] = "Delivered", ["Sent"] = "Sent", ["InProgress"] = "In progress", ["PartiallyDelivered"] = "Partially delivered",
            ["Failed"] = "Failed", ["Empty"] = "No deliveries"
        }
    };
}
