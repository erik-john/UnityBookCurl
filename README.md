# Unity Book Curl Sample — V1.0

A standalone Unity implementation of the approved interactive book preview. The paper is a genuinely subdivided 3D mesh, not a rigid rotating rectangle. Its binding edge is constrained at every vertex.

## Requirements

- Unity Hub and Unity **6.0 LTS (6000.0.80f1)**, which is the project editor version. Other compatible Unity 6.x versions can be tried using a copy of the project; an editor upgrade may regenerate settings.
- Built-in Render Pipeline; no Asset Store packages, paid libraries, internet APIs, or plugins required. The two manifest dependencies are Unity's built-in IMGUI and Physics modules.
- Use the legacy Input Manager (Old) or Both in **Edit → Project Settings → Player → Other Settings → Active Input Handling**. The supplied PlayerSettings select the old Input Manager. Restart the editor if you change this setting.
- Optional: Android Build Support (SDK, NDK, OpenJDK) from Unity Hub for Android builds, or iOS Build Support and a Mac/Xcode for iOS builds. The source is not a signed or precompiled mobile app.

Unity editor release: https://unity.com/releases/editor/whats-new/6000.0.80f1

## Run in the editor

1. Extract the ZIP. The selected folder must be `UnityBookCurlSample`, containing `Assets`, `Packages` and `ProjectSettings`.
2. Open Unity Hub → **Projects → Add → Add project from disk**, select that folder, and open it with the editor version above. Allow import to finish.
3. In the Project window, open `Assets/Scenes/BookCurlSample.unity`. Alternatively, use **Book Curl → Open Sample Scene**.
4. Press **Play**, then use the Game view. The controller creates the book and camera at runtime, so an empty-looking Scene view before Play is expected. Use a 16:10, 16:9 or Free Aspect Game view.
5. Drag a top or bottom outer corner horizontally toward the opposite page. Diagonal movement curls the paper. Releasing before crossing the completion threshold returns the page to the original spread; crossing it completes the page turn.
6. Use **Previous / Next** or the left/right arrow keys. Adjust the viewing angle from 0° (top-down) to 65°. **Show mesh** is off by default and can be enabled to inspect the underlying geometry.

If the sample scene was changed, **Book Curl → Rebuild Sample Scene** can recreate it; this replaces that scene, so save your modifications first. No additional setup is needed for the supplied sample.

## Build

Use **File → Build Profiles**, choose your installed target, confirm `BookCurlSample` is included in the scene list, and select **Build and Run**. This project packages source assets, not prebuilt executables or APKs. Platform signing and application settings are your own deployment configuration.

## Features

- Actual 3D sheet mesh (36 × 44 cells by default), with separate front/back UVs and opaque materials.
- Continuous analytic cylindrical deformation from pointer displacement.
- Fixed entire bound spine, including vertically outward and extreme diagonal drags.
- A flat resting spread; no pre-curled or detached page.
- Separate front/back page images and an underlying page revealed during each turn.
- Mouse and touch support, forward/backward turning, cancel/commit animation, first/last-page bounds.
- Orthographic camera viewing-angle slider and optional mesh-grid overlay. Grid is hidden by default and not baked into the page textures.
- Twelve original sample page textures, numbered 1–12.

## Structure

| Location | Purpose |
|---|---|
| `Assets/Scenes/BookCurlSample.unity` | Main scene; contains the controller component. |
| `Assets/Scripts/BookCurlController.cs` | Camera, runtime construction, input, state machine, sample controls. |
| `Assets/Scripts/BookPageMesh.cs` | Double-sided mesh, indexed triangles, UVs, normals, materials. |
| `Assets/Scripts/CurlGeometry.cs` | Pure C# geometry and fixed-spine invariant. |
| `Assets/Resources/BookCurlPaper.shader` | Built-in pipeline paper surface, lighting and optional mesh-grid overlay. |
| `Assets/Resources/Pages/` | Twelve replaceable sample page textures. |
| `Assets/Editor/BookCurlTools.cs` | Open/rebuild scene and geometry validation commands. |
| `Documentation/` | Geometry and QA notes. |

## Customize pages

Select **Book Curl Sample** in the Hierarchy while not in Play mode. In the Inspector, expand **Optional: replace sample pages** and assign an even-length list of ordered page textures. Assigning this array overrides the twelve default page images without any changes to code. If you want to replace the default resources directly, retain names `Page01.png` to `Page12.png` (or use the custom array for a different page count).

Recommended page texture aspect is width:height = 1:1.28 (e.g. 768 × 984 px). The page mesh uses the Inspector's `Page Height Ratio`. Change `Columns` and `Rows` for different mesh densities. Higher resolution may be more expensive on mobile, so profile the target device before increasing it.

## Validate

- In the Unity editor, use **Book Curl → Validate Geometry**. It checks the fixed spine, nonnegative/finite deformation, flat rest and lifted corner across a large sweep of extreme drag targets.
- Follow `Documentation/Manual_Test_Checklist.md` for visual and device tests.
- The geometry, project files and assets were independently checked during preparation; **the Unity Editor was not available here**, so C# compilation inside Unity, shader import, Play mode and platform builds have not been independently executed. See `Documentation/Validation_Report.md`.

This sample uses a deterministic geometric curl, not Unity Cloth, FEM, collision-based self-contact, or physically calibrated paper stiffness. It is a starting point for the future Unity application, with the approved interaction features kept separate from project-specific UI and data integration.
