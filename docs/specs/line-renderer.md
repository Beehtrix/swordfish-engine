# Line renderer visibility

`ILineRenderer` / `GLLineRenderer` draw world-space debug and preview lines.
Callers often hide a wireframe by setting `Line.Color = Vector4.Zero` without
disposing the handle, then restore color later. Hidden lines must have no effect
on the frame.

## Contract

A line contributes to a draw call only when `Line.ShouldDraw` is true:

- `Visible` is `true` (default), and
- `Color.W > 0`

Otherwise the line stays allocated in the renderer lists but is skipped when
building `MultiDrawArrays` offsets and counts. Toggling visibility or alpha does
not allocate or dispose the `Line` handle.

| State | Drawn | Writes color | Writes depth / stencil |
| --- | --- | --- | --- |
| `Visible = true`, `Color.W > 0` | Yes | Yes (blended) | No |
| `Visible = false` | No | No | No |
| `Color.W <= 0` (e.g. `Vector4.Zero`) | No | No | No |

## Depth and screen effects

Lines are blended overlays. While drawing them the renderer sets
`DepthMask(false)` and restores the previous mask afterward, for both depth-
tested and `alwaysOnTop` lines. Hidden or zero-alpha lines therefore cannot seed
SSAO, bloom, depth debug, or other passes that sample depth or leftover
geometry. Visible lines keep their current color, depth *test* (on for normal
lines, off for `alwaysOnTop`), and appearance.

## Shader guard

`assets/shaders/lines.glsl` discards fragments with `VertexColor.a <= 0.0` as a
second guard. CPU-side filtering is the primary hide path; the discard keeps
zero-alpha fragments from writing if a line is ever submitted anyway.

## Prefer `Visible` for new code

`Color = Vector4.Zero` remains a supported hide signal for existing callers
(`MeshOutline`, region/terminal previews, interaction ghosts, voxel gizmos).
New code should prefer `Line.Visible = false` so hide is not tied to blend
math.
