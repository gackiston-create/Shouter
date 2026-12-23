# Shouter Mobile Agent Toolchain

This folder documents the shared, opt-in mobile automation toolchain.

## Included tools

- **Appium MCP 3.4.1**: an MCP server that lets an AI agent inspect Android screens, tap, swipe, capture screenshots, and run repeatable UI sessions.
- **Android emulator / ADB**: the existing GitHub Actions Android emulator remains the device provider. We do not boot a second nested Android emulator.
- **Shared GitHub Action**: `.github/actions/setup-mobile-agent` restores the pinned package from a branch-independent Actions cache.
- **Unity test bridge**: development builds can expose player health/position, enemy health/defeat, ammo/reload state, and deterministic move/look/fire/reload commands over a loopback-only TCP socket. ADB reverse makes it reachable from the CI host. UI automation remains complementary rather than a substitute for gameplay-state assertions.

## One-line workflow integration

In any Linux GitHub Actions workflow in this repository:

```yaml
- name: Prepare Shouter mobile agent (opt-in)
  if: inputs.enable_mobile_agent == true
  uses: ./.github/actions/setup-mobile-agent
```

For workflows without a manual boolean input, use a repository variable or another workflow-specific condition and keep the step disabled unless mobile-agent testing is needed.

The action pins Appium MCP to 3.4.1, uses Node.js 24, and caches npm's package store with a key that contains neither a branch name nor a workflow name. A cache miss downloads the package; later jobs can restore it. GitHub shares caches with the current branch and its base/default branches, not arbitrary sibling branches. Therefore the action must be merged into the default branch before new sibling branches can inherit it and reuse the default-branch cache.

## Local AI-agent connection

The repository-root `.mcp.json` registers the same pinned Appium MCP agent-focused server. A compatible MCP client can start it with the configured command. The host needs Node.js 24, npm 10+, Android SDK platform-tools, and an attached emulator or USB-debugging-enabled Android device.

## Why Docker-Android is not booted by default

The current Android workflow already boots a KVM-backed Android emulator. Starting Docker-Android inside that job would add a second emulator layer, more boot time, memory pressure, and maintenance without providing a capability this project currently lacks. The Appium MCP layer is device-provider agnostic; a future self-hosted runner can attach Docker-Android or a remote device and keep the same agent interface.

## Security and cost

- No paid cloud-device service is enabled.
- No credentials or device secrets are stored in the repository.
- MCP preparation is opt-in.
- Keep MCP listeners local; never expose an unauthenticated remote-control endpoint to the public internet.
