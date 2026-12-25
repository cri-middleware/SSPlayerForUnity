# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Fixed
- **A seek from an event handler lands like any other.** Setting `FrameNo` in a handler, `OnAnimationFinished` for example, played the sound on the frame it landed on. The key is still reported to `OnAudio`, on the next update, and does not sound.
- **`SetAnimation()` without `Play()` starts Instance and Effect parts from the new animation's keys.** Where both animations keyed the part on the same frame, usually frame 0, the part kept the previous animation's section, loop count, direction and speed. A Timeline track with one clip after another, the Edit mode preview, and a UI state held under reduced motion showed it.
- **`OnAnimationLooped` comes before `OnAnimationFinished`** when one update crosses the last loop boundary and the end, as a long frame can. They came the other way round.
- **Images in a subfolder get the import settings for 2D animation.** Where the cell maps keep their images in a folder of their own, Unity imported them with its defaults: scaled to a power of two in a 3D project, and down to 2048 px in any, so the parts showed the wrong area. Images already imported keep their settings; delete their `.meta` files, or set them in the Inspector as [Generated Assets](docs/en/workflow/generated_assets.md) lists.
- **`SetSourceFrame()` on track 0's main source is a seek like `FrameNo`.** The sound on the frame it landed on played.
- **Part transforms are right straight after `SetAnimation()`.** Until the next update they read as the origin, so an object that follows a part jumped there for a frame.

## [7.0.0] - 2026-12-24

### Changed
- **Independently played Instance and Effect parts move only while the animation plays.** They kept running under `Pause()` and `Stop()`, and after the last loop had ended. Now they hold where they are; `Resume()` carries them on and `Play()` starts them over. A paused, stopped or finished character with Instance or Effect parts is no longer rebuilt every frame, unless **Sub Frame** is on.
- **The start frame's events wait until playback moves.** `Pause()` right after `Play()` still fired the start frame's user data, signals and audio, and so did `Stop()`. Now `Resume()` brings them once, on the first update after it, and after `Stop()` only the next `Play()` brings its own, so a character can wait on its first frame, or on the one given to `Play(startFrame)`, without a sound or an event. A game that relied on them arriving while paused receives them on `Resume()`. Seeks and `OnAnimationStarted` are as before.
- **The FlatBuffers C# runtime in `package/Runtime/FlatBuffers/` is 26.12.11, up from 25.12.19.** How a `.ssab` is read and drawn does not change.
- **A `.sspj` that uses the per-part Inheritance Settings no longer converts.** The error in the Console names the parts. SpriteStudio 6 deprecated these settings and the player does not follow them, so such data used to convert and then draw differently from SpriteStudio. SpriteStudio's "Convert Deprecated Features To Ver.6 Compatible." bakes them into keys; convert again after it.
- **A `.sspj` with a text part set as a mask no longer converts.** The error in the Console names the parts. The part used to draw nothing and mask nothing. Use a shape, 9-slice or Mask part as the mask instead.

### Fixed
- **An effect that changes only in independent playback carries on.** When `Crossfade()` moves to an animation that keys the same Effect part on the same frame, and only the independent playback setting differs, the effect continues from where it is. It used to start over.
- **An `OverwriteOnNextKeyframe` override set on the start frame is kept.** A color or cell override set after `Play()`, on a start frame that has a key, was handed back to the animation at once when the frame was drawn before playback had moved.

## [7.0.0-beta.2] - 2026-12-03

### Fixed
- **An asset assigned from a script in Edit mode is previewed.** Assigning `AnimeAsset` through the property loaded the asset, but `SpriteStudioPlayer` went on showing the previous asset's frame and `SpriteStudioGraphic` showed nothing, until something else redrew them. The Inspector was not affected.
- **Edit mode reports an animation the asset does not have.** The preview stayed as it was with nothing in the Console; it now logs the warning Play mode logs.

### Changed
- **A wrong animation name is answered with the right ones.** The warning now ends with the animations the asset has: `It has 'attack1', 'attack2', …`.
- **The Console follows a conversion.** Each `.sspj` logs `Converting <path> ...` as it starts, and each binary written logs `Wrote <path> (animations: …)`, the line `ssconverter-cli` prints, with the path as an asset path when it is in the project.

### Removed
- **A `.sspj` placed in `Assets/` is no longer converted on its own.** Keep the SpriteStudio project outside the Unity project and drop it on the SS Importer window. What was already converted from a `.sspj` in `Assets/` keeps its link, so Reconvert and Open SSPJ still work. Textures beside a `.sspj` no longer get the SpriteStudio import settings; those beside a `.ssab` still do. `SpriteStudioImporterWindow.RunConvertDirect` goes with it: `SpriteStudioImporter.ImportPaths` converts the same way.

## [7.0.0-beta.1] - 2026-11-18

### Added
- **Initial public release.** A Unity player for SpriteStudio animations (`.ssab`), driving the SpriteStudio-SDK Rust runtime (`libssruntime`) over csbindgen-generated FFI, with per-frame geometry built in Burst jobs.
- **Rendering**: world rendering (`SpriteStudioPlayer`, `MeshRenderer`) and uGUI rendering (`SpriteStudioGraphic`, Canvas), including Mask / RectMask2D support on Canvas. The graphic fits the animation's canvas into its `RectTransform` (`Fit` / `Align`) and gives uGUI layout the canvas's size. Universal (URP) and Built-in (BRP) render pipelines, in Gamma and Linear color space.
- **Feature coverage**: bone hierarchies, mesh & deform, particle effects, extended blending, and masks.
- **AddOn and custom shaders** (`SpriteStudioPlayer`): all 13 SpriteStudio AddOns (sepia, hsb, outline, blur, …) draw per part with no setup, and a **Shader Catalog** asset maps a part's shader id to a shader of your own.
- **Asset pipeline**: `.sspj` is converted to `.ssab` / `.ssqb` at import time by the bundled `libssconverter`, driven from a `ScriptedImporter`, and packaged as a `SpriteStudioAnimeAsset` (textures, materials, animation names, external references). Batch conversion with `ssconverter-cli` is supported for CI/CD.
- **Editor round trip**: the SS Importer window (**Window > SpriteStudio > Importer**) with folder batch import and Recent SSPJs; Open SSPJ and Reconvert from the asset's inspector and from the inspector of a player or graphic that plays it, with the `.ssab` ↔ `.sspj` binding shared through Git in `ProjectSettings/SpriteStudioSourceMap.json`; dragging an asset into the Hierarchy or Scene view places a player; in Edit mode, a static first-frame preview, **Play in Edit Mode** in the component's inspector (play, pause, scrub), and Timeline scrubbing.
- **Playback control**: play / pause / resume / stop, seek, section playback by frame or by label (`SetAnimationSectionByLabel`), reverse, ping-pong, speed, and frame rate, plus state queries (`IsPlaying`, `IsFinished`, `IsPlayingForward`, `FrameNo`) and what an asset holds (`AnimationNames`, `GetPartNames`, `GetLabelTable`, …). A setup that fails logs the runtime's own reason.
- **Motion blending**: a track stack on both components. Lay animations over the one `SetAnimation()` selects, weight or fade them, and `Crossfade()` from one animation into the next.
- **Events**: animation started / finished / looped, user data, signal, and audio, delivered as C# and Unity events; the keyed ones carry the authored frame number.
- **Built-in sound**: audio keys play their sounds with no code (**Play Audio**, **Audio Volume**, `StopAllSounds()`).
- **Timeline integration** via `ITimeControl` and a dedicated `SpriteStudioTrack`.
- **Per-part runtime overrides**: color, cell, and visibility, addressed by part name or index, with priority modes.
- **Runtime texture replacement**: `SetCellmapTexture()` swaps the texture bound for a cellmap on one player at runtime, for outfits and color variations without an asset per variant.
- **Flip & offset** (`SpriteStudioPlayer`): mirror or shift what the player draws without moving its `Transform`, so children and colliders stay put. Part tracking follows the mirrored pose.
- **Part tracking**: any GameObject can follow a specified part, with position, rotation and scale each switchable.
- **Part outlines and hit testing**: `TryGetPartQuad` reads the outline a part is drawn with, and `HitTestPart` the front-most part under a point, on both components.
- **UI integration** (`SpriteStudio.UI`): `SpriteStudioButton` and `SpriteStudioToggle` play a label section of the graphic's animation for each UI state (normal / hover / pressed / disabled / focused, and `selected_` while a toggle is on), with per-state clips and a reduced-motion switch; `SpriteStudioRaycastFilter` takes the pointer on the parts' outlines only. The inspector picks a clip's animation and label, and the filter's parts, from the asset.
- **Sub-frame interpolation** for smooth playback on high-refresh-rate displays and in slow motion.
- **Zero-allocation playback loop**: geometry is built in Burst jobs and uploaded via `SetVertexBufferData`, with no per-frame GC allocations. Players are evaluated in parallel on worker threads, and players of one `.ssab` share its parsed resource.
- **Distribution**: install from npm or a tarball, with native libraries for Windows, macOS, Linux, Android, iOS and WebGL.

### Known Limitations
- `LoadSsab` checks only the `"SSAB"` file identifier before handing the buffer to the native runtime; full structural verification is pending an upstream FlatBuffers fix (see [ROADMAP.md](./ROADMAP.md)).
- Constraints inherited from the shared runtime - `independent=true` parts under reverse playback and seeking, seeking not firing skipped events, no reverse audio, single-`.ssab` blending - are documented in [Shared Limitations](https://cri-middleware.github.io/SpriteStudio-Docs/sdk/limitations/).

[7.0.0]: https://github.com/cri-middleware/SSPlayerForUnity/releases/tag/v7.0.0
[7.0.0-beta.2]: https://github.com/cri-middleware/SSPlayerForUnity/releases/tag/v7.0.0-beta.2
[7.0.0-beta.1]: https://github.com/cri-middleware/SSPlayerForUnity/releases/tag/v7.0.0-beta.1
