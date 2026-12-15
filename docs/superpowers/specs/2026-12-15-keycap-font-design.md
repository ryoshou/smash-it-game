# Keycap letters in the UI font — design

Date: 2026-12-15 · Approved by the owner 2026-12-15.

## Intent

The owner finds the keycap letters ugly. They are raised 3D legends built by `tools/blender/props/keycap.py` in
Blender's built-in font (thin, plain). Use the UI's chunky font, Lilita One, so the keys match the UI.

## Goals

- Every keycap legend (1u "A", "S", "D"; 2u "Shift"; Enter "Enter") is built from
  `Assets/_Game/Art/Fonts/LilitaOne-Regular.ttf`. The space bar stays blank.
- Single letters a little bigger than today (the chunky font can fill more of the face); word legends still fit
  inside the dished face.

## Non-goals / anti-goals

- No change to key shape, size, colours (legend colours stay as they are — owner did not ask to darken them), which
  letter each key carries, or physics. Keycap colliders are boxes sized in `PropPrefabBuilder`, independent of the
  mesh, so the frozen keycap feel is untouched.
- No new font file or licence: Lilita One is already shipped with a row in `docs/asset-licenses.md` (extend its
  "used for" note).
- Failure: a legend running past the face's rim, or the build silently falling back to Blender's font.

## Approaches

- **Lilita One as the legend font in the Blender builder (chosen, owner approved).** One file changes; the keys stay
  real raised legends.
- Text decals or a Unity TextMesh on each key: rejected — the letters are part of the model today, and a second
  render path per key costs draw calls on 300 levels for no gain.
- Another font: rejected — the owner offered the UI font first, and it needs no new licence.

## Left to the builder

Exact legend sizes, checked by snapshot (a Home Office level with 1u keys and one with Shift/Enter keys).

## As built (2026-12-15)

Lilita One via `keycap.font()` (fails if the file is missing). Single letters at 0.5 × TALL (was 0.42), words at
0.46 × TALL (was 0.2: "Shift"/"Enter" were unreadable from the slingshot; now over half the face's width, inside it).
Colours unchanged. Snapshots: `keys-l1.png`, `keys-wide2.png` in the session scratchpad.
