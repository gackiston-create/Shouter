# Shared Blender Toolchain

Shouter uses one repository-owned Blender toolchain definition instead of copying installation logic into every branch.

## Canonical source

- Reusable workflow: `.github/workflows/blender-toolchain.yml`
- Default version: Blender 5.2.5
- Validation task: `tools/blender/smoke_test.py`
- Cache key: operating system + architecture + Blender version

After this infrastructure branch is merged into `main`, any branch can call the shared workflow:

```yaml
jobs:
  blender-task:
    uses: gackiston-create/Shouter/.github/workflows/blender-toolchain.yml@main
    with:
      blender-version: "5.2.5"
      smoke-script: "tools/blender/smoke_test.py"
```

The calling branch supplies its own Blender Python task. The reusable workflow owns the runtime setup, verified download, cache, execution, and artifact upload.

## Important runner behavior

GitHub-hosted runners are ephemeral. A cache can avoid downloading and extracting Blender again when a matching cache is available, but cache availability is not a permanent installation guarantee. For a truly persistent preinstalled runtime, Shouter would need a maintained self-hosted runner.

GitHub cache entries are branch-scoped. Once the trusted workflow runs on the default `main` branch and saves the Blender cache, other branches can restore that default-branch cache. Caches created only on sibling feature branches are not shared with one another. GitHub may evict old cache entries, so the workflow always retains a verified download fallback.

## Security and integrity

- The workflow has read-only repository contents permission.
- Blender's official published SHA-256 checksum is checked before extraction.
- The Blender version is explicit and can be upgraded centrally.
- Branch workflows should call the canonical workflow rather than duplicate its installation steps.
- Never put secrets, credentials, or private files in the Blender cache.
