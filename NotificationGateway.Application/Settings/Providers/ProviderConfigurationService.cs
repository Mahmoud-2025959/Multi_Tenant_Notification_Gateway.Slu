using NotificationGateway.Domain.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Settings;

/// <summary>
/// Provider configurations (tenant-owned or shared), their encrypted secrets, and the per-channel provider chain.
/// Isolation is enforced by the DbContext filters (reads) and write guard (writes); this service adds the business rules.
/// </summary>
public sealed class ProviderConfigurationService(
    IApplicationDbContext db,
    ITenantContext tenant,
    IProviderRegistry registry,
    ISecretProtector protector,
    IUnitOfWork unitOfWork,
    IProviderEndpointValidator endpointValidator,
    TimeProvider clock)
{
    // ---------------------------------------------------------------- catalog

    private static readonly Dictionary<string, Func<ProviderCatalogDto, object?>> CatalogSort = PagingExtensions.Fields<Func<ProviderCatalogDto, object?>>(
        (SortFields.Key, p => p.Key), (SortFields.Channel, p => p.Channel), (SortFields.DisplayName, p => p.DisplayName), (SortFields.Cost, p => p.EstimatedCostPerMessage ?? -1));

    private static readonly Dictionary<string, Func<IQueryable<TenantProviderConfiguration>, bool, IQueryable<TenantProviderConfiguration>>> ConfigSort = PagingExtensions.Fields(
        (SortFields.Channel, PagingExtensions.By<TenantProviderConfiguration, NotificationChannel>(c => c.Channel)),
        (SortFields.Name, PagingExtensions.By<TenantProviderConfiguration, string>(c => c.Name)),
        (SortFields.ProviderKey, PagingExtensions.By<TenantProviderConfiguration, string>(c => c.ProviderKey)),
        (SortFields.CreatedAt, PagingExtensions.By<TenantProviderConfiguration, DateTimeOffset>(c => c.CreatedAt)),
        (SortFields.UpdatedAt, PagingExtensions.By<TenantProviderConfiguration, DateTimeOffset>(c => c.UpdatedAt)));

    public async Task<PagedResult<ProviderCatalogDto>> CatalogAsync(ProviderCatalogQuery q, CancellationToken ct)
    {
        IEnumerable<ProviderCatalogDto> items = await CatalogAsync(ct);
        if (q.Channel is not null) items = items.Where(p => p.Channel == q.Channel);
        if (q.IsEnabled is not null) items = items.Where(p => p.IsEnabled == q.IsEnabled);
        if (q.Capability is { } capability) items = items.Where(p => (p.Capabilities & capability) == capability);
        if (q.Term is { } term) items = items.Where(p => p.Key.Has(term) || p.DisplayName.Has(term));
        return items.SortBy(q, CatalogSort, SortFields.Key, defaultDescending: false).ToPaged(q);
    }

    public async Task<IReadOnlyList<ProviderCatalogDto>> CatalogAsync(CancellationToken ct)
    {
        var rows = await db.NotificationProviders.AsNoTracking().OrderBy(p => p.Key).ToListAsync(ct);
        return rows.Select(p =>
        {
            registry.TryGet(p.Key, out var adapter);
            return new ProviderCatalogDto(p.Key, p.Channel, p.DisplayName, p.Capabilities, p.IsEnabled,
                adapter?.Descriptor.RequiredSettings ?? Array.Empty<string>(),
                adapter?.Descriptor.RequiredSecrets ?? Array.Empty<string>(),
                p.EstimatedCostPerMessage, p.CostCurrency);
        }).ToList();
    }

    public async Task UpdateCatalogEntryAsync(string key, UpdateCatalogEntryRequest request, CancellationToken ct)
    {
        var provider = await db.NotificationProviders.FirstOrDefaultAsync(p => p.Key == key, ct) ?? throw new NotFoundException(ResourceType.Provider, key);
        provider.SetEnabled(request.IsEnabled);
        provider.SetPricing(request.EstimatedCostPerMessage, request.CostCurrency);
        await db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- configurations

    public async Task<PagedResult<ProviderConfigurationDto>> ListAsync(ProviderConfigurationQuery q, CancellationToken ct)
    {
        var query = db.ProviderConfigurations.AsNoTracking();
        if (q.Channel is not null) query = query.Where(c => c.Channel == q.Channel);
        if (!string.IsNullOrWhiteSpace(q.ProviderKey)) query = query.Where(c => c.ProviderKey == q.ProviderKey);
        if (q.IsActive is not null) query = query.Where(c => c.IsActive == q.IsActive);
        if (q.IsShared is not null) query = q.IsShared.Value ? query.Where(c => c.TenantId == null) : query.Where(c => c.TenantId != null);
        if (q.Term is { } term)
            query = query.Where(c => c.Name.Contains(term) || c.ProviderKey.Contains(term) || (c.SenderIdentity != null && c.SenderIdentity.Contains(term)));

        var page = await query.SortBy(q, ConfigSort, SortFields.Channel, defaultDescending: false).ToPagedAsync(q, ct);
        var prices = await CatalogPricesAsync(ct);
        return page.Map(c => ToDto(c, prices));
    }

    public async Task<ProviderConfigurationDto> GetAsync(Guid id, CancellationToken ct) =>
        ToDto(await db.ProviderConfigurations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
              ?? throw new NotFoundException(ResourceType.ProviderConfiguration, id), await CatalogPricesAsync(ct));

    public async Task<ProviderConfigurationDto> CreateAsync(CreateProviderConfigurationRequest request, CancellationToken ct)
    {
        Guard.Required(request.ProviderKey, nameof(request.ProviderKey));
        Guard.Required(request.Name, nameof(request.Name));
        Guard.MaxLength(request.Name, 128, nameof(request.Name));

        if (request.Shared && !tenant.IsSystemAdmin)
            throw new TenantAccessDeniedException(AppMessages.Access.SharedProvidersAdminOnly);

        Guid? ownerTenantId = request.Shared ? null : tenant.RequireTenantId();
        var adapter = await RequireUsableAdapterAsync(request.ProviderKey, ct);

        var settings = NormalizeSettings(request.Settings);
        var secrets = request.Secrets ?? new Dictionary<string, string>();
        ValidateWithAdapter(adapter, settings, secrets);
        await ValidateEndpointsAsync(settings, ct);

        var configuration = new TenantProviderConfiguration(ownerTenantId, adapter.ProviderName, adapter.Channel, request.Name.Trim(),
            settings.GetRawText(), encryptedSecrets: MessageFormatting.PendingSecret, request.SenderIdentity, clock.GetUtcNow());

        // The envelope is bound to the row id (AAD), so it can only be produced once the id exists.
        configuration.ReplaceEnvelope(Protect(configuration.Id, secrets));
        configuration.SetPricing(request.CostPerMessage, request.CostCurrency, clock.GetUtcNow());

        db.ProviderConfigurations.Add(configuration);
        db.ProviderHealth.Add(new ProviderHealth(configuration.Id));
        await db.SaveChangesAsync(ct);
        return ToDto(configuration, await CatalogPricesAsync(ct));
    }

    public async Task<ProviderConfigurationDto> UpdateAsync(Guid id, UpdateProviderConfigurationRequest request, CancellationToken ct)
    {
        Guard.Required(request.Name, nameof(request.Name));
        var configuration = await FindAsync(id, ct);
        var adapter = registry.Get(configuration.ProviderKey);
        var settings = NormalizeSettings(request.Settings);
        ValidateWithAdapter(adapter, settings, Unprotect(configuration));
        await ValidateEndpointsAsync(settings, ct);

        configuration.Update(request.Name.Trim(), settings.GetRawText(), request.SenderIdentity, request.IsActive, clock.GetUtcNow());
        configuration.SetPricing(request.CostPerMessage, request.CostCurrency, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return ToDto(configuration, await CatalogPricesAsync(ct));
    }

    public async Task<ProviderConfigurationDto> RotateSecretsAsync(Guid id, RotateSecretsRequest request, CancellationToken ct)
    {
        var configuration = await FindAsync(id, ct);
        var adapter = registry.Get(configuration.ProviderKey);
        ValidateWithAdapter(adapter, JsonDocument.Parse(configuration.SettingsJson).RootElement, request.Secrets);

        configuration.RotateSecrets(Protect(configuration.Id, request.Secrets), clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return ToDto(configuration, await CatalogPricesAsync(ct));
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var configuration = await FindAsync(id, ct);
        configuration.Deactivate(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Re-encrypts every envelope written with a retired master key (keeps value and version).</summary>
    public async Task<int> ReEncryptAllAsync(CancellationToken ct)
    {
        if (!tenant.IsSystemAdmin) throw new TenantAccessDeniedException(AppMessages.Access.ReencryptAdminOnly);
        using var tenantScope = tenant.BeginSystemScope();   // must see every tenant's rows
        var count = 0;
        var rows = await db.ProviderConfigurations.ToListAsync(ct);
        foreach (var row in rows.Where(r => protector.NeedsReEncryption(r.EncryptedSecrets)))
        {
            var binding = SecretBindings.ProviderConfig(row.Id);
            row.ReplaceEnvelope(protector.Protect(protector.Unprotect(row.EncryptedSecrets, binding), binding));
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ---------------------------------------------------------------- provider chain (primary + fallbacks)

    public async Task<IReadOnlyList<ProviderChainItemDto>> GetChainAsync(NotificationChannel channel, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var rows = await db.ChannelProviderAssignments.AsNoTracking()
            .Include(a => a.ProviderConfiguration)
            .Where(a => a.Channel == channel)
            .OrderBy(a => a.Order)
            .ToListAsync(ct);

        return rows.Select(a => new ProviderChainItemDto(a.Order, a.ProviderConfigurationId, a.ProviderConfiguration.ProviderKey,
            a.ProviderConfiguration.Name, a.ProviderConfiguration.IsShared, a.ProviderConfiguration.IsActive)).ToList();
    }

    /// <summary>
    /// Replaces the chain. Every id must be visible to this tenant (its own or shared): another tenant's configuration is
    /// invisible through the query filter and therefore reported as not found (T08).
    /// </summary>
    public async Task<IReadOnlyList<ProviderChainItemDto>> SetChainAsync(NotificationChannel channel, SetProviderChainRequest request, CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var ids = request.ProviderConfigurationIds ?? Array.Empty<Guid>();
        if (ids.Distinct().Count() != ids.Count)
            throw RequestValidationException.For(nameof(request.ProviderConfigurationIds), AppMessages.Providers.DuplicateInChain);

        var configs = await db.ProviderConfigurations.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        foreach (var id in ids)
        {
            var config = configs.FirstOrDefault(c => c.Id == id) ?? throw new NotFoundException(ResourceType.ProviderConfiguration, id);
            if (config.Channel != channel)
                throw RequestValidationException.For(nameof(request.ProviderConfigurationIds), AppMessages.Providers.WrongChannel, id, config.Channel, channel);
            if (!config.IsActive)
                throw RequestValidationException.For(nameof(request.ProviderConfigurationIds), AppMessages.Providers.Inactive, id);
        }

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var existing = await db.ChannelProviderAssignments.Where(a => a.Channel == channel).ToListAsync(token);
            db.ChannelProviderAssignments.RemoveRange(existing);
            await db.SaveChangesAsync(token);   // deletes first: (TenantId, Channel, Order) is unique

            for (var i = 0; i < ids.Count; i++)
                db.ChannelProviderAssignments.Add(new ChannelProviderAssignment(tenantId, channel, ids[i], i));
            await db.SaveChangesAsync(token);
            return true;
        }, ct);

        return await GetChainAsync(channel, ct);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<TenantProviderConfiguration> FindAsync(Guid id, CancellationToken ct) =>
        await db.ProviderConfigurations.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException(ResourceType.ProviderConfiguration, id);

    private async Task<INotificationProvider> RequireUsableAdapterAsync(string providerKey, CancellationToken ct)
    {
        if (!registry.TryGet(providerKey, out var adapter))
            throw RequestValidationException.For(ValidationFields.ProviderKey, AppMessages.Providers.Unknown, providerKey);

        var catalog = await db.NotificationProviders.AsNoTracking().FirstOrDefaultAsync(p => p.Key == adapter.ProviderName, ct);
        if (catalog is { IsEnabled: false })
            throw RequestValidationException.For(ValidationFields.ProviderKey, AppMessages.Providers.DisabledByPlatform, providerKey);
        return adapter;
    }

    private static JsonElement NormalizeSettings(JsonElement? settings)
    {
        if (settings is null || settings.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return JsonDefaults.EmptyObject;
        if (settings.Value.ValueKind != JsonValueKind.Object)
            throw RequestValidationException.For(ValidationFields.Settings, AppMessages.Validation.JsonObjectRequired, ValidationFields.Settings);
        return settings.Value;
    }

    private static void ValidateWithAdapter(INotificationProvider adapter, JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        var errors = adapter.ValidateConfiguration(settings, secrets);
        if (errors.Count > 0) throw new RequestValidationException(errors);
    }

    private async Task ValidateEndpointsAsync(JsonElement settings, CancellationToken ct)
    {
        var errors = await endpointValidator.ValidateAsync(settings, ct);
        if (errors.Count > 0) throw new RequestValidationException(errors);
    }

    private string Protect(Guid configurationId, IReadOnlyDictionary<string, string> secrets) =>
        protector.Protect(JsonSerializer.Serialize(secrets), SecretBindings.ProviderConfig(configurationId));

    private Dictionary<string, string> Unprotect(TenantProviderConfiguration configuration) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            protector.Unprotect(configuration.EncryptedSecrets, SecretBindings.ProviderConfig(configuration.Id))) ?? new();

    private async Task<Dictionary<string, (decimal? Cost, string? Currency)>> CatalogPricesAsync(CancellationToken ct) =>
        await db.NotificationProviders.AsNoTracking()
            .ToDictionaryAsync(p => p.Key, p => (p.EstimatedCostPerMessage, p.CostCurrency), ct);

    private ProviderConfigurationDto ToDto(TenantProviderConfiguration c, IReadOnlyDictionary<string, (decimal? Cost, string? Currency)> catalogPrices)
    {
        // Only secret NAMES are exposed (decrypting is safe here; values never leave this method).
        IReadOnlyList<string> names;
        try { names = Unprotect(c).Keys.OrderBy(k => k).ToList(); }
        catch { names = Array.Empty<string>(); }

        // Price actually used for billing: this account's negotiated price, else the platform list price.
        (decimal? Cost, string? Currency) effective = (null, null);
        string? source = null;
        if (c.CostPerMessage is not null)
        {
            effective = (c.CostPerMessage, c.CostCurrency);
            source = PriceSources.Configuration;
        }
        else if (catalogPrices.TryGetValue(c.ProviderKey, out var listPrice) && listPrice.Cost is not null)
        {
            effective = listPrice;
            source = PriceSources.Catalog;
        }

        return new ProviderConfigurationDto(c.Id, c.IsShared, c.ProviderKey, c.Channel, c.Name,
            JsonDocument.Parse(string.IsNullOrWhiteSpace(c.SettingsJson) ? DomainDefaults.EmptyJsonObject : c.SettingsJson).RootElement,
            names, c.SecretVersion, c.SecretsUpdatedAt, c.SenderIdentity, c.IsActive, c.CreatedAt, c.UpdatedAt,
            c.CostPerMessage, c.CostCurrency, effective.Cost, effective.Currency, source);
    }
}
