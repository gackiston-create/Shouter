# Shared Blender Toolchain

Shouter has one central Blender setup action. A workflow does not download, extract, validate, or configure Blender itself. It asks for the shared action only when Blender is needed.

## Quick connection: one step

Add this step to the job that needs Blender:

```yaml
- name: Connect Blender
  id: blender
  uses: gackiston-create/Shouter/.github/actions/setup-blender@main
  with:
    blender-version: "5.2.5"
```

After that step, the workflow can call `blender` directly in later shell steps, or use the executable path exposed as `${{ steps.blender.outputs.blender-path }}`:

```yaml
- name: Run my Blender task
  run: blender --background --factory-startup --python tools/blender/my_task.py
```

That is the only Blender-specific setup a normal workflow needs. Do not copy installation commands or cache configuration into branch workflows.

## Central implementation

- Composite action: `.github/actions/setup-blender/action.yml`
- Optional job-level reusable workflow: `.github/workflows/blender-toolchain.yml`
- Default version: Blender 5.2.5
- Validation task: `tools/blender/smoke_test.py`
- Cache key: operating system + architecture + Blender version

The composite action installs the Linux runtime libraries, restores the shared cache, downloads Blender from the official Blender mirrors only when the cache is empty, verifies the official SHA-256 checksum, validates the executable and exposes its path to later steps.

For a workflow that is dedicated entirely to Blender work, the job-level reusable workflow remains available:

```yaml
jobs:
  blender-task:
    uses: gackiston-create/Shouter/.github/workflows/blender-toolchain.yml@main
    with:
      blender-version: "5.2.5"
      smoke-script: "tools/blender/smoke_test.py"
```

Use the composite action when Blender belongs inside an existing job. Use the reusable workflow when a whole job can be delegated to the central Blender task runner.

## Optional settings

- `blender-version`: pin a different Blender release when a project requires it.
- `install-system-dependencies: "false"`: skip the Linux package-install step when the runner image already contains the required libraries.

The shared action currently targets Linux runners, which matches Shouter's current automated Blender build and validation environment.

## Runner and cache behavior

GitHub-hosted runners are ephemeral. Blender is not permanently installed on every GitHub runner. Instead, the shared action restores a versioned cache when one is available and downloads the verified archive only on a cache miss.

Once the trusted workflow has saved the cache on the default `main` branch, other branches can restore that default-branch cache. Caches created only on sibling feature branches are not shared with one another. GitHub may evict old cache entries, so the action always retains a verified official-download fallback.

This means workflows share one setup definition and one reusable cache strategy; they do not have to repeat Blender installation logic. A truly persistent preinstalled runtime would require a maintained self-hosted runner.

## Security and integrity

- The setup action runs with the calling workflow's permissions; it does not request repository write permissions.
- Blender's official published SHA-256 checksum is checked before extraction.
- The Blender version is explicit and centrally managed.
- Branch workflows should call the action on `main` rather than duplicate its installation logic.
- Never put secrets, credentials, or private files in the Blender cache.
