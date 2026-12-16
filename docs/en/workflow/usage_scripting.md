# 📝 Script Control and Events

[← Back to documentation index](../index.md)

This page covers what a C# script does with `SpriteStudioPlayer` / `SpriteStudioGraphic` once playback runs: receiving events, as C# events or as `UnityEvent`s wired in the Inspector, following a part, testing a click against the parts, overriding parts, replacing textures, and driving a player from Timeline. Giving a component an asset, starting playback and controlling it are on [Playing from a Script](./script_playback.md).

The samples are members of a `MonoBehaviour` that holds the component in a field:

```csharp
using SpriteStudio.Runtime;
using UnityEngine;

public class RingoScript : MonoBehaviour
{
    [SerializeField] private SpriteStudioPlayer _player;

    // the samples on this page go here
}
```

They work as-is with the field declared as a `SpriteStudioGraphic`, except where a section says it is `SpriteStudioPlayer` only (Part Tracking, Timeline).

## Event Notifications

You can receive six types of events as the animation progresses. Both `C# events` and inspector-wireable `UnityEvent`s are provided.

| Event | C# event | UnityEvent field | Payload | Trigger timing |
|---|---|---|---|---|
| Playback started | `OnAnimationStarted` | `OnAnimationStartedEvent` | None | When playback starts after calling `Play()` |
| Playback finished | `OnAnimationFinished` | `OnAnimationFinishedEvent` | None | When every configured loop has played. Never under an infinite `LoopCount`, and not on `Stop()` |
| Loop | `OnAnimationLooped` | `OnAnimationLoopedEvent` | None | Each time a loop returns to the beginning. The final loop finishes instead |
| User data | `OnUserData` | `OnUserDataEvent` | `SpriteStudioUserData` | When a frame with a UserData key is reached |
| Signal | `OnSignal` | `OnSignalEvent` | `SpriteStudioSignal` | When a frame with a Signal command is reached |
| Audio | `OnAudio` | `OnAudioEvent` | `SpriteStudioAudio` | When a frame with an Audio event is reached |

> These correspond to the keys (UserData / Signal / Audio) set on the animation in SpriteStudio.

### The Start Frame's Events Wait until Playback Moves

`Pause()` right after `Play()` shows the start frame and waits on it. That frame's user data, signals and audio do not come meanwhile: they come once, on the first update after `Resume()`. After a `Stop()` right after `Play()` they do not come at all, and the next `Play()` brings its own start frame's. `OnAnimationStarted` does not wait: it fires at the `Play()` call.

To wait on a frame of your choice, use `Play(startFrame)`. A seek through `FrameNo` is no substitute: the next update brings the events of the frame it lands on, paused and stopped included.

### Registering Events from C#

```csharp
void OnEnable()
{
    _player.OnAnimationFinished += HandleFinished;
    _player.OnUserData += HandleUserData;
}

void OnDisable()
{
    _player.OnAnimationFinished -= HandleFinished;
    _player.OnUserData -= HandleUserData;
}

void HandleFinished()
{
    Debug.Log("Playback finished");
}

void HandleUserData(SpriteStudioUserData data)
{
    Debug.Log($"UserData: part={data.PartName}");
    if (data.HasInt)    Debug.Log($"  int = {data.IntValue}");
    if (data.HasString) Debug.Log($"  str = {data.StringValue}");
    if (data.HasPoint)  Debug.Log($"  point = {data.PointValue}");
    if (data.HasRect)   Debug.Log($"  rect = {data.RectValue}");
}
```

`UnityEvent`s (such as `OnAnimationFinishedEvent`) can be wired to methods on other components in the inspector.

### Structure of the Received Event Data

Every event carries `FrameNo`: the frame its key is **authored** on, which is not necessarily the
frame it was noticed on — one tick can step across several, and every key in between fires on it.
`Source` is the handle of the animation source that fired it; it matters only once animations are
stacked — see [Motion Blending](./motion_blending.md#events).

```csharp
// UserData: only the values that are set have their HasXxx set to true
struct SpriteStudioUserData
{
    string PartName; int PartIndex; int FrameNo; int Source;
    bool HasInt;    int    IntValue;
    bool HasString; string StringValue;
    bool HasRect;   Rect   RectValue;
    bool HasPoint;  Vector2 PointValue;
}

// Signal: parameters are typed (no boxing); read them via GetParam / TryGetParam (runtime only)
struct SpriteStudioSignal
{
    string PartName; int PartIndex; int FrameNo; int Source;
    bool Active; string CommandId;
    int ParamCount;                                    // number of command parameters
    SpriteStudioSignalParam GetParam(int index);       // 0 <= index < ParamCount
    bool TryGetParam(string id, out SpriteStudioSignalParam p);
}
// One parameter: read the accessor matching Type (Bool / Index / Integer / Floating / Text)
struct SpriteStudioSignalParam
{
    string Id; SpriteStudioSignalParamType Type;
    bool AsBool; int AsIndex; int AsInteger; float AsFloating; string AsText;
}

// Audio: identifies the target sound by SoundName
struct SpriteStudioAudio
{
    string PartName; int PartIndex; int FrameNo; int Source;
    uint SoundListNameHash; uint SoundNameHash;
    string SoundName; int LoopNum;
}
```

> [!IMPORTANT]
> **Lifetime of Signal parameters**: `GetParam` / `TryGetParam` return a view into a buffer owned and recycled by the player, which is how they avoid allocating and boxing. A `SpriteStudioSignal` and the `SpriteStudioSignalParam` values read from it are only valid until the next event poll on that player — usually the next frame. If you need a value after the callback returns (storing it in a field, reading it from a coroutine, queueing it), **copy the value itself** (`p.AsInteger`, `p.AsText`, …); keeping the `SpriteStudioSignal` around will report another signal's parameters later, with no error.

> [!NOTE]
> **About Audio events**: `Play Audio` is on by default, so the component already produces the sound itself through pooled `AudioSource` voices. `OnAudio` is an **observation** channel beside that — use it to react to a sound without taking it over, or turn `Play Audio` off and play it yourself, through audio middleware for instance. The `AudioClip` is already resolved and held in `SpriteStudioAnimeAsset.Sounds`; `SpriteStudioAnimeAsset.ResolveAudioClip(SoundListNameHash, SoundNameHash)` looks up the one an event names.
>
> A sound that has started **outlives the playback that triggered it**. `Pause()`, `Resume()`, `Stop()`, a `SetAnimation()` switch and the end of the animation all leave it running, and a key crossed again while its sound still plays starts another voice rather than cutting the first. Only disabling or destroying the component, setting `AnimeAsset` to `null`, or `StopAllSounds()` stops one. SpriteStudio has no infinite loop — `loop_num` is a play count — so every sound ends on its own. If one outlasts its animation, that is the animation data's business, not the component's.
>
> Sounds play for the keys the playhead crosses. A seek — setting `FrameNo` or `SetTrackFrame(0, …)`, playing or not — does not sound the keys on the frame it lands on, though their `OnAudio` events still fire; the start frame's keys do sound after `Play()`, [once playback moves](#the-start-frames-events-wait-until-playback-moves).

### Implementation Example: Continuous Animation Playback

An implementation example that automatically goes back to the idle animation, `wait1`, when the `attack1` animation finishes.

`LoopCount` belongs to the component, not to an animation: it is applied to whatever animation you set next. The default `-1` never finishes, so give the one-shot animation a finite count first and put `-1` back for the one that follows.

```csharp
void OnEnable()
{
    _player.OnAnimationFinished += HandleFinished;
}

void OnDisable()
{
    _player.OnAnimationFinished -= HandleFinished;
}

void PlayAttack()
{
    _player.LoopCount = 1;      // finite, so OnAnimationFinished can fire
    _player.SetAnimation("attack1");
    _player.Play();
}

void HandleFinished()
{
    // Return to the idle state when the attack finishes
    if (_player.CurrentAnimation == "attack1")
    {
        _player.LoopCount = -1; // LoopCount carries over: let wait1 loop
        _player.SetAnimation("wait1");
        _player.Play();
    }
}
```

> [!NOTE]
> `OnAnimationFinished` fires before the keys its tick crossed, and those keys still fire once the handler returns, read from the animation that finished: a switch made here neither loses the last keys nor reads them from the next animation. A handler that disables the player or its GameObject, destroys it with `DestroyImmediate`, or assigns it another `AnimeAsset` (null included) ends that tick's events there, and the rest are not delivered. `Destroy` waits for the end of the frame, so after it the rest still arrive.

### Implementation Example: Triggering Events Using UserData

An implementation example that receives UserData set in SpriteStudio (playing footsteps, triggering attack hit detection, etc.) and processes it on the game side.

```csharp
[SerializeField] private AudioSource _footsteps;

void HandleUserData(SpriteStudioUserData data)
{
    // Example: branch processing based on a string
    if (data.HasString && data.StringValue == "play_footstep")
    {
        _footsteps.Play();
    }
    else if (data.HasString && data.StringValue == "attack_hit")
    {
        // Example of passing damage amount, etc. as an integer value
        if (data.HasInt) SpawnHitbox(data.IntValue); // a method of your own
    }
}
```

## Part Tracking (Following a Specified Part)

A feature that makes a user-provided `Transform` (weapon, effect, hit detection, etc.) follow a specified part every frame. The player neither creates nor destroys GameObjects; it only drives the registered `Transform`s (constraint style), and you own the target's lifecycle.

> This feature is specific to `SpriteStudioPlayer` (world). It is not available on `SpriteStudioGraphic` (Canvas).

> [!NOTE]
> **Mesh (skinned) parts cannot be followed directly.** A bone-bound mesh part (a deforming part such as a hand or a face) has its vertices drawn by bone skinning, while the part's own transform stays at its setup node position — usually near the character root. So naming such a part in Part Name snaps the target near the root rather than onto the visible art.
>
> To follow the position of a mesh part, add a **NULL part (a bone-point / empty part)** at that spot in SpriteStudio and target that part's name instead. A bone (armature) or joint part works the same way.

Configure it by adding entries to the **Part Trackers** list of `SpriteStudioPlayer`.

| Setting | Description |
|---|---|
| **Part Name** | The name of the part to follow (the part name set in SpriteStudio). The inspector offers a dropdown populated from the asset's part names, with mesh (skinned) parts greyed out |
| **Target** | The `Transform` to make follow. It can be directly under the player or in a separate hierarchy |
| **Drive Position** | When ON (default), the target follows the part's position |
| **Drive Rotation** | When ON (default), the target turns with the part |
| **Drive Scale** | When ON, inherited scale is also reflected (the part's own localScale is excluded). OFF (default) leaves the target's scale untouched |
| **On Hide** | Behavior on frames where the part is hidden. `FollowAlways` (keep following; default) / `Deactivate` (deactivate the target) |

### Registering from a Script

Trackers can also be registered and removed at runtime instead of through the inspector. `hand_R` and `effect_root` stand for parts of your own animation; `GetPartNames()` lists the names.

```csharp
[SerializeField] private Transform _weapon;
[SerializeField] private Transform _effect;

void Start()
{
    // Register at runtime (position and rotation only, by default)
    _player.RegisterPartTracker("hand_R", _weapon);

    // Also reflect inherited scale, and deactivate the target on hidden frames
    _player.RegisterPartTracker("effect_root", _effect,
        driveScale: true, onHide: SpriteStudioPartTrackerHide.Deactivate);
}

void DropWeapon()
{
    // Remove (deletes every entry targeting that Transform)
    _player.UnregisterPartTracker(_weapon);
}
```

| Method | Description |
|---|---|
| `RegisterPartTracker(partName, target, driveScale, onHide, drivePosition, driveRotation)` | Adds a tracker and returns the created entry (the last four are optional; `drivePosition` / `driveRotation` default on, `driveScale` off) |
| `UnregisterPartTracker(target)` | Removes every entry targeting that `Transform` and returns the number removed |
| `TryGetPartHidden(partName, out bool hidden)` | Whether the part is hidden on the current frame. Returns `false` if the part is unknown |
| `TryGetPartSkinnedMesh(partName, out bool isSkinnedMesh)` | Whether the part is a bone-skinned mesh part, which a tracker cannot follow (see the note above). Returns `false` if the part is unknown |
| `TryGetPartTransform(partName, out Matrix4x4 matrix)` | The part's transform for the current frame (player-local, with `1 / PixelsPerUnit`, `FlipX` / `FlipY` and `Offset` already folded in) |

> When you only need the part's position at a single moment (a projectile spawn point, for example) rather than continuous following, calling `TryGetPartTransform()` directly is simpler than registering a tracker.

### What mirroring costs you

Once a part's pose is **mirrored**, part of it stops fitting into a `Transform`. This happens with `FlipX` / `FlipY`, and equally when a part or one of its ancestors carries a negative scale authored in SpriteStudio. It is not a workaround away — it is what a `Transform` can and cannot hold — so design around it.

**Position is always exact.** What suffers is orientation, and whether the target is mirrored at all.

- **Do not read `matrix.rotation` or `matrix.lossyScale` off what `TryGetPartTransform()` returns.** A `Quaternion` cannot represent a mirrored pose, so both are **undefined** there — the values are meaningless, not merely imprecise. Check the sign of `matrix.determinant` first. If you only want the position, column 3 is fine as it is.
- **Never assume that sign.** Whether a pose is mirrored is the *product* of any mirroring authored on the part or its ancestors and the player's `FlipX` / `FlipY`. Two mirrorings cancel, so a part that is already mirrored comes back with a **positive** determinant once you flip the player. Neither "no flip, so it is positive" nor "flipped, so it is negative" holds. Check every time.
- **A target with `Drive Scale` off (the default) never receives the mirroring**, because a mirror can only be expressed as a negative scale. The target itself stays unmirrored, and **`FlipX` additionally leaves its orientation 180 degrees away**; `FlipY` does not. The two axes differ because the decomposition into rotation plus negative scale puts the sign on the Y axis: expressing a horizontal mirror that way costs an extra 180-degree rotation, and that is what survives in the rotation.
- **Turning `Drive Scale` on delivers the mirroring, but a negative scale has side effects in Unity.** Colliders in particular **do not honour negative scale** (a PhysX limitation), so the artwork mirrors while the hitbox stays as it was, silently. Particles and 3D mesh children are affected too, through simulation space and face winding.

For hitboxes, the reliable options are to **keep the collider shape symmetric** — position alone is exact, so nothing else matters — or to **handle mirroring in your own game code**.

### Timing and Accuracy

Trackers are driven in **LateUpdate**, after the frame's mesh is finalized and before the render phase, so a `Renderer` attached to the target updates within the same frame.

The pose is written as a local TRS in the target's **parent space**, so how exactly it matches depends on where the target is placed.

- Placed as a **child** of the player, the part's transform is written as-is — an exact match. (Skew deforms the drawn vertices only; it is not carried in the part's coordinate frame, so it never reaches a follower.)
- Placed in a separate hierarchy (anywhere that is not a child of the player), **world position is always exact**. However, if the target's parent or the player has both rotation and non-uniform scale, **rotation and scale become approximate**.

> **A target in a separate hierarchy can lag by one frame.** The tracker writes using the player's transform as sampled at drive time, so it does not follow a move made to the player after that until the next frame. Driving happens early in LateUpdate (`DefaultExecutionOrder(-100)`), so take particular care when your own `LateUpdate` moves the player. A target placed as a child always follows, through hierarchy inheritance.

When `Drive Scale` is ON, only the **inherited** scale is reflected; the part's own localScale is divided out. The world player is 2D, so only X / Y are written and the target's Z scale is preserved.

### Notes

- **The player deactivates the target in the two cases below**, and activates it again once the condition clears — only a target it deactivated itself. A target you deactivate yourself, such as a weapon kept out of sight until it is picked up, stays inactive. A target you deactivate while the player already has it deactivated still comes back when the condition clears: nothing on the target tells the two apart.
    - The part name does not exist in the asset (all animations of one asset share its parts; always deactivated, regardless of the `On Hide` setting)
    - The part is hidden on this frame and `On Hide` is `Deactivate`

    Replacing a tracker's `target`, or removing the tracker with `UnregisterPartTracker`, activates the target it had deactivated again.
- Part names resolve against the parts of the asset the player itself plays. **Parts inside an Instance part (the child animation) cannot be specified** (the Instance part itself can).
- If several parts share a name, the first one found is used.
- Swapping `AnimeAsset` re-resolves part names automatically, so trackers do not need to be registered again.
- In edit mode, trackers follow the frame the preview draws: the static start frame, the Inspector's **Play in Edit Mode**, or a Timeline scrub. They move the target but never change its active state there.

## Part Outlines and Hit Testing

`TryGetPartQuad` reads the outline a part is drawn with, and `HitTestPart` the front-most part under a point. Both are on `SpriteStudioPlayer` and `SpriteStudioGraphic`. They read the frame the player last built and build nothing, so what they report is what is on screen. They answer in the space the component draws in: the GameObject's local space for `SpriteStudioPlayer` (Pixels Per Unit, flip and offset included), and the `RectTransform`'s local space for `SpriteStudioGraphic`.

| Member | Description |
|---|---|
| `TryGetPartQuad(string partName, out SpriteStudioPartQuad quad)` | The part's outline as four corners, `TopLeft` / `TopRight` / `BottomLeft` / `BottomRight`. They are the cell's own corners, wherever the pose put them. A part with a cell is its four drawn corners, skew and vertex deform included. A Mesh part is the axis-aligned box around its vertices. A Shape is its size around its pivot; a vertex deform that drags a corner outside that size is not followed. Returns `false` for a part that is hidden or draws nothing of its own (null, bone, instance and effect parts), and before the first frame is built. A part drawn at alpha 0 still has an outline. A part index works in place of the name |
| `HitTestPart(Vector2 point)` | The index of the front-most part whose outline holds `point`, or `-1` |
| `HitTestPart(Vector2 point, IReadOnlyList<string> parts)` | The same among the parts named. A name the asset does not have is skipped. A list of part indices works too |
| `SpriteStudioPartQuad.Contains(Vector2 point)` | Whether `point` lies inside the outline |

### Example: Which Part a Click Landed On

```csharp
using UnityEngine;
using UnityEngine.EventSystems;
using SpriteStudio.Runtime;

public class PartClick : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private SpriteStudioGraphic _graphic;

    public void OnPointerClick(PointerEventData e)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _graphic.rectTransform, e.position, e.pressEventCamera, out Vector2 local)) return;
        int part = _graphic.HitTestPart(local, new[] { "head", "body" });
        if (part >= 0) Debug.Log($"clicked {_graphic.GetPartNames()[part]}");
    }
}
```

Put the script on the `SpriteStudioGraphic`'s GameObject or on a parent of it: uGUI hands a click to the object under the pointer and then up through its parents. For `SpriteStudioPlayer`, turn a world position into the player's local space with `transform.InverseTransformPoint` first.

## Part Overrides (Part Color / Cell / Visibility)

Per-part runtime overrides let a script say "make this part this color / this cell / hidden **now**". An override wins over both the keyframe and any animation blending, so it does not have to fight the animation. Available on both `SpriteStudioPlayer` and `SpriteStudioGraphic`.

```csharp
void OverrideBody()
{
    // Tint a part red (multiply). Applies to normal (image) parts.
    _player.SetPartColorOverride("body", Color.red, SpriteStudioBlendOp.Mul);

    // Make a part draw a different cell (cellmap name is written without ".ssce").
    _player.SetPartCellOverride("body", "Ringo", "effect3");

    // Force-hide a part, cascading to its descendants.
    _player.SetPartVisibilityOverride("body", hide: true, cascade: true);
}

void RevertBody()
{
    _player.ClearPartColorOverride("body");
    _player.ClearAllPartOverrides();
}
```

| Method | Description |
|---|---|
| `GetPartNames()` | Part names in part-index order — what turns an event's `PartIndex` back into something a human reads, and what fills a part picker. An unnamed part holds its slot as `""` so the array stays index-aligned; `Length` is the part count |
| `FindPartIndex(name)` | Part index, or `-1` if the part is not in the asset |
| `SetPartColorOverride(part, color, blendOp, priority)` | Part Color override (single color). `blendOp` is a `SpriteStudioBlendOp`: `Mix`, `Mul`, `Add` or `Sub`. For a per-corner gradient use `SetPartColorOverrideCorners(part, SpriteStudioCornerColors, blendOp, priority)` (left-top, right-top, left-bottom, right-bottom) |
| `SetPartCellOverride(part, cellmapName, cellName, priority)` | Draw a different cell |
| `SetPartVisibilityOverride(part, hide, cascade)` | Force-hide (`hide: false` reverts to the animation) |
| `ClearPartColorOverride` / `ClearPartCellOverride` / `ClearPartVisibilityOverride` | Clear one override on one part |
| `ClearAllPartOverrides()` | Clear every override on the player |
| `GetCellmapNames()` / `GetCellNames(cellmap)` | Discover the cellmap / cell names you can pass to a cell override |

The `part` argument of every method takes either a **part name** or a **part index**, and the call returns `false` when the part is unknown or the runtime rejects it.

> **Using part indices**: A part index is stable within one asset (the same `.ssab`), so if you set overrides frequently, we recommend resolving the part name to a part index once with `FindPartIndex` and reusing that index.

### Priority mode

Part Color and cell overrides conflict with the animation, so they take a `SpriteStudioOverridePriority` (visibility does not — it is a plain force-hide flag, and any new animation clears it):

| Priority | Behavior |
|---|---|
| `OverwriteOnNextKeyframe` | The override applies until the animation data updates that attribute, and is cleared when a new animation is set up |
| `HoldUntilNextAnimation` (default) | The override wins for the current animation, and is cleared when a new animation is set up |
| `Permanent` | The override applies as long as the same animation data (`.ssab`) is loaded and the component stays enabled (it survives animation changes) |

### Notes

- **Color** applies to normal parts, **cell** to normal and mask parts; other part types silently ignore the override (the call still returns `true`).
- Colors are interpreted in the same 8-bit sRGB space as the authored Part Color, and alpha is pre-multiplied by the runtime — pass the color as authored, without converting it yourself.
- A cell override is resolved when you set it, so an unknown cellmap / cell name fails immediately (returns `false`).
- Overrides live on the runtime, which owns their lifecycle: a switch with `SetAnimation()` clears everything except `Permanent` ones (a track-0 crossfade clears nothing). Do not re-apply them on a schedule; choose the priority mode that expresses what you want.

## Dynamic Texture Replacement (Cellmap Overrides / Avatar Customization)

Replace the texture bound for a cellmap (external texture), **at runtime and for that player only**. This lets you implement color variations or costume / equipment changes (avatar customization) without authoring a separate asset per outfit. The asset and other players are untouched. Works on both `SpriteStudioPlayer` and `SpriteStudioGraphic`. This is a **separate** feature from the Part Overrides above (see the note on when to use which, below).

### Example: Changing an Outfit

```csharp
void WearSailorUniform()
{
    // The cellmap name is the SpriteStudio-defined name. Discover the replaceable names with
    // GetReplaceableTextureNames(); the inspector's "Cellmap Texture Overrides" list takes the same names as text.
    var sailorUniform = Resources.Load<Texture2D>("SailorUniform"); // replacement (should share the original's size / atlas layout)
    _player.SetCellmapTexture("Clothes 1", sailorUniform);
}

void RestoreOutfit()
{
    // Restore the original texture (pass null).
    _player.SetCellmapTexture("Clothes 1", null);
}
```

You do not need a separate asset per outfit: one animation drives an efficient avatar system where only the texture is swapped.

| Method | Description |
|---|---|
| `SetCellmapTexture(cellmapName, texture)` | Replace the texture for the named cellmap. Pass `null` to restore the original |
| `GetCellmapTexture(cellmapName)` | The current **replacement** value (`null` when none is set — it never returns the original texture) |
| `GetReplaceableTextureNames()` | The replaceable names (cellmap names + external-texture names). Read from the assigned asset; empty when none is assigned |

Replacements set in the inspector's **"Cellmap Texture Overrides"** (a name / texture pair) are saved into the scene and re-applied by name at runtime and across an asset swap.

> **When to use `SetCellmapTexture()` vs `SetPartCellOverride()`**: `SetCellmapTexture()` replaces a **whole cellmap (texture)** and affects every part that uses it at once (good for outfits / color variations). `SetPartCellOverride()` replaces the drawn cell (the artwork) for **a single part** (e.g. a facial expression). Use whichever matches your goal.

### Notes

- It is **per player**. The replacement is kept by name and re-resolves to the new resource's hashes across an asset swap. It **does not propagate into Instance (sub-animation) children** — a child is an independent player with its own textures, so set it on the child too if needed.
- The replacement texture should share the **original's size / atlas layout**. UVs (cell rects) stay in the original cellmap's pixel space, so a texture of a different resolution or layout samples a different region.
- The swap applies to **every draw that binds the texture, mask writers included**. If a `draw_as_mask` part uses that cellmap, the replacement's alpha changes the mask shape.
- The uGUI path (`SpriteStudioGraphic`) draws a single atlas only, so replacing a name that resolves to a non-first atlas will not show.

## Driving from Timeline

`SpriteStudioPlayer` can be driven from a Timeline in two ways (`SpriteStudioGraphic` cannot):

- **Sprite Studio Track** (Timeline's Add menu, under **SpriteStudio.Runtime**) — add a `SpriteStudioTrack`, bind the `SpriteStudioPlayer` to it, and place clips on it. Each clip's **Animation Name** names the animation it plays. The track does not blend, so Timeline does not let its clips overlap. A clip sets its animation up stopped, so in the gap after a clip the player holds that clip's last frame until a script calls `Play()`.
- **Control Track** — `SpriteStudioPlayer` implements `ITimeControl`, so a Control Track clip on its GameObject seeks the animation set in **Animation Name**.

A clip's time counts from the animation's first frame. The player keeps its own **Loop Count**, **Speed Scale** and **Frame Skipping** through the clips, so a player set to play once still plays once when a script plays it after the cutscene.

A clip seeks the player rather than advancing it, so under a clip no events fire, no sound plays and loops do not apply — see [Limitations](../limitations.md#timeline). The same seek works in edit mode: scrubbing the Timeline window moves the player.
