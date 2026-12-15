# 📜 Playing from a Script

[← Back to documentation index](../index.md)

A `SpriteStudioPlayer` or `SpriteStudioGraphic` whose **Anime Asset** and **Animation Name** are set in the Inspector plays on its own in Play mode, since **Auto Play** is on by default. A script decides what plays and when: it gives the component an asset, chooses the animation, and holds, resumes or stops it.

Both components share the API on this page, so the code works on either, except where a section says it is `SpriteStudioPlayer` only. The namespace is `SpriteStudio.Runtime`, in an assembly of the same name, which a script in an assembly of your own (`.asmdef`) references.

## Loading and Playing

```csharp
using System.Collections;
using SpriteStudio.Runtime;
using UnityEngine;

public class RingoController : MonoBehaviour
{
    [SerializeField] private SpriteStudioPlayer _player;
    [SerializeField] private SpriteStudioAnimeAsset _ringo;

    void Start()
    {
        _player.AnimeAsset = _ringo;
        _player.SetAnimation("walk");
        _player.Play();
    }
}
```

The samples after this one go in `RingoController` too.

- **The asset.** Drag the imported asset (`Ringo.ssab`, the one with the SpriteStudio icon) from the Project window onto the field in the Inspector. It is an ordinary asset, so it also loads with `Resources.Load<SpriteStudioAnimeAsset>(path)` from a `Resources` folder, from an AssetBundle or through Addressables: see [Generated Assets and AssetBundle](./generated_assets.md) for what comes along with it.
- **The animation name.** `AnimationNames` lists the animations in the asset, the same list **Animation Name** offers.
- **`SetAnimation()`, then `Play()`.** `SetAnimation()` sets the animation up and **waits on its first frame**; `Play()` starts it. Selecting the animation that is already set up does nothing at all — the playhead, the playback state, the section and the loop count stay as they are — so a state machine can call `SetAnimation(state.clip)` every frame. To restart it, call `Play()`.
- **Looping.** It loops until it is stopped, since `LoopCount` is `-1` by default. Set `LoopCount = 1` before `Play()` to play it once.
- **Another asset.** What the runtime held for the old asset does not carry over: [part overrides](./usage_scripting.md#part-overrides-part-color--cell--visibility), the [tracks](./motion_blending.md) laid over the animation, and the [section](#example-seek-and-section-playback) it was limited to. A script that does not select an animation in the same frame gets **Animation Name** started on the next frame, as an enable does.

Your playback settings hold across a switch of animation: `SpeedScale`, `FrameSkipEnabled`, a frame-rate override and `PlaybackDirection` / `PlaybackStyle` all describe the playback rather than the clip, so the runtime keeps them, and the component puts `LoopCount` back because that one is per-transition. What does reset is the playhead — it waits on the first frame — and the playback section, whose frame numbers mean nothing against a different animation.

## Inspector Names and Properties

Each Inspector item below is a property, and setting it at runtime reaches the runtime at once. The items can also be keyed in an AnimationClip or a Timeline Animation Track — **Flip X**, **Offset**, **Speed Scale** and so on — and the player takes each keyed value up after the evaluation, as a `SpriteRenderer` takes a keyed **Flip X**.

| Inspector | Property | Type | Description |
|---|---|---|---|
| **Anime Asset** | `AnimeAsset` | `SpriteStudioAnimeAsset` | The asset to play (swappable, as above) |
| **Animation Name** | `CurrentAnimation` | `string` | The animation set up (read-only: switch it with `SetAnimation()`) |
| — | `AnimationNames` | `string[]` | The names of the asset's animations (read-only; empty when no asset is assigned) |
| **Auto Play** | `AutoPlay` | `bool` | Play at startup and each time the component is enabled again |
| **Loop Count** | `LoopCount` | `int` | Loop count (`-1` or `0` = infinite / `n` = n times) |
| **Speed Scale** | `SpeedScale` | `float` | Playback speed multiplier. Read back from the runtime, which clamps `0` and negatives to a **stop** (reverse is `PlaybackDirection`'s job), so `-1` reads back as `0` |
| **Frame Skipping** | `FrameSkipEnabled` | `bool` | Real-time tracking (see [Advanced Settings](./tips.md)) |
| **Sub-Frame Interpolation** | `SubFrameEnabled` | `bool` | Sub-frame interpolation |

**Play Audio** and **Audio Volume** are set in the Inspector only. The frame rate and the playback direction and style are set from a script only, and the scene does not save them: see [Reverse and Ping-Pong](#example-reverse-and-ping-pong).

`SpriteStudioPlayer` (world) only:

| Inspector | Property | Type | Description |
|---|---|---|---|
| **Flip X** | `FlipX` | `bool` | Mirror the drawn animation horizontally, in the manner of `SpriteRenderer.flipX` |
| **Flip Y** | `FlipY` | `bool` | Mirror it vertically |
| **Offset** | `Offset` | `Vector2` | Shift it by this many Unity units of the GameObject's space (applied after `PixelsPerUnit`; the Transform's scale applies) |
| Mesh Renderer's **Sorting Layer** | `SortingLayerName` | `string` | The draw order's sorting layer |
| Mesh Renderer's **Order in Layer** | `SortingOrder` | `int` | The order within it |
| — | `PixelsPerUnit` | `float` | SpriteStudio pixels per Unity unit (see [Advanced Settings](./tips.md)) |

Flip X, Flip Y and Offset change only what the player draws — the `Transform` is untouched, so the GameObject's children and
colliders stay where they are. That is the point: negating `transform.localScale.x` to mirror a character
drags its weapon mount, hitboxes and particle systems along with it, while `FlipX` does not.

```csharp
// Face the way we are walking without disturbing anything parented to us
// (_velocity being the character's own).
_player.FlipX = _velocity.x < 0f;
```

[Part trackers](./usage_scripting.md#part-tracking-following-a-specified-part), which make a `Transform` follow a part, follow the mirrored pose, so an object pinned to a part stays pinned across a flip.
A mirror is not a rotation, though, so the mirroring itself reaches the tracked object only when its
`driveScale` is on (it arrives as a negative scale); position is exact either way, but orientation comes
with caveats — see ["What mirroring costs you"](./usage_scripting.md#what-mirroring-costs-you).

`SpriteStudioGraphic` (uGUI) does not have these; its size and placement come from the `RectTransform`, **Fit** and **Align**.

## Adding the Component from a Script

A component a script adds takes the same calls:

```csharp
SpriteStudioPlayer SpawnRingo()
{
    var player = new GameObject("Ringo").AddComponent<SpriteStudioPlayer>();
    player.AnimeAsset = _ringo;
    player.SetAnimation("walk");
    player.Play();
    return player;
}
```

- **`SetAnimation()` is required.** A component a script adds has no **Animation Name**, so **Auto Play** has nothing to start, and `Play()` on its own plays nothing even though `IsPlaying` turns `true`.
- `SpriteStudioPlayer` brings its `MeshFilter` and `MeshRenderer` with it.

A `SpriteStudioGraphic` goes under a Canvas, on a GameObject with a `RectTransform`:

```csharp
SpriteStudioGraphic SpawnRingoOnCanvas(Canvas canvas)
{
    var go = new GameObject("Ringo", typeof(RectTransform));
    go.transform.SetParent(canvas.transform, false);
    var graphic = go.AddComponent<SpriteStudioGraphic>();
    graphic.AnimeAsset = _ringo;
    graphic.SetAnimation("walk");
    graphic.SetNativeSize(); // size the rect to the animation's canvas
    graphic.Play();
    return graphic;
}
```

## Playback Control API

| Member | Kind | Description |
|---|---|---|
| `SetAnimation(string animName)` | Method | Select an animation and set it up (does not start playback). Returns `true` on success |
| `Play()` | Method | Start playing the set-up animation from the start of its section (the end of it when `PlaybackDirection` is `Backward`) |
| `Play(float startFrame)` | Method | Start playing the set-up animation from the specified frame |
| `Pause()` | Method | Hold playback on the current frame. Idempotent, and ignored while nothing is playing |
| `Resume()` | Method | Lift a `Pause()`, carrying on from the same frame. Idempotent. `Play()` rewinds to the beginning, so it cannot be used to resume |
| `Stop()` | Method | Stop playback. The playhead **stays where it stands** — nothing rewinds, so the frame it stopped on keeps drawing. `Play()` is what returns to the start |
| `StopAllSounds()` | Method | Stop every sound the built-in playback has started. Nothing else stops one (see the note under [Event Notifications](./usage_scripting.md#event-notifications)) |
| `IsPlaying` | `bool` (read) | Whether a playback session is active (`true` even while paused) |
| `IsPausing` | `bool` (read) | Whether currently paused |
| `IsFinished` | `bool` (read) | Whether every configured loop has played. A **state**, not a pulse — it latches on completion and holds until the next `Play()` or a switch to another animation, so it can be waited on ([Doing Something When It Ends](#doing-something-when-it-ends)). Never true under an infinite `LoopCount`, and **not raised by `Stop()`** — a commanded stop is not a completion, which is what separates it from `!IsPlaying` |
| `JustLooped` | `bool` (read) | Whether the last update crossed a loop boundary. A **pulse**, true only in the frame that crossed it; `OnAnimationLooped` delivers the same without polling |
| `IsPlayingForward` | `bool` (read) | Which way the playhead is **actually** travelling. `PlaybackDirection` is only the configured heading: on a `PlaybackStyle.PingPong` return leg this reads `false` while `PlaybackDirection` is still `Forward`. **Gate audio on it** — SpriteStudio has no reverse audio, so a key crossed on a backward leg is not meant to sound |
| `FrameNo` | `float` | Current frame. Use `set` to seek to an arbitrary frame (fractional allowed) |
| `TotalFrames` | `int` (read) | Frames in the range being played, both ends inclusive — the section when `SetAnimationSection` set one (`0` when not loaded) |
| `FrameRate` | `int` | Playback frame rate (fps). Use `set` to change at runtime. `0` or less is not a value but a **clearing of the override**: the rate falls back to the one the clip was authored at. The getter always reports the effective rate, so writing `0` and reading it back returns the clip's own fps (e.g. `60`) |
| `PlaybackDirection` | `enum` | The configured heading (`Forward` / `Backward`) |
| `PlaybackStyle` | `enum` | What the playhead does at the far end (`Normal` / `PingPong`) |
| `SetAnimationSection(int start, int end)` | Method | Limit the playback range by frame, both ends included. An end outside the animation (`-1`, say) is the animation's edge on that side. Returns `false`, changing neither the section nor the playhead, when both ends are inside the animation and the end is before the start; the first refusal of a pair logs a warning |
| `SetAnimationSectionByLabel(string startLabel, string endLabel, int startOffset = 0, int endOffset = 0)` | Method | `SetAnimationSection` with the ends named by labels of the current animation: from `startLabel`'s frame plus `startOffset` to `endLabel`'s frame plus `endOffset`, as an Instance part's start and end labels are. `_start` and `_end` name the animation's own first and last frame. Returns `false`, changing neither the section nor the playhead, when the animation has no such label or the frames it lands on are a section `SetAnimationSection` refuses; the first failure logs a warning |
| `GetLabelTable(string animationName = null)` | Method | The labels of an animation (the current one when omitted) in frame order, with its own first and last frame (`StartFrame` / `EndFrame`). `null` when the asset has no such animation, or, with the name omitted, before one is set up. Each entry of `Labels` has a `Name` and a `Frame`; `TryGetFrame(label, out frame)` looks one up. Read out of the asset on every call |

The players advance and build their meshes early in **LateUpdate** (`DefaultExecutionOrder(-100)`), after every `Update`, the Timeline and the Animator have run. A call made from your `Update` — `SetAnimation`, `Play`, a seek through `FrameNo` — is therefore drawn in the same frame, as a change to an Animator is; one made from your own `LateUpdate` is drawn in the next.

### Example: Pause and Resume

```csharp
_player.Pause();    // hold on the current frame
_player.Resume();   // carry on from it

// One-tap transport for a play/pause button:
if (_player.IsPausing) _player.Resume();
else if (_player.IsPlaying) _player.Pause();
else _player.Play();   // stopped — Play() starts over from the section start
```

Instance and Effect parts set to play independently move only while the animation plays. `Pause()`, `Stop()` and the end of the last loop hold them where they are; `Resume()` carries them on, and `Play()` starts them over.

### Example: Seek and Section Playback

```csharp
_player.SetAnimation("run");
_player.SetAnimationSection(10, 30); // only frames 10-30; the playhead moves to frame 10
_player.Play();
_player.FrameNo = 20f;               // seek anywhere inside the section

// _player.SetAnimationSectionByLabel("loop_start", "loop_end"); // or name the ends by labels
```

### Example: Reverse and Ping-Pong

```csharp
_player.SetAnimation("walk");
_player.PlaybackDirection = SpriteStudioPlaybackDirection.Backward;
_player.PlaybackStyle = SpriteStudioPlaybackStyle.PingPong;
_player.Play();
```

> `PlaybackDirection` / `PlaybackStyle` survive a `SetAnimation()`. They have no inspector default, so a component starts Forward / Normal until a script says otherwise. They live in the runtime, not in a serialized field: disabling the component (or setting `AnimeAsset` to `null`) discards them, and a component enabled again starts Forward / Normal, so set them again after it is enabled. A `FrameRate` override is discarded the same way. What a switch does reset is the heading inside a round trip: a new animation always starts on the outward leg. `SetPlaybackDirection(direction, style)` sets both in one call.

> Disabling the component (or setting `AnimeAsset` to `null`) discards the runtime and everything it holds: besides these, the part overrides (`Permanent` ones too), the track stack, the section, the pause and the playhead. It also stops drawing, on both components. Only the **Cellmap Texture Overrides** stay, being serialized.

## Doing Something When It Ends

To act once an animation has played, such as going back to idle or removing a one-shot effect, wait in a coroutine until `IsFinished` is `true`:

```csharp
IEnumerator AttackThenWait()
{
    _player.LoopCount = 1;
    _player.SetAnimation("attack1");
    _player.Play();
    yield return new WaitUntil(() => _player.IsFinished);
    _player.LoopCount = -1;
    _player.SetAnimation("wait1");
    _player.Play();
}
```

Start it with `StartCoroutine(AttackThenWait())`. A one-shot effect removes itself the same way:

```csharp
IEnumerator PlayOnceAndDestroy(SpriteStudioPlayer effect)
{
    effect.LoopCount = 1;
    effect.Play();
    yield return new WaitUntil(() => effect.IsFinished);
    Destroy(effect.gameObject);
}
```

- `IsFinished` turns `true` only after the last loop. Under the default `LoopCount` of `-1` it never does, and the wait never ends, so set a count first. `Stop()` does not set it either.
- The loop count stays when the animation changes: set it back to `-1` for an animation that should loop.
- To act every time an animation ends rather than once, subscribe to `OnAnimationFinished` instead, as in [Continuous Animation Playback](./usage_scripting.md#implementation-example-continuous-animation-playback).

## Next

- To act when an animation ends, loops or reaches a key on its timeline: [Event Notifications](./usage_scripting.md#event-notifications).
- To play several animations at once, or cross-fade from one to the next: [Motion Blending](./motion_blending.md).
