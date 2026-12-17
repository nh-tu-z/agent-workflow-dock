# AgentDock Roadmap (.NET 11 port of Claude Code Router)

## Overview & Goals

Rebuild the core capabilities of [claude-code-router](https://github.com/musistudio/claude-code-router) on **.NET 11 (C# 15)** with first-class **native installers and auto-updates on Windows and macOS** (no Node.js or Electron runtime required).

---

## Milestone M0 — Scaffold & Cross-Platform Installers (Weeks 1–2) [Current]

- [x] `.NET 11` solution (`AgentDock.slnx`) with Central Package Management (`Directory.Packages.props`).
- [x] `AgentDock.Core`: `AppPaths`, `AppConfig` + source-generated JSON `ConfigStore`, `ProviderPresets`, `ModelRouter` (explicit `provider,model`, custom rules, Claude Code built-ins, ordered fallback), `ClaudeCodeProfileWriter`, `LaunchAtLogin` (Windows Registry / macOS LaunchAgent), `CliShim` (Windows User `PATH` / macOS `~/.local/bin/agentdock`).
- [x] `AgentDock.Gateway`: ASP.NET Core 11 Kestrel host (`127.0.0.1:3456`), optional API key auth, `/health`, `/v1/models`, `/v1/messages` Anthropic SSE passthrough + failover, `/api/config` management API.
- [x] `AgentDock.Desktop`: Avalonia 12 Fluent UI + system tray / macOS menu bar + Velopack bootstrap & update manager.
- [x] `AgentDock.Cli`: `agentdock` CLI (`start`, `status`, `provider add/list`, `route default`, `profile apply-claude-code`, `code`).
- [x] Packaging scripts: `build/pack-windows.ps1` (`Setup.exe` + `Portable.zip`) and `build/pack-macos.sh` (`.app` + `.pkg` + entitlements).
- [x] GitHub Actions workflows for Windows & macOS CI and tagged Release builds.
- [ ] Provision code-signing certificates (Azure Trusted Signing for Windows; Apple Developer ID + `notarytool` profile for macOS).
- [ ] Smoke-test install, auto-update, and clean uninstall on clean Windows 11 & macOS 14/15 VMs.

---

## Milestone M1 — Multi-Protocol Gateway MVP (Weeks 3–5)

- [ ] **Protocol Adapters (Anthropic ⇄ OpenAI Chat)**:
  - Convert Anthropic `/v1/messages` requests (system blocks, messages, images, `tool_use` / `tool_result`, `thinking`) to OpenAI `/v1/chat/completions` and stream OpenAI SSE chunks back as Anthropic SSE events (`message_start`, `content_block_delta`, `message_delta`, `message_stop`).
  - OpenAI `/v1/chat/completions` ingress endpoint routing to any configured provider.
- [ ] **Provider Probing & Model Discovery**:
  - `GET /v1/models` upstream fetcher, connectivity check, latency test.
- [ ] **Credential Pools**:
  - Round-robin / least-error API key rotation per provider with cooldown on `429` / `5xx`.
- [ ] **Secret Storage**:
  - `ISecretStore` backed by Windows DPAPI (`ProtectedData`) and macOS Keychain (`security` CLI / Security.framework) so `config.json` stores only `secret:<id>` references.

---

## Milestone M2 — Full Desktop Control Plane (Weeks 6–8)

- [ ] **Providers UI**: Add/edit/delete providers from presets or custom URLs, test connection, fetch & filter model catalog.
- [ ] **Server & Tray UX**: Port editor, live token/request rate indicator in tray menu, single-instance lock (`Mutex` / Unix domain socket) + `agentdock://` deep-link handler.
- [ ] **Agent Profiles UI**:
  - Claude Code (`~/.claude/settings.json` — main, haiku/fast, sonnet, opus model overrides).
  - Codex (`~/.codex/config.toml` TOML profile writer).
  - OpenCode & Kimi CLI profile writers + one-click launch with scoped env vars.
- [ ] **Auto-Update UI**: Notification banner when Velopack finds a new release on GitHub Releases, release notes viewer, one-click restart & apply.

---

## Milestone M3 — Advanced Routing & SQLite Observability (Weeks 9–11)

- [ ] **Rule Engine & Rewrites**:
  - Header/body/regex/token-threshold conditions, model prefix matching, subagent tag detection (`<CCR-SUBAGENT-MODEL>`), request header/body parameter rewrites (e.g. temperature, reasoning_effort).
- [ ] **SQLite Observability (`Microsoft.Data.Sqlite`)**:
  - Async buffered writer to `request-logs.sqlite` + optional body capture with size cap & sampling rate.
  - Token & cost attribution table per provider/model.
  - Desktop **Logs** & **Analytics** tabs (filter by agent, provider, status, latency, tokens, cost).
- [ ] **Optional Web UI (`agentdock ui`)**:
  - Serve lightweight management SPA from `AgentDock.Gateway` on `:3458` for headless / SSH / Docker users.

---

## Milestone M4 — Release 1.0 & Distribution Channels (Week 12)

- [ ] Automated Windows Authenticode signing (Azure Trusted Signing) & macOS Developer ID signing + Notarization + Stapling in `.github/workflows/release.yml`.
- [ ] Package manager manifests:
  - **Windows**: `winget` manifest (`winget install AgentDock.AgentDock`).
  - **macOS**: Homebrew Tap Cask (`brew install --cask agentdock`).
  - **.NET CLI**: NuGet global tool (`dotnet tool install -g AgentDock.Cli`).
- [ ] End-to-end integration test suite (Claude Code CLI → AgentDock Gateway → mock Anthropic & OpenAI SSE upstreams).

---

## Milestone M5 — Post-1.0 Extensions

- [ ] Client API keys with quotas, expiration, and per-key model allowlists.
- [ ] OpenAI Responses API (`/v1/responses`) & native Gemini (`generateContent`) ingress/egress adapters.
- [ ] MCP ToolHub & hosted web-search / vision fusion virtual models.
- [ ] Linux `.AppImage` / `.deb` Velopack builds & official Docker image.
