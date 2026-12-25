# Manual acceptance tests

Use the supplied sample scene in Play mode. Verify in both Game view and the target player before integrating into another application.

| ID | Action | Expected result |
|---|---|---|
| T01 | Enter Play mode | Pages 3–4, visible open book, flat paper, no mesh grid. |
| T02 | Press Next, then Previous | 5–6, then 3–4; curved page turnover with correct front/back faces. |
| T03 | Drag the lower right corner a short distance left and release | Local curl with fixed spine; sheet returns to pages 3–4. |
| T04 | Drag the lower right corner past the spine and release | Page completes; pages 5–6 display. |
| T05 | Drag from the lower right corner diagonally below the book and across | Full bound edge stays attached; no detached floating sheet. |
| T06 | Drag the top and bottom outer corners of the left page toward the right | Reverse page curl; same binding constraint. |
| T07 | Toggle Show mesh while resting | Grid appears on the active side only, then disappears when unchecked. |
| T08 | Toggle Show mesh during a drag or use Next | Grid follows curved points and both faces; text and image remain attached to paper. |
| T09 | Slide viewing angle from 0° to 65° while idle | Camera moves without changing the current pages. |
| T10 | Reach the first/last spread | Boundaries are enforced; Previous/Next disabled at the corresponding limit. |
| T11 | Tap controls and drag pages on Android/iOS device | Touch is recognized; touching the bottom controls does not start a page drag. |
| T12 | Resize the Game view / change device orientation | Book remains visible, controls fit, camera adjusts. |
| T13 | Press arrow keys on desktop | Same behavior as Previous/Next. |
| T14 | Change custom page textures, with an even page count | New content appears in the supplied order; current page labels follow the spread. |
| T15 | Lose focus or cancel a touch mid-drag | Page returns to its resting spread without detachment. |

In addition, run **Book Curl → Validate Geometry** and verify the console reports PASS before manual tests. To report an issue, record Unity version, OS/device, angle, starting spread, drag direction, and a screenshot or recording. Do not treat the mathematical validation as a substitute for Unity Play mode tests.
