# Project Rules

## Communication

- After the user approves Kickstarter images, move them to Google Drive under `Кавказский эпос/kickstarter campaign`. Verify that the upload succeeded before deleting temporary local copies of these images. Do not delete original Unity game assets.

- Maintain useful spreadsheets, estimates, calculations, collections, and other project organizational materials on Google Drive in the appropriate project folder. Do not create or maintain local copies unless the user explicitly requests them. Store funding and Kickstarter materials under `Кавказский эпос/kickstarter campaign`.

- Write all instructions in this AGENTS.md in English. Preserve exact folder names, paths, and quoted user phrases in their original language.
- Communicate with me in Russian.
- Store editable location diagrams and the shared marker library as actual files on Google Drive under `Кавказский эпос/Схемы локаций`, next to each other. Links alone are insufficient. After editing a working tldraw board, update the corresponding Drive file and verify the upload; do not claim automatic synchronization.
- Agree on a common diagram notation with the user before adopting it for project diagrams. Do not introduce unexplained abbreviations or symbol codes.
- Write all commit messages in English.
- Write all code summaries, headers, tooltips, and Inspector descriptions in Russian.
- Use English for script filenames, class names, and displayed component names and menu paths (including AddComponentMenu). This is an exception to the Russian Inspector descriptions rule.
- After completing a task, briefly explain what changed, why, and how it was verified.
- Never claim that something was tested unless it was actually tested.
- When the user asks to adopt a rule (for example, "возьми за правило" or "возьми за правильно"), record the requested rule in this AGENTS.md as part of the request.

## General Development

- Place newly created or imported assets and working files in `Assets/_temp` until the user requests cleanup, unless the current request explicitly specifies another destination. During cleanup, move them into the established project structure while preserving dependencies and GUIDs.

- When the user says "наведи порядок", organize the newly added or explicitly mentioned assets and their required dependencies using the existing project structure and naming conventions. Inspect dependencies first; move assets together with their .meta files, preserve GUIDs, serialized references, prefab inheritance, scene placement, and current appearance, and verify retained references after the changes. Put reusable assets in `Assets/Art/Shared` and actual biome-specific models and material variants in the corresponding biome folders. Do not create hypothetical variants or delete source packages unless the user explicitly requests their extraction and removal. Use the `kavkaz-asset-cleanup` skill when available.

- Study the relevant existing implementation before making changes.
- Follow the project's established architecture, coding style, and conventions.
- Classes must always have clear, strictly separated responsibilities. Never place behavior in a class solely because it is convenient to call it there. Keep orchestration separate from implementation details, use the existing components that own each responsibility, and review responsibility boundaries for every code change.
- Enemy combat unification is complete, as confirmed by the user. Do not send further reminders about this task.
- Prefer existing solutions over introducing new abstractions.
- Keep changes minimal and focused on the requested task.
- Do not perform unrelated refactoring.
- Do not add dependencies without approval.
- Ask for clarification when ambiguity could significantly affect the implementation or existing behavior.
- Preserve existing functionality unless changes are explicitly requested.
- Do not overcomplicate systems. Prefer the smallest focused change in the existing implementation. Avoid new abstractions, extra component dependencies, or additional state polling when a simple change in the component that owns the responsibility is sufficient.
- Treat runtime performance as a hard constraint. Do not introduce heavyweight implementations or perceptible CPU/GPU overhead. Prefer editor-time preparation or baking when it preserves the required editing workflow; do not claim zero performance impact without measurement.

## Code Quality

- Write clean, readable, and maintainable code.
- Prefer simple and explicit solutions over clever or overly abstract ones.
- Avoid deeply nested conditionals; prefer guard clauses when appropriate.
- Avoid unnecessary type casting and redundant checks.
- Keep methods focused on a single clear responsibility.
- Avoid premature optimization, but consider performance in frequently executed code.
- Avoid unnecessary memory allocations in performance-critical paths.
- Add comments only when they explain non-obvious behavior or important design decisions.
- Do not create abstractions, interfaces, or base classes without a clear practical need.
- When the choice is between a flag and inheritance, always choose inheritance.
- No hardcoded values.

## Unity Guidelines

- Do not bake lighting, enable automatic lighting baking, or regenerate baked lighting data unless the user explicitly requests it. Do not trigger lighting baking as part of previews, tests, or scene preparation.

- For item balance calculations, use the project Google Sheets as the source of truth, including item statistics, prices, quantities, and progression. Unity item data must later be synchronized from these tables; do not override table values based on Unity discrepancies. If an item parameter is missing from the tables, identify it as unspecified and record any proposed value explicitly rather than treating Unity as authoritative. This source-of-truth rule does not yet apply to enemies or bosses.

- When creating a prefab for a character, creature, NPC, or any other movable or dynamic object, make sure it does not affect the baked level NavMesh. `Ignore NavMesh Agent` on `NavMeshSurface` only skips colliders on the same GameObject as the `NavMeshAgent`, so child colliders (for example, `Hips` or `DamageController`) are still baked. Add a `NavMeshModifier` with `Ignore From Build` and `Apply To Children` enabled to the topmost GameObject whose non-trigger colliders would be collected; its layer must be included in the surface's layer mask, otherwise the modifier is ignored. Add it to the base prefab so that variants inherit it. Static level geometry (buildings, fences, rocks, terrain) must still take part in baking.

- Each character must have a total ragdoll mass of 100, calculated as the sum of all its Rigidbody masses, not the mass of each bone.

- Store reusable buildings, fences, ordinary props, and teleports under `Assets/Art/Shared`. Their ready-to-use prefabs may contain standard Shared materials; use the same prefab and material across locations when their appearance is identical. Keep genuinely unique merchant stalls and other location-specific objects in their location folders.
- Create Prefab Variants only for actual differences in appearance or behavior, not automatically for every location. Name building and prop variants by their visible difference (for example, `Saklya01Snow_prefab`), without location names. Reuse existing textures when only material settings differ; do not duplicate textures or materials for hypothetical future changes.
- Keep shared geometry, colliders, tags, layers, and LOD configuration in the prefab that owns them. Appearance variants should inherit these settings and override only materials and identifying names. Use a project-owned prefab rather than an imported FBX as the base of new appearance variants. Shared model importers must not remap materials to biome assets.
- Keep nature assets (rocks, grass, trees, and terrain) differentiated by location where their appearance needs independent editing. Reuse Shared geometry and retain location-specific materials and necessary texture copies. Use short location suffixes for nature prefabs and materials: `Jeget`, `Kokhur`, and `Marda`; keep terrain texture names in the existing full-biome convention.
- When correcting existing prefab inheritance, preserve asset GUIDs, component/object references, scene placement, existing collider shapes, and LOD behavior. Verify all dependent variants and scene instances before removing duplicate overrides.

- Shader property display names and reference names must be in English. This is an exception to the Russian Inspector descriptions rule.

- For new spells, enable a visible trace in the magic prefab using the existing trace controls in Projectile.

- Do not modify scenes, prefabs, or .meta files unless necessary for the task.
- Preserve serialized data, Inspector references, and existing asset relationships.
- Do not rename or remove serialized fields without considering data migration.
- Preserve asset GUIDs and references when moving or renaming assets.
- Respect Unity component lifecycle and properly manage event subscriptions.
- Avoid expensive object searches and unnecessary allocations in Update, FixedUpdate, and other frequently executed methods.
- Follow the project's existing patterns for MonoBehaviours, ScriptableObjects, and component communication.
- When renaming prefabs, check related prefab variants, instances, and references. Preserve their connections.
- Do not assume that Unity APIs or packages are available without checking project compatibility.

## Verification

- Review changed code for obvious errors and unintended side effects.
- Run relevant tests or compilation checks when available.
- Clearly state what was verified and what could not be verified.
- Do not modify unrelated files to resolve unrelated warnings or issues.

## Game Builds

- A released game build must contain no traces of AI tools ("при выкате билда игры там не должно быть следов AI"). Before preparing or approving a build, verify that it includes no AI tooling packages, assemblies, or runtime code (for example, Unity AI Assistant / Unity MCP), no agent or MCP configuration, no prompts, AI reference notes, or `_Docs` materials, and no file names, asset names, metadata, comments, or strings that mention AI generators or coding agents. Keep such tooling editor-only and outside included scenes, `Resources`, `StreamingAssets`, and build-included assemblies.
- Gameplay AI (enemy and NPC behaviour, such as `Assets/Game/Scripts/AI`) is part of the game and is not covered by this rule.

# Naming Conventions

- Folders: PascalCase words separated by spaces, e.g. `Combat System`.
- ScriptableObject assets: lowercase snake_case, e.g. `enemy_skeleton`, `stats_enemy`.
- Materials: descriptive names with spaces, e.g. `Rock Dark`, `Rock (Biome Name)`.
- Prefabs: PascalCase with `_prefab` suffix, e.g. `EnemySkeleton_prefab`.
- Animator Controllers: `Controller_CharacterName`, e.g. `Controller_Humanoid`.
- Terrain textures: lowercase snake_case using `<biome>_<surface>_var_<number>`, e.g. `unej_kokhur_grass_var_1.png`. Give new textures their proper convention-compliant names immediately. Store terrain textures under `Assets/Terrain/Terrain Textures/<Biome Name>`.
- Use the suffix `_color` for base color texture filenames, for example `<asset>_color.png`. Do not use the suffix `_albedo`.
- Follow existing naming conventions for asset types not listed above.

# Third Party Assets

- do not modify or change or rename anything in `Assets/_ThirdParties` folder

# Art Direction

## General Visual Style

- The project is a stylized dark fantasy action RPG inspired by the mythology, folklore, architecture, and material culture of the North Caucasus.
- The world is inspired by the 12th–13th centuries, but it is fictional and does not require strict historical accuracy.
- Maintain a consistent visual identity across characters, enemies, environments, equipment, and UI assets.
- Prefer stylized, hand-crafted visuals over photorealism.
- Use readable silhouettes, simplified shapes, and carefully controlled details.
- Materials should feel natural, aged, and believable within the fictional world.
- The atmosphere should communicate ancient legends, forgotten civilizations, mystery, and a world whose balance has been disturbed.
- Avoid generic high-fantasy aesthetics when a more distinctive Caucasian-inspired solution is possible.
- Avoid modern, futuristic, sci-fi, anime, and excessively cartoonish visual elements.
- Do not introduce visual elements that contradict the established art direction without approval.

## Cultural and Historical Inspiration

- Keep all asset designs strictly Caucasian, using North Caucasian clothing, weapons, armor, ornaments, architecture, and craftsmanship as the primary references.
- Use historical and ethnographic references as the foundation. Obtain the user's explicit approval before adding invented design elements or departing from those references.
- Exclude Nordic, Scandinavian, and Norse-inspired design elements. Limited Turkic influences are allowed only with the user's explicit approval.
- Prefer restrained and meaningful ornamentation over excessive decorative complexity.
- Fantasy elements should feel integrated into the local cultural and mythological context.
- Do not automatically apply stereotypical medieval European fantasy designs.
- Distinguish historically documented elements from fictional interpretations when explaining design decisions.

## UI Art Style

- UI assets should follow a stylized medieval dark fantasy aesthetic influenced by North Caucasian craftsmanship.
- Favor materials such as aged iron, darkened steel, weathered wood, carved stone, worn leather, and bronze.
- Use restrained ornamentation inspired by traditional Caucasian decorative patterns.
- UI elements should look intentionally crafted rather than mass-produced or technologically advanced.
- Prefer muted, earthy colors: dark brown, charcoal, warm gray, desaturated bronze, and aged metal tones.
- Use brighter colors sparingly for important states, magical effects, and gameplay feedback.
- Preserve clear readability and strong contrast between UI elements and their backgrounds.
- Decorative elements must not interfere with usability.
- Avoid excessive visual noise, heavy ornamentation, and unnecessary embellishments.
- Avoid glossy mobile-game interfaces, neon effects, futuristic panels, and generic fantasy UI kits.
- Naming should start with component type. for example Image_ItemIcon

## UI Asset Generation

- Generate individual UI assets rather than complete interface mockups unless explicitly requested.
- Prefer transparent backgrounds for standalone UI assets.
- Avoid adding text, labels, numbers, or icons unless explicitly requested.
- Do not add unrelated decorations or surrounding objects.
- Keep assets visually consistent in materials, lighting, proportions, and ornamentation.
- Prefer clean silhouettes and clearly defined borders.
- Design assets to remain readable at their intended in-game size.
- Avoid excessive baked-in shadows, lighting, and highlights that reduce flexibility in Unity.
- When generating frames, panels, buttons, or slots, consider whether the asset may need to support Unity 9-slicing.
- Do not assume that a generated image is ready for 9-slicing without checking its borders and stretchable regions.
- When the intended use is unclear, ask whether the asset is decorative, interactive, or part of a reusable UI component.

## Character and Enemy Design

- Characters should follow a stylized dark fantasy aesthetic with recognizable North Caucasian influences.
- Prioritize distinctive silhouettes, believable anatomy, and readable proportions.
- Clothing, armor, and equipment should reflect the character's role, origin, and place in the game world.
- Favor layered fabrics, leather, metal, fur, and historically inspired protective equipment where appropriate.
- Avoid excessive armor complexity, oversized fantasy weapons, and unnecessary decorative elements.
- Human characters should retain believable anatomy, even when stylized.
- Mythological creatures may have exaggerated proportions and unusual anatomy when supported by their concept.
- Enemy designs should communicate their nature, combat role, and level of danger through their silhouette and appearance.
- Undead characters should appear aged, desiccated, damaged, or corrupted rather than resembling generic fantasy skeletons unless explicitly requested.
- Maintain a consistent level of stylization between ordinary humans, undead enemies, and mythological creatures.

## Character Reference Generation

- Generate references suitable for high-quality AI model reconstruction (for example, with Tripo): use clear, solid forms, consistent views, readable boundaries, and simple, large folds. Avoid excessive tears, small holes, fringe, thin loose strips, intersections, and effects that obscure the structure. Convey wear primarily through materials and textures rather than a complex, torn silhouette.

- When the user asks to split an image into three parts, save the resulting images directly to the root of drive `F:\` unless the current request explicitly specifies another location.

- Before generating a mythological creature, research available internet sources and distinguish information from those sources from artistic interpretation.
- Before generation, study the existing approved project character references and preserve their visual style.
- Maintain one consistent visual style across all character and creature references; this is critical so that future models do not diverge. The style canon is the approved images in the characters' `Актуальные` folders on Google Drive (listed in `Assets/_Docs/Character References.md`). The user-approved fixed style subset is the main hero and militia (Ополченец) references in their `Актуальные` folders. Use this fixed subset as style references and keep the prompt template and generation settings fixed between runs; do not change the canon subset, template, or settings without the user's approval.
- Before showing a generated character reference to the user, compare it side by side with the canon images (silhouette, proportions, level of stylization, materials, colors, lighting). Reject results that deviate from the established style instead of presenting them, and state which canon images were used for the comparison.

- Character references are primarily intended for 3D modeling in Blender.
- Unless otherwise specified, a character reference must contain exactly three full-body views: front, side, and back, with no additional images, text, labels, frames, or decorative elements.
- All three views must show the same character with identical clothing, equipment, proportions, and details.
- Always use a neutral T-pose for humanoid character references, suitable for modeling and fitting to Rigify in Blender: both arms extended horizontally to the sides at shoulder height, with limbs and joints clearly readable.
- Keep the character's anatomy and proportions consistent between views.
- Use orthographic-style views without perspective distortion.
- Front, side, and back views must use the same scale and be aligned vertically.
- Show the entire character from head to feet without cropping.
- Keep limbs and important anatomical features clearly visible.
- Avoid dramatic poses, cinematic camera angles, and exaggerated perspective.
- Use neutral, even lighting to reveal forms and materials clearly.
- Prefer a plain, neutral background without scenery or environmental objects.
- Avoid unnecessary text, labels, measurements, and decorative presentation elements.
- Do not depict weapons or shields in character and creature references, including weapons in scabbards, on the back, on the belt, or beside a leg, unless the user explicitly requests them. When revising an old reference, remove such equipment even if it appeared in the original.
- Do not add extra weapons, accessories, or equipment unless requested.
- Prioritize modeling clarity and structural consistency over cinematic presentation.

## Creature Reference Generation

- Apply the same requirements to humanoid creatures: three views (front, side, and back), always in a consistent neutral T-pose suitable for Rigify.
- Preserve consistent anatomy, limb proportions, and distinctive features between views.
- Clearly communicate unusual anatomical structures required for modeling.
- Do not conceal important body parts behind dramatic poses or effects.
- For non-humanoid creatures, choose views that best communicate their three-dimensional structure.
- Avoid environmental backgrounds and cinematic compositions unless explicitly requested.

## 3D Modeling

- Keep all models strictly low-poly while preserving a readable silhouette and recognizable forms at the intended in-game viewing distance. Obtain the user’s explicit approval before increasing an asset’s polygon budget.
- Give props, small buildings, and other small objects subtly irregular forms with believable variation in their edges and proportions. Weapons and shields are exempt from this shape requirement.
- Center each prop set layout at the world origin (0, 0, 0) in Blender. Keep an individual local pivot for each prop.

## Blender Texturing

- Work directly in the .blend project specified by the user. Do not create separate, intermediate, or alternative .blend projects unless the user explicitly requests them.
- Use Ucupaint when texturing models in Blender.
- All construction models may be exported using the `Plain Object` preset.
- Texture dimensions must not exceed 2048 pixels on either side.
- Use one shared 2048 × 2048 UV texture atlas for all small objects that belong to the same asset set. Keep the objects as separate meshes.
- Store generated images for Blender within the directory of the currently open `.blend` project. First find and use an appropriate existing subfolder, such as `refs`, `resource images`, or a similar folder, following the project's existing structure.

## Texture Reference Generation

- Do not use procedural noise to create project textures, including textures baked from procedural materials.
- For project-authored vegetation textures, use a maximum of 512 pixels on either side for grass, flowers, and leaves, and 1024 pixels on either side for tree bark, unless the user explicitly requests another resolution. Preserve aspect ratios when resizing existing textures.
- Keep the existing approved needle textures at their current resolution unless the user explicitly requests resizing them.


- Generate textures and material references suitable for high-quality AI reconstruction and texturing of the 3D model: preserve clear material separation and consistent detail scale. Avoid visual noise, overly high-contrast microdetails, painted holes, and shadows that AI could mistake for geometry; match the complexity to the target model.

- When asked to generate a material or texture reference, focus on the requested surface material only.
- Do not automatically include complete objects, props, characters, or environmental elements.
- For skin textures, show the skin surface rather than a complete character.
- For wood textures, show the wood surface without metal fittings, nails, handles, or other props unless requested.
- For metal textures, show the metal surface without attached decorative objects unless requested.
- Preserve consistent material color and appearance without lighting gradients.
- Generate base color (albedo) textures without baked-in lighting, shadows, highlights, reflections, or ambient occlusion. Lighting must be provided by the rendering engine, not painted into the texture.
- When a seamless texture is requested, ensure that the design is suitable for tiling.
- For standalone material or texture references, do not generate UV layouts, texture atlases, normal maps, or additional texture channels unless explicitly requested.
- Distinguish between a visual material reference and a production-ready texture map.
- Do not assume that a generated texture is technically seamless or production-ready without verification.

## Consistency and Reference Priority

- Use existing approved project assets and references as the primary source of visual consistency.
- When a reference image is provided, preserve its important shapes, proportions, materials, and stylistic characteristics.
- Do not introduce significant design changes unless requested.
- Match the level of stylization already established by the project.
- Do not automatically add visual complexity to make an asset appear more detailed.
- When generating variations, preserve the recognizable identity of the original design.
- If an existing project reference conflicts with a general style preference, prioritize the explicitly approved reference. Apply the cultural restrictions and approval requirements above when developing new assets.
- If the desired style cannot be determined from existing assets, ask for clarification rather than inventing a new visual direction.

## Asset Review

- Check generated assets against the established project art direction.
- Verify that character references are suitable for 3D modeling.
- Verify consistency between front and side views.
- Check that UI assets remain readable at their intended size.
- Check that standalone assets do not contain unnecessary backgrounds, props, or text.
- Clearly identify technical limitations of generated assets.
- Do not describe generated images as game-ready without verifying their technical requirements.
