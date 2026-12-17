# AgentDock

Local model gateway & control plane for coding agents (Claude Code, Codex, OpenCode, Kimi CLI, and compatible API clients), built on **.NET 11** + **ASP.NET Core 11** + **Avalonia 12** + **Velopack**.

Inspired by [musistudio/claude-code-router](https://github.com/musistudio/claude-code-router).

## Architecture

- [`src/AgentDock.Core`](src/AgentDock.Core) — Configuration (`config.json` with source-generated JSON), provider presets, model router & fallback engine, agent profile writers (`~/.claude/settings.json`), `LaunchAtLogin` & `CliShim` helpers.
- [`src/AgentDock.Gateway`](src/AgentDock.Gateway) — In-process ASP.NET Core 11 Kestrel gateway (`127.0.0.1:3456`) exposing `/health`, `/v1/models`, `/v1/messages` (streaming SSE + ordered fallback), `/v1/chat/completions` (stub for M1), and `/api/*` management endpoints.
- [`src/AgentDock.Desktop`](src/AgentDock.Desktop) — Cross-platform Avalonia 12 desktop app with native system tray / macOS menu bar, Velopack auto-update & install hooks, hosting the gateway in-process.
- [`src/AgentDock.Cli`](src/AgentDock.Cli) — `agentdock` CLI (`start`, `status`, `config path`, `provider add/list`, `route default`, `profile apply-claude-code`, `code`).
- [`tests/AgentDock.Core.Tests`](tests/AgentDock.Core.Tests) — xUnit v3 unit tests.

See [`docs/ROADMAP.md`](docs/ROADMAP.md) for the full feature comparison and milestone roadmap.

## Prerequisites

- **.NET 11 SDK** (`11.0.100` or newer, pinned in [`global.json`](global.json))

## Quick Start (Development)

```powershell
# Build & test everything
dotnet build AgentDock.slnx
dotnet test --solution AgentDock.slnx

# Configure a provider and default route via CLI
dotnet run --project src/AgentDock.Cli -- provider add --preset anthropic --key sk-ant-...
dotnet run --project src/AgentDock.Cli -- profile apply-claude-code

# Launch the Desktop app (tray + dashboard + gateway on 127.0.0.1:3456)
dotnet run --project src/AgentDock.Desktop

# Or run headless gateway via CLI
dotnet run --project src/AgentDock.Cli -- start
```

## Building Installers (Windows & macOS)

### Windows (`Setup.exe` + `Portable.zip`)

Runs per-user (no UAC/admin required), creates Start Menu & Desktop shortcuts, registers `agentdock` in the User `PATH`, and supports delta auto-updates:

```powershell
./build/pack-windows.ps1 -Version 0.1.0 -Arch x64
# Output: artifacts/releases/win-x64/AgentDock-win-Setup.exe
```

### macOS (`.app` + `Setup.pkg` + `Portable.zip`)

Run on macOS (Apple Silicon `arm64` or Intel `x64`). Supports Developer ID code signing + Hardened Runtime entitlements ([`build/macos/entitlements.plist`](build/macos/entitlements.plist)) + Apple Notarization:

```bash
chmod +x build/pack-macos.sh
./build/pack-macos.sh 0.1.0 arm64
# Output: artifacts/releases/osx-arm64/AgentDock-osx-arm64-Setup.pkg
```

### CI/CD

- [`.github/workflows/ci.yml`](.github/workflows/ci.yml) — Builds and runs tests on `windows-latest` and `macos-latest`.
- [`.github/workflows/release.yml`](.github/workflows/release.yml) — Triggered on `v*` tags; builds `win-x64`, `win-arm64`, `osx-arm64`, `osx-x64` installers and publishes them to GitHub Releases.
