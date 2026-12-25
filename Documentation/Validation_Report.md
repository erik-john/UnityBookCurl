# Preparation validation — Unity Book Curl Sample V1.0

## Completed in the preparation environment

| Check | Result |
|---|---|
| Fixed-spine numerical sweep | PASS — 63,714 sampled spine vertices remained exactly at their original positions across upper/lower corner targets, including outside-page targets. |
| Interior deformed points | PASS — 15,170 sampled vertices were finite, with nonnegative lift. |
| Flat rest and lifted-corner conditions | PASS. |
| Mesh index and winding calculation | PASS for both forward/right and backward/left page orientations, including reversed back-face indices. |
| Scene script GUID, scene build-list GUID, asset metadata | PASS — 23 unique asset/folder GUIDs and corresponding source files. |
| Page image integrity | PASS — twelve 768 × 984 RGB PNG textures, individually decoded and verified. |
| Package manifest, scene and project setting serialization | PASS — JSON/YAML structure and expected references checked. |
| C# lexical delimiter check | PASS — source structure checked; this is not a compiler test. |

The mathematical tests above independently reproduce the delivered analytic model. The included Unity menu **Book Curl → Validate Geometry** is intended to run the checks on the actual C# implementation in the editor.

## Outstanding local Unity verification

The Unity Editor and C# compiler were not available in the preparation environment. Consequently, the actual Unity import, C# compilation, shader compilation, runtime rendering, interaction with real pointer/touch events, frame rate, and build/deployment **have not been executed**. These require Unity 6.0 LTS or a compatible Unity editor installation. Run the editor validation and the manual checklist before treating the sample as an accepted application build.

No executable, APK, signed app, or claim of a verified Unity runtime build is included. This delivery is the Unity project source and assets.
