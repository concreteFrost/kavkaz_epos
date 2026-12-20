---
name: kavkaz-asset-cleanup
description: Organize newly added or explicitly selected Unity assets and their dependencies in the Кавказский эпос project, including requests such as "наведи порядок". Use for Shared/biome placement, naming cleanup, and explicitly requested third-party package extraction.
---

# Organize Kavkaz Epos Assets

Use this workflow for asset organization in the `kavkaz_epos` Unity project. Read the applicable `AGENTS.md` files for current project policy and naming conventions; keep those files authoritative. Communicate with the user in Russian.

## Establish the scope

Identify the newly added or explicitly mentioned assets from the request, directory contents, and Git status. An asset cleanup request does not authorize reorganizing the entire repository. Preserve pre-existing user changes and do not create a commit unless requested.

Inspect the existing folder structure and relevant implementations before choosing destinations. Ask only when ambiguity would materially change asset ownership, appearance, inheritance, or what can be deleted. Proceed with routine naming and placement decisions under the existing rules.

## Trace dependencies before moving

Build an original GUID-to-path inventory and determine dependencies and reverse references for the selected assets. Include prefab variants, imported-model material remaps, scenes, textures, shaders, shader subgraphs, custom-function HLSL, and scripts where relevant. Shader Graph can store references as escaped JSON or plain custom-function GUID strings; searching only YAML `guid:` fields is insufficient. Check code and configuration for literal asset paths as well.

Prefer available Unity AssetDatabase capabilities for dependency inspection and moves. If working directly on files, move each asset with its `.meta`, preserve the original GUID, and account for editor auto-refresh so an intermediate state cannot generate a replacement `.meta`. Do not copy a script into a new location while leaving a duplicate class in the project.

Before the first mutation, persist a temporary technical manifest outside `Assets` with source/destination paths, original GUIDs, content hashes, intended text edits, and any explicitly authorized deletions. Validate destinations and expected edit targets before starting. Save progress so interrupted work can be inspected and resumed without repeating already completed moves.

## Choose ownership and destinations

Follow the existing type-based layout under `Assets/Art/Shared` and `Assets/Art/Biomes/<Biome>` rather than creating parallel structures.

- Reusable buildings, props, statues, and their shared models, prefabs, materials, textures, and relevant references belong in Shared.
- Nature assets retain independent biome appearance editing as required by `AGENTS.md`. Keep actual biome materials and necessary texture copies in their biome folders; reuse common geometry where appropriate.
- River geometry belongs to its biome's `Models/Water`; river material variants belong to that biome's `Materials/Water`.
- The common waterfall prefab and common art dependencies belong in Shared; actual biome variants and their materials belong in the corresponding biome. Runtime scripts belong in the existing script hierarchy according to their responsibility.
- Project shaders and shared runtime systems retain their established owning folders. Do not move a dependency merely because it is reachable from the selected asset.

Preserve existing appearance and material settings. Retain current base materials when adopting imported ruins; create biome versions only when actual appearance differences are requested or already exist. Avoid speculative materials, texture copies, and prefab variants.

Shared model importers must not point to biome materials. If a common prefab currently depends on biome materials, establish Shared base materials with equivalent settings and retain the biome assignments through explicit overrides on the existing biome variant. Preserve object/component IDs, colliders, LOD behavior, and scene placement. Do not rebuild or unpack unrelated prefab hierarchies as part of folder cleanup.

Apply project naming conventions to the assets being organized. Update identifying serialized names when appropriate without changing geometry or importer subasset identifiers. Retain GUIDs when renaming files.

## Extract packages only when requested

The general `_ThirdParties` protection remains in effect. A request to extract and remove a specific package authorizes work on that package only; it does not authorize modifying other packages.

For an authorized extraction, retain the requested usable assets and their full dependency closure, plus any package assets referenced elsewhere in the project. Do not equate "unused in current scenes" with disposable when the user wants the reusable kit. Preserve required license and attribution files.

Remove demo scenes, demo terrains, and other unnecessary package content only after verifying that no retained project asset depends on it. Keep unrelated third-party dependencies in their owning packages. Before recursive deletion, resolve the absolute target and verify that it is exactly the authorized package directory within the project. Verify successful relocation before deleting the remainder.

## Verify and report

Compare the result against the original manifest: original GUIDs still identify the relocated assets, unchanged payloads match their hashes, intended edits are limited, and no duplicate GUIDs were introduced. Verify affected inbound and outbound references, all dependent prefab variants and scene instances, material assignments, and literal paths. Resolve variant override targets to real source component IDs. Confirm that retained assets do not reference any discarded GUIDs.

When Unity verification is available, check import/compilation results and inspect affected prefabs and scenes without triggering lighting baking or saving unrelated changes. File-level validation does not prove a successful Unity import, visual equivalence, or Play Mode behavior. State precisely which checks actually ran and what remains unverified.

Finish with a short Russian explanation of what moved, why the ownership is appropriate, any package content removed, and how references were verified. Report pre-existing issues separately without fixing unrelated files.
