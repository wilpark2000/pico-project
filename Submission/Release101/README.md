# Body24 1.0.1 — PICO release

This release includes the PICO OS 6 three-layer launcher icon and easier-to-grab visible grips at the tops of both playzone height-adjustment lines.

- Version name: `1.0.1`
- Android version code: `2`
- APK: `Builds/Pico/Body24 1.0.1.apk`
- Repository: https://github.com/wilpark2000/pico-project
- Intended release tag: `v1.0.1`
- Build entry: `Body24.Editor.Release101Builder.Build`

## Layered icon

Ordered 1024 × 1024 artwork is in `Assets/Body24/Art/LauncherIcon`: `01_Background.png`, `02_OrbitSymbols.png`, `03_Logo.png`. The background is opaque; both upper layers contain genuine transparent pixels. `CompositePreview.png` is a flat review composite, not an extra layer. These were prepared from the accepted latest app icon with the built-in image generator and exported to a shared canvas.

PICO CLI 1.0.0 generated the three layer resources, three SDF maps, resource arrays and fallback icon through `pico-cli project icon create` targeting the existing Unity Gradle `:launcher` module. The generated resources are saved under `Assets/Body24/Pico/LauncherIconResources`. `PicoLayeredIconBuild` copies them into future native-PICO Gradle exports and adds the launcher metadata and fallback icon references. Quest exports are not patched.

See `ICON-VERIFICATION.md` and the saved input/output quality reports for the alpha checks and SDF coverage review. OS-level gaze/parallax behavior requires confirmation on a PICO OS 6 headset; APK resource verification alone does not establish that visual behavior.

## Height adjustment

`Left Height Grip` and `Right Height Grip` are saved scene objects at the top ends of the existing 0.12 m dotted lines. Each has an approximately 5.5 cm white capsule and mint pinch accent. The grip capture radius is 4 cm; the full line retains its previous 2 cm pinch tolerance. Releasing the pinch releases capture, and the playzone still moves one-third of the vertical drag distance. Child grip art can be edited in the scene.

## Validation

Both scenes were inspected in Edit Mode for grip placement, visible meshes, the expanded target, line capture, original drag ratio and recent UI references. Compilation passed with no console errors. APK build and manifest/resource/signature verification results are recorded with the delivered artifact. No Play Mode test or on-headset gesture/parallax test is implied.

The APK is excluded from Git, together with Unity build caches. Keep the old `v0.1.0-mvp` tag unchanged.
