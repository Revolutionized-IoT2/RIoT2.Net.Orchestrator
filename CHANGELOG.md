# Changelog

All notable changes to `RIoT2.Net.Orchestrator`. A version is released by pushing a git tag. CI
then builds and pushes the Docker image to GitHub Container Registry.

## [Unreleased]

## [1.28.1] - 2026-12-08

- Fixed: updated to `RIoT2.Core.*` 2.5.1, which overrides `ReadAsPropertyName` and `WriteAsPropertyName` on
  `LenientStringConverter`. Stored node configurations with `ValueSchema.Properties` (such as a forecast schema)
  failed to load at startup with `NotSupportedException`, leaving `GET /api/nodes/{id}/configuration` returning `404`.

## [1.28.0] - 2026-12-01

A node's documents for the UI, such as the EV charging cost report
([I65](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-4b.md#i65-charging-sessions-card-s)).

- Added: `GET /api/nodes/{id}/documents` (the node's `NodeDocument` list) and `GET /api/nodes/{id}/documents/{name}` (the
  file, at most 20 MB), Viewer, through `NodeDocumentService`. A name that isn't a plain document name (`NodeDocuments`)
  is `400` without asking the node; an offline node or a missing document `404`; a node that fails or doesn't answer
  `502`. Needs RIoT2.Net.Node 2.5.0 for the files. Built on `RIoT2.Core.*` 2.5.0. Tests: `NodeDocumentServiceTests` in
  RIoT2.Tests.

## [1.27.0] - 2026-11-14

The changes of 1.25.0, 1.26.0 and 1.27.0 (all 2026-11-14), not split by version.

Dashboard and workflow building over MCP ([I60](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-4b.md#i60-dashboard-and-workflow-building-over-mcp-m),
[ADR 0018](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/adr/0018-mcp-server-and-remote-ai-access.md), amended). Additive.

- Added: the MCP tool group `dashboard` (Admin, off by default): `get_dashboard`, `list_dashboard_cards`, the page
  tools (add, update, remove), the card tools (add, update, move, remove), `save_dashboard`, `list_dashboard_versions`
  and `restore_dashboard_version`. They use a compact form (ids, kind, settings, report and command ids), fill in
  defaults, the legacy type and template details, and check every card against the UI's card catalog and the
  templates; a refused call says what to fix and saves nothing.
- Added: the card catalog the UI uploads, `GET`/`PUT /api/v2/dashboard/cards` (PUT Admin; `409` for an older UI's),
  stored as `StoredObjects/DashboardCardCatalog/default.json`.
- Added: dashboard versions. Every save that changes the dashboard (the editor, an MCP tool, a restore, a backup
  restore) records one in `StoredObjects/DashboardVersion/` with its source, caller and summary; the newest 10 are
  kept, and the dashboard found at the first start is kept as a baseline. `GET /api/v2/dashboard/versions`,
  `GET /api/v2/dashboard/versions/{id}`, `POST /api/v2/dashboard/versions/{id}/restore` (Admin).
- Added: the MQTT notice `riot2/orchestrator/dashboard` `{ versionId, savedAt, source }` after every new version.
- Added: the MCP tools `list_workflow_activities` and `get_workflow_activity` (group `workflows`), from the designer's
  activity catalog, with an example activity and connection for the definition model.
- Changed: the MCP activity log's target also reads `cardId`, `pageId` and `versionId`.

## [1.24.0] - 2026-11-05

Device account sign-in: a "Connect" button in the UI links a device to its cloud account with an OAuth 2.0
authorization code (Netatmo first), instead of the user copying tokens. Needs `RIoT2.Core.*` 2.4.0 (pinned; packed
locally, not yet on GitHub Packages) and a Node with the `/api/device/{id}/authorization/start` and `/complete` routes.
Additive: existing routes and stored data are unchanged.

- Added: `POST /api/Nodes/{nodeId}/devices/{deviceId}/authorization` (Admin), body `{ redirectUri, origin }`. It checks
  that `redirectUri` is an absolute http(s) URL ending in `/api/oauth/callback` without user info, query or fragment,
  and that `origin` is a bare `scheme://host[:port]`, creates a single-use state (32 random bytes, base64url, valid
  10 minutes, at most 100 waiting, in memory), and asks the node for the provider's sign-in page:
  `200 { authorizeUrl }`; 400 for a bad body; 404 for an offline node or a device the node doesn't have; 409 when the
  device isn't ready (the node's message); 429 when 100 sign-ins wait; 502 when the node failed or didn't answer.
- Added: `GET /api/oauth/callback`, anonymous: the provider's redirect. It takes the state (once, also on a provider
  error), hands the code with the stored redirect URI to the node, and answers a small HTML page (`no-store`,
  `no-referrer`, a nonce-based CSP) that posts `{ type: "riot2-device-authorization", nodeId, deviceId, success,
  message }` to the stored origin and closes the popup. Unknown or expired state: 400, without a script. Neither the
  code nor the state is logged.
- Changed: a device configuration's `authorization` (the template's sign-in descriptor) is not stored, like
  `parameterDefinitions`; stored files and hashes are unchanged.
- Changed: `RIoT2.Core.Contracts`, `.Http`, `.Mqtt` and `.Hosting` 2.4.0.
- Changed: a bridged Matter thermostat takes its setpoint limits from the range (schema minimum and maximum) of the
  command each setpoint is bound to, scaled like the binding, instead of always 7-30 °C heating and 16-32 °C cooling;
  without a range the defaults stay. A Harvia sauna's 40-110 °C setpoint now fits, and the MELCloud, myUplink and
  Themo thermostats get their units' own ranges. The limits are part of the endpoint's signature, so such a
  thermostat is composed again once (under the same endpoint id) after the update.

## [1.23.0] - 2026-11-04

Forecasts and command plans ([ADR 0019](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/adr/0019-forecasts-and-command-plans.md)).
Built on `RIoT2.Core.*` 2.3.0 and `RIoT2.Elsa.Workflows` 2.1.0. Additive: existing routes, tools and stored data are
unchanged.

- Added: forecasts. A report whose value is a forecast series (`ForecastSeries`) is also kept whole, the latest per
  report, in `StoredObjects/forecasts.db`; an invalid series is logged and not kept. `GET /api/v2/forecasts` lists them,
  and `GET /api/v2/forecasts/{id}` answers a window (`all`, `today`, `tomorrow`, `next` hours, `range`) with its
  figures (`ForecastSummary`). Today and tomorrow are the orchestrator's local days.
- Added: command plans. `POST /api/v2/command-plans` gives a command values at future times (1-200 steps, at least a
  minute apart, 24 hours back to 7 days ahead); a plan replaces the command's active plan. Steps go through the command
  outbox at their times, and are followed to their delivery status. After a pause only the latest missed step is
  sent (`catchUp` `latest`), or none (`none`). `GET` lists and reads plans, `DELETE /api/v2/command-plans/{id}` and
  `DELETE /api/v2/command-plans?commandId=` end them (Operator). Plans are kept in `StoredObjects/command-plans.db`
  (finished ones for 30 days).
- Added (embedded workflows): RIoT Forecast and RIoT Command Plan read forecasts and submit plans in process.
- Added (Run LLM): `read_forecast` with the ReadValues tools, and `plan_command` with the new PlanCommands tool. It
  plans only the step's allowed commands, and each plan counts against the command limit. The system prompt gives
  the local time now. `list_values` marks forecast reports with `forecast: true`.
- Added (MCP): `read_forecast` and `list_command_plans` (read), and `plan_command` (commands, a write, only for the
  allowed commands).
- Added: `GET /api/workflows/templates` marks forecast reports with `forecast: true`.

## [1.22.1] - 2026-11-03

- Fixed: `send_command` (MCP) and the Run LLM step's command tool could answer `sent` for a command that
  expired, because they stopped waiting exactly at its time-to-live; they now wait up to 2 s longer for
  the outbox to record `expired`.

## [1.22.0] - 2026-11-03

The MCP server and remote AI access ([I57](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i57-mcp-server-and-remote-ai-access-m),
[ADR 0018](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/adr/0018-mcp-server-and-remote-ai-access.md)).

- Added: an MCP server (`ModelContextProtocol.AspNetCore`, Streamable HTTP, stateless) at `/mcp` with
  `RIOT2_MCP_ENABLED=true`. Tools in groups: values (`list_values`, `read_value`, `read_values`), health
  (`list_nodes`, `get_system_health`), `send_command` (only the allowed commands, through the command outbox),
  `set_variable`, workflows and their runs, `cancel_workflow_run`, and configuration (node configurations with every
  device parameter redacted, variables, workflows). The policy (groups, allowed commands, writes per minute, the
  listeners' switches) is the stored `McpConfiguration`; a new installation only reads.
- Added: a remote MCP listener with `RIOT2_MCP_AUTH=cloudflare-access` or `oidc`, on its own port
  (`RIOT2_MCP_REMOTE_PORT`, default 8090), serving only `/mcp` and its protected resource metadata. It validates a
  token on every request in every security mode, gives at most `RIOT2_MCP_REMOTE_MAX_ROLE` (default operator), can
  admit only `RIOT2_MCP_ALLOWED_SUBJECTS`, and allows 120 requests a minute per user.
- Added: `/api/v2/mcp` (`McpController`): the status, the tool policy (`PUT` is Admin) and the latest tool calls.
- Added: the metrics `riot2.mcp.tool_calls` and `riot2.mcp.auth_failures`; every tool call is logged as `RIoT2.Mcp`.
- Changed: the Run LLM step's tools share their values and commands with the MCP tools (`Services/Tools/RiotTools`);
  their behaviour is unchanged.
- Changed: configuration backups restore `McpConfiguration`.

## [1.21.0] - 2026-11-03

Workflows in the orchestrator, the designer's API and Run LLM ([I55](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i55-integrated-workflows-and-run-llm-m),
[ADR 0016](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/adr/0016-integrated-workflows-and-llm.md)). Needs Elsa 2.0.0 in the remote
mode. Workflows from the Elsa container need moving, or `RIOT2_WORKFLOW_MODE=remote`: read the
[upgrade notes](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/upgrading.md#integrated-workflows-and-run-llm-elsa-200-orchestrator-1210-ui-1110).

- Added: `RIOT2_WORKFLOW_MODE`. `embedded` (the default) runs Elsa 3.9 with the RIoT activities in
  this process (the `RIoT2.Elsa.Workflows` package), stores workflows in `StoredObjects/elsa.sqlite.db`
  and hands triggers from the outbox to the engine in process. `remote` keeps the gRPC delivery to
  the Elsa container. `RIOT2_LATITUDE` and `RIOT2_LONGITUDE` locate sunrise and sunset for embedded
  schedules. Elsa's HTTP endpoint activities listen at `/workflows/*`.
- Added: `/api/workflows` (`WorkflowsController`) for the UI's designer: status, the activity
  catalog, templates for the RIoT selectors, list, get, versions, save, import, export, publish,
  retract, delete, runs and cancel. It's the same in both modes; in the remote mode it forwards to the
  Elsa host and answers `503` while that is offline.
- Added: `/api/llm` (`LlmController`): language model connections (OpenAI, Azure OpenAI, Anthropic,
  OpenAI-compatible), with API keys encrypted by ASP.NET Data Protection (keys in
  `StoredObjects/.keys`) and never returned; a connection test; `POST /api/llm/run` for Run LLM steps
  (the remote host calls it); and the usage per connection and day from `StoredObjects/llm-usage.db`.
  The steps' tools read values and send only the allowed commands, through the command outbox.
- Changed: `IAutomationProvider` has two implementations on one outbox base,
  `EmbeddedAutomationProvider` and `ElsaAutomationProvider` (remote). The Elsa meter is exported
  with the others.
- Changed: configuration backups restore `LlmConnection` objects. They don't contain the workflows
  or the Data Protection keys (full-system backups do).
- Changed: RIoT2.Core 2.2.0 (`RIoT2.Core.Contracts`, `.Http`, `.Mqtt`, `.Hosting`), for the UI's dashboard cards.
- Fixed: the dashboard keeps the ids the UI gives its pages and cards; they were dropped on save. Every page, card
  and element without an id gets a new one when the dashboard is loaded (in memory, so
  `GET /api/dashboard/configuration` always has them) and when it's saved; an existing id never changes. A card's
  `kind` and `settings` are stored as sent.
- Added: the report and command template listings (`/api/nodes/report/templates`, `/api/nodes/command/templates`)
  and the dashboard's templates carry a template's `schema` (Core 2.2.0), the device's description of the value.

## [1.20.0] - 2026-11-03

The system health page ([I46](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i46-system-health-page-m)).

- Added: `GET /api/v2/system/health` (`SystemController`, viewer policy): the orchestrator's version,
  start and `/health` checks, the outbox summary, and every node, connector and workflow engine it
  knows (configured, or seen online since it started; no dashboards) with its online state, when that
  state began and its presence changes, version, configuration sync, and for configured device nodes
  every device's state now and the last error seen. Online device nodes are asked for their device
  states, at most 5 s each.
- Added: `NodeHistory`, fed by `OnlineNodeService`: the last 20 presence changes of up to 256 nodes,
  and the last error of up to 1,024 devices (from a node's status and from its device states). It is
  kept in memory, so it starts empty after a restart.

## [1.19.0] - 2026-11-03

Core 2.0 ([I45](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i45-core-20-remove-compatibility-layers-m)).

- Removed: the `json-naming-policy` request header (`pascal`, `lower`), deprecated since 1.11.0.
  Every response is camelCase; a request with the header gets camelCase too, without the
  `Deprecation` response header. External scripts that sent it must read camelCase.
- Changed: built on `RIoT2.Core.*` 2.0.0 (no Newtonsoft.Json, source-generated contract metadata).
  The wire format and the stored files are unchanged. `openapi/riot2-orchestrator.json` lists the
  media types in the framework's order, now that the profile formatters are gone.

## [1.18.0] - 2026-11-02

Matter completion ([I43](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i43-matter-completion-m), ADR 0010), with RIoT2.Matter 1.1.0. No port, user, volume, variable or
JSON changes.

- Fixed: a bridged endpoint keeps its endpoint id when the configuration changes. After a restart, an
  endpoint with no recorded id could take the id recorded for another one that was later in the
  configuration or temporarily removed, so Google Home showed the wrong device under the old one. A new
  endpoint now gets an id above every id ever recorded (`MatterBridgedEndpoints.NextUnusedEndpointId`).
- Changed (RIoT2.Matter 1.1.0): bindings written by a Matter controller reach their peers through
  DNS-SD, and are tried again every 30 s; the Matter stack's session and peer tables are bounded, PASE
  arithmetic is constant-time and its ids are unpredictable (backlog item 8, S10).

## [1.17.0] - 2026-11-02

Connectors for the UI ([I39](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i39-connectors-in-the-ui-and-a-prometheus-exporter-m), [design 7.3](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/connector-sdk.md) phase 3), with RIoT2.Core 1.22.0. No port, user, volume or
variable changes; additive JSON.

- Added: `GET /api/v2/connectors`: the online connectors (`nodeType` 4) with their name, `nodeBaseUrl`
  and manifest, and each one's own `/health` body (read in parallel, 8 s each; also with 503), or
  `healthError` when it doesn't answer.
- Changed: `riot2.nodes.online` counts connectors as `type="connector"` (they were `unknown`).

## [1.16.0] - 2026-11-02

Sync status for the UI ([I36](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i36-sync-and-command-status-in-the-ui-m), [design 7.2](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/desired-state-configuration.md) phase 6), with RIoT2.Core 1.19.0. No
port, user, volume or variable changes; additive JSON.

- Added: `GET /api/v2/nodes/sync`, every configured node's sync (`isOnline`, `pluginManifest`,
  `desiredRevision`, `appliedRevision`, `syncState`, `configurationState`, `lastError`,
  `failedDevices`) without asking the nodes for their device states, for the UI to poll.
- Added: `POST /api/v2/nodes/{id}/configuration/apply` (Operator) sends the node its configuration
  command again ("re-apply"): `202`, `404` for an unknown node, `409` while it is offline.
- Added: `GET /api/nodes` also reports `configurationState` and `failedDevices`; `pluginManifest`
  falls back to the one in the node's retained status while it is offline, and carries
  `coreVersion` and `sha256` (Core 1.19.0).

## [1.15.0] - 2026-11-02

The optional security mode's seams ([I34](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i34-security-seams-with-the-mode-fixed-at-off-m), [design 7.5](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/security-mode.md) phase S0), with RIoT2.Core 1.18.0. No port, user,
volume or JSON changes; with the default mode `off` nothing is enforced.

- Added: `GET /api/security/info` (anonymous): `{ "mode": "off", "features": [], "loginRequired":
  false, "realtime": "mqtt" }`. It is in `openapi/riot2-orchestrator.json`.
- Added: every controller action has a policy. Reads are `Viewer`; commands and report states
  `Operator`; node, variable, dashboard, Matter (including the QR code), plugin-check and backup
  writes `Admin`. The `LocalTrust` scheme passes them all while the mode is `off`.
- Added: `RIOT2_SECURITY_MODE` (only `off` is accepted; `audit` or `on` stops the start),
  `RIOT2_SECURITY_FEATURES`, `RIOT2_API_KEY` (sent in `X-RIoT2-Key` to nodes and to Elsa's gRPC
  endpoint) and `RIOT2_CORS_ORIGINS` (used once the `api` feature exists; any origin while `off`).
- Added: `RIOT2_MQTT_TLS` and `RIOT2_MQTT_CA_FILE` connect to a TLS broker.
- Changed: calls to nodes and plugin URL checks use `IHttpClientFactory` clients (`riot2-nodes`,
  `riot2-plugins`) that pass the outbound URL policy (allow-all while `off`). The plugin check
  sends a `HEAD` request as before, and reports the HTTP error instead of `Error in Web.GetHeaders`.

## [1.14.2] - 2026-11-02

Supply chain ([I33](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i33-supply-chain-s)). No port, user, volume, variable or JSON changes.

- Build: the Dockerfile's base images are pinned by digest (`<image>:<tag>@sha256:...`), rebuilt on
  the current .NET 10 / base image patches. Renovate updates the digests.
- The image carries an SPDX SBOM and a provenance attestation; the tag now names an image index.
  `docker pull` and compose are unaffected.
- Build: `renovate.json` extends the shared Renovate preset ([I33](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i33-supply-chain-s)). Renovate opens grouped
  update pull requests once the app is installed (MA7).

## [1.14.1] - 2026-11-02

With RIoT2.Core 1.17.0. No port, user, volume, variable, JSON or API changes.

- Build: nullable reference types ([I32](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i32-nullable-reference-types-m)) are enabled, and CI fails on a nullable warning.
  MVC keeps treating non-nullable request members as optional
  (`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`), so every request that was
  accepted before still is.
- Docs: `openapi/riot2-orchestrator.json` follows the annotations. A member that a valid response
  always carries is no longer marked nullable, and one that can be null (`lastRun`, `oldestPending`)
  is. Routes and `required` lists are unchanged.
- Build: the threading analyzers ([I31](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i31-async-cleanup-part-2-and-threading-analyzers-m)) run in every project from the shared
  `Directory.Build.props` and `.editorconfig`: a blocking wait, `async void` or an unobserved task
  fails the CI build. No change to the shipped binaries.
- Changed: the MQTT work queue takes an item without waiting when there is room; it only blocks the
  change event (deliberate backpressure, a justified suppression) when the queue is full.

## [1.14.0] - 2026-11-02

Typed device options ([I30](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i30-typed-device-options-m)), with RIoT2.Core 1.16.0. No port, user, volume, variable or
stored-format changes.

- Added: `GET /api/nodes/{id}/device/templates` passes on the templates' `parameterDefinitions`.
- Changed: `POST /api/nodes/configuration` drops `parameterDefinitions` from every device before it
  stores and hashes the configuration, so stored files and hashes stay as they were.

## [1.13.1] - 2026-11-01

- Fixed: the image starts again (1.13.0 failed with `FileNotFoundException` for
  `Microsoft.Bcl.AsyncInterfaces`): built with RIoT2.Core 1.14.1, whose `RIoT2.Core.Mqtt` declares
  that dependency ([I28](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i28-narrow-references-and-generated-models-m)). Don't run 1.13.0.

## [1.13.0] - 2026-11-01

Narrow Core references ([I28](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i28-narrow-references-and-generated-models-m), plan M1 step 4), with RIoT2.Core 1.14.0. No route, port, user,
volume or JSON changes.

- Changed: references `RIoT2.Core.Contracts`, `RIoT2.Core.Http`, `RIoT2.Core.Mqtt` and
  `RIoT2.Core.Hosting` instead of the `RIoT2.Core` facade, so the image no longer carries the
  device SDK or the node runtime. Quartz (`CronExpression` for `RIOT2_BACKUP_SCHEDULE` and
  `/api/nodes/validatecron`) is a direct reference, at the same 3.13.1.

## [1.12.0] - 2026-11-01

Core package split ([I27](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i27-core-package-split-m)), with RIoT2.Core 1.13.0. No route, port, user, volume or JSON
changes.

- Changed: `IOrchestratorConfigurationService`, `IOrchestratorMqttService`, `IMessageStateService`
  and `MessageStateService` are the orchestrator's own (namespace `RIoT2.Net.Orchestrator.Services`);
  RIoT2.Core's copies are `[Obsolete]` (plan M1 step 1).
- Changed: RIoT2.Core and RIoT2.Core.Hosting 1.13.0; the orchestrator still references the
  `RIoT2.Core` facade (narrower references are I28).

## [1.11.0] - 2026-11-01

Typed persistence ([I26](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i26-typed-persistence-m), plan M2 steps 4–5), with RIoT2.Core 1.12.0. No route, port,
user or volume changes. The stored files keep their format, so configurations keep their hashes,
and a downgrade to 1.10.0 reads them.

- Changed: `StoredObjectService` is typed. It implements the orchestrator's `IStoredObjectStore`
  (`GetAll<T>`, `Get<T>(id)`, `Save`, `Delete` and `DeleteAll` for `IStoredObject` types) and
  raises a typed `StoredObjectChange` (type, id, object, operation) instead of Core's `dynamic`
  `StoredObjectEvent`. There is no `dynamic` and no Newtonsoft in the orchestrator any more.
- Changed: `StoredObjects/` is read and written with System.Text.Json (`StoredObjectJson`), not
  with Newtonsoft's type-name handling. Node configurations keep their nulls, a `ValueModel` is
  still written as `{"type":n}`, and emoji are written as they are (Core 1.12.0). The node and
  dashboard JSON posted by the UI is read with `Json.Deserialize`.
- Added: legacy `Rule` files, from the retired rule engine, are moved to `StoredObjects/.archive/Rule/`
  at startup and after a restore, with a warning. The archive is not loaded, backed up or replaced.
- Deprecated: the `json-naming-policy` request header (`pascal`, `lower`). A response to a request
  with it carries `Deprecation: true`, and the first use of each value is logged as a warning.
  Core 2.0 (I45) removes it; use the default camelCase.
- Removed: the `JObjectConverter` shim in the controller JSON settings; nothing yields a `JObject`.

## [1.10.0] - 2026-11-01

System.Text.Json on the wire ([I25](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i25-systemtextjson-on-the-wire-m)), with RIoT2.Core 1.11.0. No route, port, user or
volume changes, and the JSON is the same: configurations keep their hashes, so no node re-applies
anything.

- Changed: responses, MQTT messages and the command outbox are written and read with Core's
  System.Text.Json `Json` helpers. Stored configuration (`StoredObjects/`) is still read and
  written with Newtonsoft's type-name handling until typed persistence (I26).
- Fixed: an unreadable presence message is ignored with a warning again; it now fails with
  `System.Text.Json.JsonException`.

## [1.9.0] - 2026-11-01

Orchestrator restructure ([I23](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i23-orchestrator-restructure-m), plan M3 steps 1–3).
No route, port, user or volume changes: the OpenAPI document has the same paths, operations and
schemas (only their order changed).

- Changed: every template listing comes from one `ITemplateCatalog` (`Services/Templates/`).
  `GET /api/nodes/report/templates` now includes each template's `model`, like
  `/api/report/templates`, and `GET /api/nodes/variable/templates` includes `address` (empty), like
  `/api/variable/templates`. Golden files: RIoT2.Core `contracts/golden/http/templates-*.json`.
- Changed: `NodesController` is split by resource, with the same routes and OpenAPI tags:
  `NodesController` (configurations and online status), `TemplatesController` (every template
  listing, also those of `ReportController`, `CommandController` and `VariableController`),
  `StateController`, `VariablesController` (replaces `VariableController`), `PluginsController` and
  `CronController`. No controller has more than about 150 lines.
- Changed: without a stored state, `GET /api/nodes/report/{id}/state` asks only the node that owns
  the report for its templates, instead of every online node.
- Changed: `MatterBridgeService` keeps the lifecycle and delegates to `MatterCredentials`
  (credentials directory, fabric store key and fabric table), `MatterProvisioning` (onboarding
  bundle), `MatterHostNetwork` (network interfaces) and `MatterBridgedEndpoints` (endpoint
  composition, report routing and reachability).
- Security: pins `System.Security.Cryptography.Pkcs` 10.0.14. RIoT2.Matter 1.0.0 brings 10.0.12,
  which has two denial-of-service advisories (GHSA-846f-f764-76mx, GHSA-2fmv-rv2c-59x7).

## [1.8.0] - 2026-11-01

Metrics ([I22](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i22-metrics-m), design 7.4 phase 4), with RIoT2.Core 1.10.0.
No port, user or volume changes.

- Added: the meter `RIoT2.Orchestrator`: `riot2.reports.received` and `riot2.reports.unknown_template`
  (by node), `riot2.workflow.deliveries` (by outcome), `riot2.outbox.pending` and
  `riot2.outbox.oldest_age_seconds` (by kind), `riot2.commands` and the `riot2.command.latency`
  histogram (by outcome), `riot2.nodes.online` (by type) and `riot2.nodes.out_of_sync` (by state).
- Added: `OTEL_EXPORTER_OTLP_ENDPOINT` exports them, with `riot2.mqtt.*`, ASP.NET Core and runtime
  metrics, over OTLP; `RIOT2_TRACING=true` adds traces. Unset, nothing is exported.

## [1.7.0] - 2026-11-01

Backup and restore ([I21](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i21-backup-and-restore-m), design 7.4 phase 3).
No port or user changes; mount a volume at `/app/Backups` for scheduled backups.

- Added: `POST /api/v2/backup` returns a zip of `StoredObjects/` (without `outbox.db`) and the
  Matter credentials folder, with a `backup-manifest.json` (format version, time, kind,
  orchestrator id, versions, and each file's size and SHA-256).
- Added: `POST /api/v2/restore` (zip body) and `POST /api/v2/backups/{name}/restore`. The whole
  archive is checked first: a damaged, changed or foreign zip, an unsafe path, a file that doesn't
  load or a newer format is rejected with `400` and every reason, and nothing changes. Otherwise
  the current configuration is saved as `Backups/riot2-pre-restore-<time>.zip`, the Matter bridge
  stops, the files are replaced while saves wait, every cache reloads, the bridge starts again,
  and every node gets a configuration command.
- Added: `RIOT2_BACKUP_SCHEDULE` (a Quartz cron expression with seconds; unset is off) writes
  `Backups/riot2-backup-<time>.zip`; `RIOT2_BACKUP_RETENTION` (default 7) is how many backups are
  kept. `GET /api/v2/backups` lists them with the schedule and the last run, and
  `GET /api/v2/backups/{name}` downloads one.
- Changed: the image creates `/app/Backups`. The OpenAPI document describes the zip bodies.

## [1.6.0] - 2026-11-01

Consistent logging ([I20](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i20-consistent-logging-s), design 7.4 phase 2), with RIoT2.Core 1.9.0.

- Changed: logging comes from `AddRIoT2Logging()` (RIoT2.Core.Hosting). The console and
  `Logs/RIoT2.log` get the same lines, in a new format (`<time> [INF] <category>: <message>`),
  or compact JSON with `RIOT2_LOG_FORMAT=json`; `RIOT2_LOG_LEVEL` sets the level. Files roll
  daily and at 50 MB, 14 are kept (before: daily, no limit). ASP.NET Core's own messages, which
  went to the console only and in another format, go through the same pipeline.
- Added: each outbox delivery runs in a `CorrelationId` (commands) or `MessageId` (workflow
  triggers) log scope; queueing a command (`Debug`) and its result are logged in it too.
- Removed: the direct Serilog package references.

## [1.5.0] - 2026-10-14

Desired-state configuration ([I16](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i16-desired-state-configuration-for-net-nodes-m),
[design 7.2](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/desired-state-configuration.md) phases 2–3). Built on `RIoT2.Core` 1.8.0. No port, user, volume or
variable changes; update in any order with the nodes.

- Added: every node configuration has a `revision` (counts content changes) and a `hash`, also on
  each device entry. Configurations saved before get revision 1. `GET /api/nodes/{id}/configuration`
  sends the hash as `ETag` and answers `If-None-Match` with `304`, and configuration commands carry
  `revision` and `hash`, so a Node 1.5.0 skips a configuration it already runs.
- Added: the orchestrator subscribes to `riot2/node/+/status`. `GET /api/nodes` reports
  `desiredRevision`, `appliedRevision`, `syncState` (`inSync`, `pending`, `failed`, `legacy`) and
  `lastError`; a failed configuration is logged. Deleting a node clears its retained status.
- Fixed: `GET /api/nodes/{id}/configuration?state=true` wrote the last command values into every
  stored node configuration, so nodes downloaded them and could restart devices. It now returns a
  copy.
- Fixed: a configuration command sent right after a save could carry the configuration from before
  the save.
- Changed: an empty presence payload (a cleared retained message) is ignored without a warning.

## [1.4.0] - 2026-10-14

Command results and API v2 ([I15](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i15-command-results-and-api-v2-m),
[design 7.1](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/reliable-delivery.md) phase 2). Built on `RIoT2.Core` 1.7.0. Update before
RIoT2.UI 1.2.0, which uses the new `/api/v2` routes; nodes can be updated in either order.

- Changed: every command goes through the outbox (`CommandOutbox`, one dispatcher per node), from
  `POST /api/command/execute`, Elsa and the Matter bridge alike. It waits while its node is offline
  and expires after `RIOT2_OUTBOX_COMMAND_TTL` (new, default 30 s); before, it was published once
  and lost if the node was offline. `POST /api/command/execute` still returns 200 once queued.
- Added: command results. Commands carry a `correlationId`; a node that advertises
  `command-result/1` (Node 1.4.0) must answer on `riot2/node/{id}/command/result` within five seconds,
  or the command is sent again with the same id. `executed` and `duplicate` (executed before, its
  answer lost) set the command state, `failed` and `unknownCommand` are final, `rejected` is retried. Other nodes are sent each
  command once (`sent`), as before.
- Added: `POST /api/v2/commands` (`{ id, value, ttlSeconds?, wait? }`, 202 or with `wait` 200 and
  the final status) and `GET /api/v2/commands/{correlationId}`.
- Added (backlog item 7): `DELETE /api/v2/nodes/{id}`, `DELETE /api/v2/variables/{id}`,
  `DELETE /api/v2/reports/history`, `POST /api/v2/matter/commissioning/open`,
  `POST /api/v2/matter/devices/refresh` and `POST /api/v2/matter/reset`. The old state-changing
  `GET` routes still work; they are deprecated, answer with a `Deprecation` header and log their
  first use.
- Changed: the outbox health check and summary include commands (`kind` `command`, `target` the node id).

## [1.3.1] - 2026-10-14

Image for the compose install ([I12](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i12-one-command-install-s)). No code, port, user or variable changes.

- Added: a Docker `HEALTHCHECK` on `/health` (MQTT connection and outbox), on the port in
  `ASPNETCORE_HTTP_PORTS`, so `docker ps` and compose's `service_healthy` see the orchestrator's
  state.

## [1.3.0] - 2026-10-14

Durable workflow delivery ([I11](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i11-durable-workflow-delivery-m),
[design 7.1](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/reliable-delivery.md) phase 1).
Built on `RIoT2.Core` 1.5.0. Upgrade RIoT2.Elsa to 1.3.0 first, so that redelivered triggers are
deduplicated; an older Elsa works too, but may run a redelivered trigger twice.

- Changed: workflow triggers go through a durable outbox, `StoredObjects/outbox.db` (SQLite) on the
  existing volume. A trigger is no longer dropped when Elsa is slow, restarting or not yet online,
  or when the orchestrator restarts. It is retried with backoff (1 s, 2 s, 4 s … at most 30 s), in
  order, and expires after its time-to-live. Before, a failed delivery was logged and dropped, a
  report was dropped while no workflow node was online, and queued deliveries were discarded on
  shutdown.
- Changed: a delivery attempt's gRPC deadline is five seconds or the trigger's expiry, whichever
  comes first, so a trigger never reaches Elsa after its time-to-live.
- Added `RIOT2_OUTBOX_WORKFLOW_TTL`, the trigger time-to-live in seconds (1–86400, default 300).
- Added `GET /api/v2/outbox/summary`: messages per status, the oldest pending message and the last
  ten errors.
- Changed: `/health` reports `Degraded` when more than 500 triggers are pending or one is older than
  half its time-to-live (new `outbox` check).
- Changed: each trigger carries its outbox id in the new gRPC field `TriggerRequest.message_id`
  (wire-compatible), which RIoT2.Elsa 1.3.0 deduplicates on.
- Changed: the orchestrator reports domain events to an `IAutomationProvider` (ADR 0008).
  `ElsaAutomationProvider` is the only implementation; `OrchestratorMqttService` no longer calls the
  gRPC client.
- Removed the volatile workflow queue and its log messages "Workflow delivery queue is full",
  "Could not process report … because no workflow node is online" and "Discarded … pending
  workflow deliveries during shutdown".

## [1.2.0] - 2026-10-13

MQTT client robustness ([I08](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i08-mqtt-client-robustness-m)). Built on `RIoT2.Core` 1.3.0. No deployment change is needed.

- Changed: the orchestrator publishes and subscribes at QoS 1, keeps at most 10,000 outgoing messages
  while the broker is unreachable (the oldest are dropped and logged), and logs a failing MQTT
  handler instead of losing it.
- Added `RIOT2_MQTT_PORT` (default 1883) for a broker on another port.
- Changed: received MQTT messages are queued for processing asynchronously; when the queue is
  full, the client stops reading and QoS 1 redelivers.

## [1.1.0] - 2026-10-13

Typed configuration ([I07](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i07-typed-configuration-s)), the route contract and golden files (I05), and fixes found by the
end-to-end tests (I06). Built on `RIoT2.Core` 1.2.0. No deployment change: the variable names are
the same.

- Changed: `OrchestratorOptions` reads and validates every setting at startup, before anything uses
  it. A start with missing or invalid settings fails with one message that lists them all, for
  example `Invalid orchestrator configuration: RIOT2_ORCHESTRATOR_ID is required; RIOT2_MQTT_IP is
  required.` `OrchestratorConfigurationService` receives `IOptions<OrchestratorOptions>`, and
  `OrchestratorConfigurationService.ValidateConfiguration` is gone. The settings can also come from
  `appsettings.json` or the command line; environment variables still take precedence over
  `appsettings.json`.

Route contract and golden files ([I05](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i05-golden-files-and-route-contract-m)). No deployment change.

- Added `openapi/riot2-orchestrator.json`, the OpenAPI document of the REST routes, generated by
  every build (`Microsoft.AspNetCore.OpenApi`, `Microsoft.Extensions.ApiDescription.Server`) and
  committed. CI fails when a build changes it; the UI tests check their URLs against it. It isn't
  served at runtime and isn't part of the image.
- Fixed: stopping the orchestrator threw `ObjectDisposedException`, because the Matter bridge is
  registered for two interfaces and was disposed twice. `DisposeAsync` is now idempotent.
- Changed: the controller JSON settings are in `OrchestratorJsonOptions`, shared by the three
  naming profiles and the golden-file tests. Output is unchanged.
- Fixed: concurrent calls of `OrchestratorMqttService.Stop` (a host stopped by its owner and by
  `Run`) ran the shutdown twice and could race with disposal. They now share one stop
  ([I06](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i06-in-process-end-to-end-harness-m), found by the end-to-end tests).
- Fixed: an empty or unreadable payload on `riot2/node/{id}/online` threw inside the MQTT queue
  and was logged as an error; an empty payload, which clears a retained message, also caused a
  `NullReferenceException`. Such a message is now ignored with a warning that shows the payload.

## [1.0.2] - 2026-10-12

- Fixed the orchestrator presence after a crash (contract divergence D2). The last will and the
  graceful stop now publish retained `{"isOnline":false}` on `riot2/orchestrator/online`, so a
  late subscriber no longer sees a stale `true`. Previously the last will went to
  `riot2/node/{orchestratorId}/online`. Subscribers already announce themselves on any message on
  this topic, so no other component changes.
- Changed the Core pin to `RIoT2.Core` 1.1.0.

## [1.0.1] - 2026-10-12

Includes the I01 publish fix (backlog item 20). No deployment change.

- Changed the Dockerfile: the GitHub Packages token is the BuildKit secret `nuget_token` and is no
  longer stored in an image layer (`docker build --secret id=nuget_token,env=NUGET_AUTH_TOKEN`).
  The `NUGET_AUTH_TOKEN` build argument is gone. `Data/Manifest.json` is written in the image from
  the `VERSION` and `IMAGE_TAG` build arguments instead of being injected with `docker commit`.
- Fixed: `FileObjectStore` rejects `\` in type names and ids on Linux too, not only on Windows.
- CI: every push runs `ci.yml` (build, image build, secret scan); a tag runs `release.yml`, which
  validates before it pushes the image.
- Fixed (backlog item 20): `dotnet publish` from a developer checkout no longer copies
  `StoredObjects/` (node configurations with device credentials), `MatterCredentials/`, `Logs/` or
  `Data/` into the output, and `.dockerignore` also excludes `Data`.

## [1.0.0] - 2026-10-12

Built on `RIoT2.Core` 1.0.1 and .NET 10. See the
[upgrade notes](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/upgrading.md).

- Changed target framework and Docker runtime image to .NET 10; the build image remains Debian
  `sdk:10.0` for `Grpc.Tools`/`protoc`.
- Changed package pins to `RIoT2.Core` 1.0.1 and `RIoT2.Matter` /
  `RIoT2.Matter.ControlBridge` 1.0.0.
- Updated gRPC dependencies to `Grpc.Net.Client` 2.84.0, `Grpc.Tools` 2.84.0 and
  `Google.Protobuf` 3.36.2 through central package management.
- Documentation: `AGENTS.md` is the AI instruction file, `CLAUDE.md` imports it, and repository
  guidance moved from the README and old instruction files into the standard layout.

## Earlier versions

Tags `0.1.0`–`0.1.18`. See `git log` and the tags; there are no release notes for them.
