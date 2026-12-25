# Page-curl geometry and integration

## Coordinate system

Every leaf is a rectangular mesh. Its normalized local coordinates are `(u,v)` where `u=0` is the binding, `u=1` is the outside edge, and `v` runs from the top to the bottom. The default height ratio is 1.28. A side multiplier (+1 for the right leaf, -1 for the left leaf) mirrors world-space X. World Y is the curl lift and world Z runs vertically across the paper.

The mesh has `(columns+1) × (rows+1)` vertices on each side. Identical positions are paired with reversed triangle winding and independent UV orientation for front and back faces. At 36 × 44 cells this is 3,330 vertices including both faces and 6,336 rendered triangles across the two submeshes.

## Deformation model

1. The pointer's screen coordinates are projected onto the book plane. Starting on an outer part of the leaf selects the nearest top or bottom corner and turn direction.
2. Longitudinal drag is clamped within the paper. The vector from the dragged corner toward its rest location determines a fold normal and curve radius.
3. In the stationary region, vertices are unchanged. In the curved region, positions follow a cylindrical bend. Beyond the bend, the flipped section follows a reflected tangent, representing the other face of the sheet.
4. The fold threshold is clamped to at least the maximum projection of the entire binding edge. The model also explicitly preserves each vertex at `u=0`, preventing page detachment.
5. Vertex positions, normals and bounds are updated on the deformable mesh. The original UV coordinates follow those vertices rather than sliding on the paper. The reverse face becomes visible through back-face culling when the sheet curls.
6. A short eased animation completes the turn or returns to the original flat position. The spread index and visible static leaves update atomically at the end.

## Integration seam

- Keep `CurlGeometry.cs` as the math-only layer. It uses no Unity types and can be separately tested.
- `BookPageMesh` is the vertex/UV/material layer. Replace the appearance shader or the static body without altering the geometry constraint.
- `BookCurlController` is the self-contained interaction layer. Public `TurnNext()`, `TurnPrevious()`, `SetViewingAngle(float)`, `SetMeshVisible(bool)`, `CurrentLeftPage`, `CurrentRightPage`, and `IsTurning` can be used from a future UI or app controller.
- Page content is supplied through the optional `customPages` array or the default Resources textures. For production, this can be adapted to PDF/image rendering, chapter navigation or streamed assets.
- The current controls use legacy IMGUI for a dependency-light sample. A production version can replace this with Unity UI Toolkit or uGUI while retaining the same geometry and page-turn controller.

## Boundaries and next engineering steps

The analytic model intentionally enforces a stationary spine and nonnegative lift. It does not simulate gravity, cloth/paper stiffness, collision/self-contact between leaves, a hard cover that closes, or a variable page stack thickness. A purely outward vertical gesture from a corner is clamped to prevent detachment; crosswise motion is the supported page-turn gesture. The source currently uses the Built-in Render Pipeline shader, not URP/HDRP.

When porting to production, profile normal recalculation and rendering on the intended mobile device, validate pointer scaling against multi-touch and system gestures, and determine whether the geometric crease is sufficient or a more advanced paper solver is required.
