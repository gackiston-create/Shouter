# Shouter Mobile Agent Toolchain

This folder documents the shared, opt-in mobile automation toolchain.

- **Appium MCP 3.4.1** gives a compatible AI agent screen inspection, taps, swipes, screenshots, and repeatable Android UI sessions.
- The existing Android emulator / ADB is the device provider; a second nested emulator is not started by default.
- The shared composite action `.github/actions/setup-mobile-agent` restores the pinned npm package from a branch-independent cache.
- Authoritative Unity combat-state telemetry and deterministic controls are a separate test-bridge milestone; UI automation alone is not proof of combat correctness.

## One-line workflow integration

```yaml
- name: Prepare Shouter mobile agent (opt-in)
  if: inputs.enable_mobile_agent == true
  uses: ./.github/actions/setup-mobile-agent
```

The action uses Node.js 24 and pins Appium MCP 3.4.1. Its cache key contains no branch or workflow name. GitHub caches are reusable from the current branch and its base/default branches; merging this action into the default branch allows future branches to inherit and restore the default-branch cache.

## Local MCP client

The repository-root `.mcp.json` registers the agent-focused profile. A compatible MCP client can start it automatically. The host needs Node.js 24, npm 10+, Android SDK platform-tools, and an attached emulator or USB-debugging-enabled Android device.

## Device provider decision

The Android build workflow already boots a KVM-backed emulator. Docker-Android is not launched in parallel because a nested second emulator would waste boot time and memory. Appium MCP is provider-agnostic, so a self-hosted runner can later attach Docker-Android or a remote device without changing the agent layer.

No paid cloud-device service or repository credentials are required. Keep any MCP listener local and do not expose an unauthenticated remote-control endpoint.
