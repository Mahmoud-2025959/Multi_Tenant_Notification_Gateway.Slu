# API Documentation

Base URL (dev): the URL printed by `dotnet run` · Swagger UI: `/swagger` · All bodies JSON, enums as strings.
Authentication: `Authorization: Bearer <JWT>` (claims `sub`, `tenant_id`, `role`). `{tenantId}` = tenant code (`tenant-001`) or GUID.

## 1. Conventions

| Topic | Rule |
|---|---|
| Errors | RFC 7807 `application/problem+json` with `code`, `language` and `traceId` on every error (400, 401, 403, 404, 409, 429, 500). `code` is the stable catalog code (e.g. `pricing.negative`, `idempotency.key_reused`, `quota_exceeded`, `not_found`): branch on it, not on the text |
| 400 | Validation (`errors` per field), business rule (`code`) |
| 401 | Missing/invalid token, invalid webhook signature |
| 403 | Wrong role, or `{tenantId}`/body `tenantId` ≠ token tenant, unknown/inactive tenant |
| 404 | Not found **or belongs to another tenant** (existence is not revealed) |
| 409 | Idempotency key reused with a different body, concurrent duplicate, concurrency conflict |
| 429 | Tenant rate limit (`Retry-After`) or quota exceeded (Reject policy) |
| Idempotency | `Idempotency-Key` header (or body `idempotencyKey`). Replays return the original result with `Idempotent-Replayed: true` |
| Language | `?lang=ar` / `?lang=en`, else `Accept-Language` (`ar`, `ar-EG` …), else English. Error titles, details and field errors are translated; the response has `Content-Language` and the problem has `language`. Enum values in bodies stay English (stable contract); labels: `GET /api/meta/labels?lang=ar` |
| Lists | Every list returns `{ items, page, pageSize, total, totalPages, hasPrevious, hasNext }` and accepts `search`, `page` (1-based), `pageSize` (1–200, default 20), `sortBy`, `sortDir=asc|desc` plus the filters listed per endpoint. Unknown `sortBy` values fall back to the default sort (whitelisted, never built from input) |

### List endpoints: search fields, filters and sort fields

| Endpoint | `search` looks in | Filters | `sortBy` |
|---|---|---|---|
| `GET /api/notifications` | type, template, correlation id, idempotency key, requested by, recipient user id | `notificationType, templateCode, status, channel, providerKey, priority, recipientUserId, correlationId, from, to` | `createdAt` (default desc), `priority`, `notificationType`, `templateCode` |
| `GET /api/tenants/{t}/dead-letters` | recipient, provider key, provider message id, last error | `status` (default DeadLettered+Uncertain+Failed), `channel, providerKey, from, to` | `updatedAt` (default desc), `createdAt`, `attemptCount`, `channel` |
| `GET /api/tenants/{t}/providers` | name, provider key, sender identity | `channel, providerKey, isActive, isShared` | `channel` (default), `name`, `providerKey`, `createdAt`, `updatedAt` |
| `GET /api/tenants/{t}/channels` | channel name | `isEnabled, isConfigured` | `channel`, `isEnabled`, `maxAttempts` |
| `GET /api/tenants/{t}/routing-rules` | name, notification type | `isActive, notificationType, minPriority` | `order` (default), `name` |
| `GET /api/tenants/{t}/quotas` | channel ("all" = all-channels quota) | `channel, period, minUsagePercent` | `channel`, `period`, `limit`, `used`, `usagePercent`, `remaining` |
| `GET /api/tenants/{t}/webhooks` | provider key | `isActive, providerConfigurationId` | `createdAt`, `providerKey`, `isActive` |
| `GET /api/tenants/{t}/templates` | code, subject, body | `code, channel, language, includeInactive, scope=shared|tenant` | default: code → channel → language → newest version; `code`, `createdAt`, `version`, `channel`, `language` |
| `GET /api/me/inbox` | title, body, notification type | `unreadOnly, isRead, notificationType, from, to` | `createdAt` (default desc), `isRead`, `notificationType` |
| `GET /api/admin/tenants` | code, name | `isActive, defaultLanguage` | `code` (default), `name`, `createdAt`, `isActive` |
| `GET /api/providers` | key, display name | `channel, isEnabled, capability` | `key` (default), `channel`, `displayName`, `cost` |
| `GET /api/admin/quotas` | tenant code, tenant name | `tenantId, channel, period, minUsagePercent, exceededOnly` | `usagePercent` (default desc), `remaining`, `limit`, `used`, `tenantCode` |
| `GET /api/admin/reports/tenant-usage` | tenant code | report filters (`from, to`) | `deliveries` (default desc), `notifications`, `delivered`, `failed`, `deadLettered`, `tenantCode` |

Not paged on purpose: a channel's provider chain (an ordered setting, not a list to browse) and the aggregate reports
(`summary`, `providers`, `cost`, `daily-volume`), which return a bounded number of rows.

## 2. Central notification API (role: Service / TenantAdmin)

### `POST /api/notifications/send` (alias `POST /api/notifications`)

```json
{
  "tenantId": "tenant-001",
  "recipient": { "userId": "123", "phone": "+201000000000", "email": "user@example.com" },
  "notificationType": "attendance.late",
  "channels": ["InApp", "SignalR", "Email", "WhatsApp"],
  "templateCode": "ATTENDANCE_LATE",
  "data": { "EmployeeName": "Ahmed", "CheckInTime": "08:30", "Date": "2026-11-22" },
  "priority": "High",
  "correlationId": "attendance-evt-889"
}
```

- `recipient` (single, spec shape) and/or `recipients` (array, up to 1000). Recipient fields: `userId`, `email`, `phone`
  (E.164), `deviceToken`, `language` (`Ar`/`En`).
- `tenantId` optional; must match the token.
- `channels` optional; routing rules decide when omitted or when the rule does not allow caller override.

**202 Accepted** (`Location: /api/notifications/{id}`):

```json
{
  "notificationId": "9b1c…",
  "replayed": false,
  "deliveries": [
    { "deliveryId": "…", "recipientUserId": "123", "channel": "InApp", "status": "Queued", "nextAttemptAt": "2026-11-22T10:00:00Z" },
    { "deliveryId": "…", "recipientUserId": "123", "channel": "Email", "status": "Queued", "nextAttemptAt": "…" }
  ],
  "warnings": ["Channel WhatsApp is not enabled for this tenant and was skipped."]
}
```

### `GET /api/notifications/{id}` — tracking
Every delivery (status, attempts count, provider, provider message id, masked address, timestamps) and every attempt
(`providerKey`, `outcome`, `errorCode`, `httpStatus`, `durationMs`). Overall status: `InProgress | Sent | Delivered | PartiallyDelivered | Failed`.

### `GET /api/notifications` · `GET /api/tenants/{tenantId}/notifications` — history
Query: see "List endpoints" above (search, filters, paging, sort).

### `POST /api/notifications/{id}/cancel`
Cancels deliveries not yet handed to a provider → `{ "cancelled": n }`.

## 3. Tenant notification settings (role: TenantAdmin; SystemAdmin for any tenant)

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/tenants/{tenantId}/notification-settings` | Policies + every channel with its provider chain + quotas with consumption |
| PUT | `/api/tenants/{tenantId}/notification-settings` | `{criticalOverridesUserPreferences, defaultLanguage, timeZoneId}` |
| GET | `/api/tenants/{tenantId}/channels` | All channels (unconfigured = disabled) |
| PUT | `/api/tenants/{tenantId}/channels/{channelId}` | `{isEnabled, maxAttempts, baseRetryDelaySeconds, maxRetryDelaySeconds, providerTimeoutSeconds}` |
| GET/PUT | `/api/tenants/{tenantId}/channels/{channelId}/providers` | Chain: `{providerConfigurationIds: [primary, fallback1, …]}` |
| GET | `/api/tenants/{tenantId}/providers?search=&channel=&isActive=&isShared=&page=` | Own + shared configurations (no secret values), with `costPerMessage`/`costCurrency` (account price), `effectiveCostPerMessage`, `priceSource` (`configuration` or `catalog`) |
| GET | `/api/tenants/{tenantId}/providers/{providerId}` | One configuration |
| POST | `/api/tenants/{tenantId}/providers` | `{providerKey, name, settings, secrets, senderIdentity, shared, costPerMessage?, costCurrency?}` (`shared` = SystemAdmin only; cost = negotiated price of this account, else the catalog list price applies) |
| PUT | `/api/tenants/{tenantId}/providers/{providerId}` | `{name, settings, senderIdentity, isActive, costPerMessage?, costCurrency?}` (full replace: no cost = back to catalog price) |
| PUT | `/api/tenants/{tenantId}/providers/{providerId}/secrets` | Rotate: `{secrets: {...}}` → `secretVersion + 1` |
| DELETE | `/api/tenants/{tenantId}/providers/{providerId}` | Deactivate |
| GET/POST | `/api/tenants/{tenantId}/routing-rules` | `{name, notificationType, minPriority, channels, order, allowCallerOverride, isActive}` |
| PUT/DELETE | `/api/tenants/{tenantId}/routing-rules/{ruleId}` | |
| GET | `/api/tenants/{tenantId}/quotas` · `/quotas/{quotaId}` | Each quota with `usedInCurrentPeriod`, `remaining`, `usagePercent`, `isExceeded`, `periodKey`, `periodEndsAt` (UTC) |
| PUT | `/api/tenants/{tenantId}/quotas` | **SystemAdmin**: create or replace `{channel|null, period: Daily|Monthly, limit}` |
| PATCH | `/api/tenants/{tenantId}/quotas/{quotaId}` | **SystemAdmin**: change after creation: `{ "limit": 5000 }` sets, `{ "adjustBy": 500 }` raises, `{ "adjustBy": -200 }` lowers (never below 0). Effective on the next send; lowering below the current usage blocks sends until the period ends (`isExceeded: true`) |
| POST | `/api/tenants/{tenantId}/quotas/{quotaId}/reset-usage` | **SystemAdmin**: current period starts again from 0 (e.g. extra volume purchased) |
| DELETE | `/api/tenants/{tenantId}/quotas/{quotaId}` | **SystemAdmin** |
| GET/POST | `/api/tenants/{tenantId}/webhooks` | Register provider callbacks: `{providerConfigurationId, signingSecret?}` → callback path + secret (shown once) |
| POST | `/api/tenants/{tenantId}/webhooks/{id}/rotate-secret` | `{signingSecret?, gracePeriodMinutes}` |
| DELETE | `/api/tenants/{tenantId}/webhooks/{id}` | Deactivate |
| GET | `/api/tenants/{tenantId}/dead-letters` | Dead-lettered, failed and uncertain deliveries |
| POST | `/api/tenants/{tenantId}/dead-letters/{deliveryId}/requeue` | Replay (fresh attempt budget) |

Provider settings/secrets per product are listed by `GET /api/providers` (`requiredSettings`, `requiredSecrets`, capabilities).

## 4. Templates (role: TenantAdmin)

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/tenants/{tenantId}/templates?code=&includeInactive=` | Own + shared templates, all versions |
| POST | `/api/tenants/{tenantId}/templates` | New version: `{code, channel, language, subject, body, shared}` (older versions deactivated) |
| POST | `/api/tenants/{tenantId}/templates/{id}/activate` · `/deactivate` | Toggle |
| POST | `/api/tenants/{tenantId}/templates/preview` | `{code, channel, language, data}` → rendered `{subject, body}`; 400 lists missing placeholders |

## 5. Reports (role: TenantAdmin)

Common query: `from, to (≤ 1 year, default last 30 days), channel, provider, notificationType, status`.

| Path | Content |
|---|---|
| `GET /api/tenants/{tenantId}/reports/summary` | Totals, success/failure rates, status by channel, retries, dead letters, uncertain, quota consumption |
| `GET /api/tenants/{tenantId}/reports/providers` | Per provider: calls, accepted, failed, uncertain, skipped, avg/max latency, success rate |
| `GET /api/tenants/{tenantId}/reports/cost` | `{rows, totals, unpricedMessages, notes}`. Rows per provider and currency: `acceptedMessages`, `billableUnits` (SMS = segments: 160/153 GSM-7, 70/67 Arabic/UCS-2), `cost`, `averageCostPerMessage`, `uncertainMessages` + `possibleExtraCost` (timeouts the provider may have billed), `unpricedMessages` (no price configured: unknown, not counted as 0), `pricedAtCurrentListPrice` (sent before price snapshots existed). Totals are per currency, never summed across currencies. The price is frozen on each accepted attempt (account price, else catalog list price), so later price changes never rewrite history. Fallbacks after a failure and rejected recipients are not billed |
| `GET /api/tenants/{tenantId}/reports/daily-volume` | Deliveries per day and channel |
| `GET /api/admin/reports/tenant-usage` | **SystemAdmin**: usage per tenant (paged, `search` = tenant code) |

## 6. Platform administration (role: SystemAdmin)

| Method | Path | Purpose |
|---|---|---|
| GET/POST | `/api/admin/tenants` | List / onboard `{code, name, defaultLanguage, timeZoneId}` |
| GET | `/api/admin/tenants/{id}` | |
| PUT | `/api/admin/tenants/{id}/policies` | `{criticalOverridesUserPreferences, quotaExceededPolicy, requestsPerMinute, defaultLanguage, timeZoneId}` |
| POST | `/api/admin/tenants/{id}/activate` · `/deactivate` | |
| GET | `/api/providers` | Catalog (TenantAdmin can read) |
| PUT | `/api/providers/{key}` | `{isEnabled, estimatedCostPerMessage?, costCurrency?}`: enable/disable a product platform-wide and set its list price per billable unit (≥ 0, ≤ 6 decimals, ISO-4217 currency required with a price) |
| GET | `/api/admin/quotas` | Every tenant's quotas with live usage; `minUsagePercent=80` / `exceededOnly=true` find tenants near or over their limit |
| POST | `/api/providers/re-encrypt-secrets` | After master-key rotation |

## 7. End users (role: TenantUser)

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/me/inbox?search=&unreadOnly=&isRead=&from=&to=&page=&pageSize=` | Own in-app notifications |
| GET | `/api/me/notifications/stream` | **Server-Sent Events**: same pushes as the hub over plain HTTP. Events: `ready` `{unread, keepAliveSeconds}`, `notification` (id = notification id, data = the SignalR payload); `: keep-alive` comment every 15 s; `retry: 5000`. Token in `Authorization` or, for browser `EventSource`, `?access_token=` (accepted on this path and `/hubs` only) |
| GET | `/api/me/inbox/unread-count` | |
| POST | `/api/me/inbox/{id}/read` · `/api/me/inbox/read-all` | |
| GET/PUT | `/api/me/preferences` | `{language, preferredChannels, disabledChannels, disabledNotificationTypes, quietHoursStart, quietHoursEnd, timeZoneId, allowCriticalOverride}` |

### SignalR hub `/hubs/notifications`
Connect with the JWT (`accessTokenFactory`). Server → client method **`notification`**:
`{ deliveryId, notificationId, notificationType, priority, title, body, sentAt }`. Each connection joins only
`t:<tenant>:u:<user>` from its token. On disconnect (client close, network drop, server shutdown) the connection leaves
its group explicitly and the per-user presence count is updated (logged with the remaining open connections).

Both the hub and the SSE stream are in-process: with several API instances, add a SignalR backplane (Redis / Azure
SignalR) so a push produced on one instance reaches users connected to another. The In-App copy is stored in SQL either way.

## 8. Provider callbacks (anonymous, signed)

| Method | Path | Purpose |
|---|---|---|
| POST | `/api/webhooks/{providerKey}/{token}` | Delivery receipts → `{received, applied, duplicates, unmatched}`. Body ≤ 1 MB, must be valid UTF-8 (signatures are checked over the exact bytes; invalid bytes → 400), rate limited to 600 requests/min per caller IP. The URL used for URL-based signatures (Twilio) is `Webhooks:PublicBaseUrl` + path when configured, else the forwarded scheme/host from trusted proxies |
| GET | `/api/webhooks/{providerKey}/{token}?hub.mode=subscribe&hub.verify_token={token}&hub.challenge=…` | Meta subscription handshake |

## 9. Development

`POST /api/dev/token` `{userId, tenantId, roles[], lifetimeMinutes}` → `{accessToken}` (only when `Jwt:EnableDevTokens`).
Ready-made request sequence: `Multi_Tenant_Notification_Gateway/demo.http`.
