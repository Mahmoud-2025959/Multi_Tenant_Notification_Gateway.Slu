using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Templates;

namespace NotificationGateway.Application.Templates;

/// <summary>Templates are versioned: "editing" creates version N+1 and deactivates older versions of the same key.</summary>
public sealed class TemplateService(IApplicationDbContext db, ITenantContext tenant, TemplateResolver resolver, TimeProvider clock)
{
    /// <summary>Joins code/channel/language in the key shown when a template version is not found.</summary>
    private const string KeySeparator = "/";

    private static readonly Dictionary<string, Func<IQueryable<NotificationTemplate>, bool, IQueryable<NotificationTemplate>>> TemplateSort = PagingExtensions.Fields(
        (SortFields.Code, PagingExtensions.By<NotificationTemplate, string>(t => t.Code)),
        (SortFields.CreatedAt, PagingExtensions.By<NotificationTemplate, DateTimeOffset>(t => t.CreatedAt)),
        (SortFields.Version, PagingExtensions.By<NotificationTemplate, int>(t => t.Version)),
        (SortFields.Channel, PagingExtensions.By<NotificationTemplate, NotificationChannel>(t => t.Channel)),
        (SortFields.Language, PagingExtensions.By<NotificationTemplate, TemplateLanguage>(t => t.Language)));

    public async Task<PagedResult<TemplateDto>> ListAsync(TemplateListQuery q, CancellationToken ct)
    {
        var query = db.Templates.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Code))
        {
            var code = q.Code.Trim().ToUpperInvariant();
            query = query.Where(t => t.Code == code);
        }
        if (!q.IncludeInactive) query = query.Where(t => t.IsActive);
        if (q.Channel is not null) query = query.Where(t => t.Channel == q.Channel);
        if (q.Language is not null) query = query.Where(t => t.Language == q.Language);
        switch (q.Scope?.Trim().ToLowerInvariant())
        {
            case TemplateScopes.Shared: query = query.Where(t => t.TenantId == null); break;
            case TemplateScopes.Tenant: query = query.Where(t => t.TenantId != null); break;
        }
        if (q.Term is { } term)
            query = query.Where(t => t.Code.Contains(term) || t.Body.Contains(term) || (t.Subject != null && t.Subject.Contains(term)));

        // Default order keeps versions of one template together, newest first.
        var ordered = q.SortBy is null
            ? query.OrderBy(t => t.Code).ThenBy(t => t.Channel).ThenBy(t => t.Language).ThenByDescending(t => t.Version)
            : query.SortBy(q, TemplateSort, SortFields.Code, defaultDescending: false);
        return (await ordered.ToPagedAsync(q, ct)).Map(ToDto);
    }

    public async Task<TemplateDto> CreateVersionAsync(CreateTemplateVersionRequest request, CancellationToken ct)
    {
        Guard.Required(request.Code, nameof(request.Code));
        Guard.Required(request.Body, nameof(request.Body));
        Guard.MaxLength(request.Code, 128, nameof(request.Code));
        Guard.MaxLength(request.Subject, 512, nameof(request.Subject));
        if (request.Shared && !tenant.IsSystemAdmin)
            throw new TenantAccessDeniedException(AppMessages.Access.SharedTemplatesAdminOnly);

        Guid? owner = request.Shared ? null : tenant.RequireTenantId();
        var code = request.Code.Trim().ToUpperInvariant();

        var previous = await db.Templates
            .Where(t => t.TenantId == owner && t.Code == code && t.Channel == request.Channel && t.Language == request.Language)
            .ToListAsync(ct);

        var version = previous.Count == 0 ? 1 : previous.Max(t => t.Version) + 1;
        foreach (var old in previous.Where(t => t.IsActive)) old.Deactivate();

        var template = new NotificationTemplate(owner, code, request.Channel, request.Language, version, request.Subject, request.Body,
            clock.GetUtcNow(), tenant.UserId);
        db.Templates.Add(template);
        await db.SaveChangesAsync(ct);
        return ToDto(template);
    }

    public async Task SetActiveAsync(Guid id, bool active, CancellationToken ct)
    {
        var template = await db.Templates.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException(ResourceType.Template, id);
        if (active) template.Activate(); else template.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    public async Task<RenderedContent> PreviewAsync(PreviewTemplateRequest request, CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var tenantRow = await db.Tenants.AsNoTracking().FirstAsync(t => t.Id == tenantId, ct);
        var template = await resolver.ResolveAsync(tenantId, request.Code, request.Channel, request.Language, tenantRow.DefaultLanguage, ct)
                       ?? throw new NotFoundException(ResourceType.Template, string.Join(KeySeparator, request.Code, request.Channel, request.Language));
        return TemplateRenderer.Render(template, request.Data, request.Channel == NotificationChannel.Email);
    }

    private static TemplateDto ToDto(NotificationTemplate t) => new(t.Id, t.TenantId is null, t.Code, t.Channel, t.Language, t.Version,
        t.Subject, t.Body, t.PlaceholderNames, t.IsActive, t.CreatedAt, t.CreatedBy);
}
