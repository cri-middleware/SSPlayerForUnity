# 📜 スクリプトから再生する

[← ドキュメント目次へ戻る](../index.md)

インスペクターで **Anime Asset** と **Animation Name** を設定した `SpriteStudioPlayer` / `SpriteStudioGraphic` は、**Auto Play** が既定でオンなので、Play モードに入ると自動で再生されます。何をいつ再生するかをスクリプトで決めるときは、コンポーネントにアセットを渡し、アニメーションを選び、一時停止・再開・停止します。

本ページの API は両コンポーネント共通なので、`SpriteStudioPlayer` 専用と記した箇所を除き、コードはどちらでもそのまま使えます。名前空間は `SpriteStudio.Runtime` で、同じ名前のアセンブリに入っています。独自のアセンブリ（`.asmdef`）のスクリプトからは、このアセンブリを参照します。

## 読み込んで再生する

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

以降のサンプルも `RingoController` の中に書きます。

- **アセット。** インポートしたアセット（SpriteStudio のアイコンが付いた `Ringo.ssab`）を Project ウィンドウからインスペクターのフィールドへドラッグします。普通のアセットなので、`Resources` フォルダからの `Resources.Load<SpriteStudioAnimeAsset>(path)`、AssetBundle、Addressables でも読み込めます。一緒に付いてくるものは [生成アセットの構成と AssetBundle](./generated_assets.md) を参照してください。
- **アニメーション名。** `AnimationNames` がアセットに入っているアニメーションを返します。**Animation Name** に並ぶものと同じです。
- **`SetAnimation()` のあとに `Play()`。** `SetAnimation()` はアニメーションをセットアップして**先頭フレームで待機**し、`Play()` で再生が始まります。すでにセットアップ済みのアニメーションを指定した場合は何も起こりません。再生ヘッド・再生状態・再生区間・ループ回数はそのままなので、ステートマシンから毎フレーム `SetAnimation(state.clip)` を呼んでも問題ありません。最初からやり直すには `Play()` を呼びます。
- **ループ。** `LoopCount` の既定値は `-1` なので、止めるまでループします。1 回だけ再生するには、`Play()` の前に `LoopCount = 1` を設定します。
- **別のアセット。** 古いアセットについてランタイムが保持していたもの（[パーツオーバーライド](./usage_scripting.md#パーツオーバーライドパーツカラー--セル--表示指定)、アニメーションに重ねた[トラック](./motion_blending.md)、絞り込んだ[区間](#例-シークと区間再生)）は引き継がれません。同じフレームでスクリプトがアニメーションを選ばなければ、次のフレームで、再度有効にしたときと同じように **Animation Name** を開始します。

設定した再生パラメータはアニメーションの切り替えを跨いで保持されます。`SpeedScale` / `FrameSkipEnabled` / フレームレート上書き / `PlaybackDirection`・`PlaybackStyle` はいずれもクリップではなく再生そのものを記述するものなのでランタイムが保持し、`LoopCount` は遷移ごとの指定なのでコンポーネントが再適用します。リセットされるのは再生ヘッド（先頭フレームで待機）と再生区間で、区間のフレーム番号は別のアニメーションに対して意味を持たないためです。

## インスペクターの名前とプロパティ

下のインスペクター項目はどれもプロパティで、実行時に変更するとランタイムへ即時反映されます。これらの項目（**Flip X**・**Offset**・**Speed Scale** など）は AnimationClip や Timeline の Animation Track でキーを打つこともでき、`SpriteRenderer` のキーを打った **Flip X** と同じく、評価のたびにプレイヤーへ反映されます。

| インスペクター | プロパティ | 型 | 説明 |
|---|---|---|---|
| **Anime Asset** | `AnimeAsset` | `SpriteStudioAnimeAsset` | 再生対象アセット（差し替え可。上を参照） |
| **Animation Name** | `CurrentAnimation` | `string` | セットアップ済みのアニメーション名（読み取り専用。切り替えは `SetAnimation()` で行います） |
| — | `AnimationNames` | `string[]` | アセットに含まれるアニメーションの名前（読み取り専用。アセット未設定のときは空） |
| **Auto Play** | `AutoPlay` | `bool` | 起動時と再有効化時の自動再生 |
| **Loop Count** | `LoopCount` | `int` | ループ回数（`-1` または `0` = 無限 / `n` = n 回） |
| **Speed Scale** | `SpeedScale` | `float` | 再生速度倍率。ランタイムの実値を読み返す。`0` と負値は**停止**にクランプされる（逆再生は `PlaybackDirection` の役目）ため、`-1` を設定すると `0` が返る |
| **Frame Skipping** | `FrameSkipEnabled` | `bool` | 実時間追従（[高度な設定](./tips.md) 参照） |
| **Sub-Frame Interpolation** | `SubFrameEnabled` | `bool` | サブフレーム補間 |

**Play Audio** と **Audio Volume** はインスペクターでだけ設定します。フレームレートと再生の方向・スタイルはスクリプトでだけ設定でき、シーンには保存されません。[逆再生・ピンポン](#例-逆再生ピンポン) を参照してください。

`SpriteStudioPlayer`（ワールド）のみ:

| インスペクター | プロパティ | 型 | 説明 |
|---|---|---|---|
| **Flip X** | `FlipX` | `bool` | 描画を左右反転（`SpriteRenderer.flipX` と同じ考え方） |
| **Flip Y** | `FlipY` | `bool` | 描画を上下反転 |
| **Offset** | `Offset` | `Vector2` | 描画を GameObject の空間の Unity 単位でずらす（`PixelsPerUnit` の後に適用。Transform のスケールが掛かる） |
| Mesh Renderer の **Sorting Layer** | `SortingLayerName` | `string` | 描画順のソーティングレイヤー |
| Mesh Renderer の **Order in Layer** | `SortingOrder` | `int` | その中での順番 |
| — | `PixelsPerUnit` | `float` | 1 Unity 単位あたりの SpriteStudio のピクセル数（[高度な設定](./tips.md) 参照） |

Flip X・Flip Y・Offset が変えるのはそのプレイヤーが描くものだけで、`Transform` には触れません。つまり GameObject の子オブジェクトやコライダーはその場に留まります。これが要点で、キャラクタを反転させるために
`transform.localScale.x` を負にすると武器の取り付け位置・当たり判定・パーティクルまで一緒に反転してしまいますが、`FlipX` ではそうなりません。

```csharp
// ぶら下がっているものを乱さずに、進行方向を向く
// （_velocity はキャラクタ自身の速度）
_player.FlipX = _velocity.x < 0f;
```

[パーツトラッカー](./usage_scripting.md#パーツトラッキング指定パーツへの追従)（`Transform` をパーツに追従させる機能）は反転後の姿勢に追従するので、パーツに固定したオブジェクトは反転しても外れません。ただし鏡像は回転ではないため、反転そのものが対象に伝わるのは対象の `driveScale` が
ON のとき（負のスケールとして届きます）だけです。位置はどちらの場合も正確ですが、向きには制約があります（[「反転が絡むときの制約」](./usage_scripting.md#反転が絡むときの制約)を参照）。

`SpriteStudioGraphic`（uGUI）にはこれらはありません。大きさと位置は `RectTransform` と **Fit**・**Align** で決まります。

## スクリプトでコンポーネントを追加する

スクリプトで追加したコンポーネントも、同じ呼び出しで再生します。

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

- **`SetAnimation()` が要ります。** スクリプトで追加したコンポーネントには **Animation Name** が無いので、**Auto Play** は何も始めません。`Play()` だけを呼ぶと、`IsPlaying` は `true` になりますが何も再生されません。
- `SpriteStudioPlayer` を追加すると、`MeshFilter` と `MeshRenderer` も付きます。

`SpriteStudioGraphic` は、`RectTransform` を持つ GameObject に付けて Canvas の下に置きます。

```csharp
SpriteStudioGraphic SpawnRingoOnCanvas(Canvas canvas)
{
    var go = new GameObject("Ringo", typeof(RectTransform));
    go.transform.SetParent(canvas.transform, false);
    var graphic = go.AddComponent<SpriteStudioGraphic>();
    graphic.AnimeAsset = _ringo;
    graphic.SetAnimation("walk");
    graphic.SetNativeSize(); // 矩形をアニメーションのキャンバスの大きさにする
    graphic.Play();
    return graphic;
}
```

## 再生制御 API

| メンバー | 種別 | 説明 |
|---|---|---|
| `SetAnimation(string animName)` | メソッド | アニメーションを選んでセットアップ（再生は開始しない）。成功で `true` |
| `Play()` | メソッド | セットアップ済みアニメを区間の先頭（`PlaybackDirection` が `Backward` のときは末尾）から再生開始 |
| `Play(float startFrame)` | メソッド | セットアップ済みアニメを指定フレームから再生開始 |
| `Pause()` | メソッド | 現在フレームを保持して再生を止める。冪等で、再生していないときは無視される |
| `Resume()` | メソッド | `Pause()` を解除し、同じフレームから再開する。冪等。`Play()` は先頭へ巻き戻すため再開には使えない |
| `Stop()` | メソッド | 再生を停止。再生ヘッドは **その場に留まり**、巻き戻りません（停止したフレームを描画し続けます）。先頭に戻すのは `Play()` です |
| `StopAllSounds()` | メソッド | 組み込み再生が鳴らしたすべての音を止める。ほかに音を止めるものはありません（[イベント通知](./usage_scripting.md#イベント通知) の注記を参照） |
| `IsPlaying` | `bool`（読取） | 再生セッションが有効か（一時停止中でも `true`） |
| `IsPausing` | `bool`（読取） | 一時停止中か |
| `IsFinished` | `bool`（読取） | 設定したループを全て再生し終えたか。パルスではなく**状態**で、完了時に latch され次の `Play()` か別のアニメーションへの切り替えまで保持されます。そのため終わるのを待てます（[再生し終わったら処理をする](#再生し終わったら処理をする)）。`LoopCount` が無限のときは立たず、**`Stop()` でも立ちません** —— 命令された停止は完了ではないからで、そこが `!IsPlaying` との違いです |
| `JustLooped` | `bool`（読取） | 直前の更新でループの境界を越えたか。**パルス**で、越えたフレームの中でだけ `true`。ポーリングせずに受け取るには `OnAnimationLooped` |
| `IsPlayingForward` | `bool`（読取） | 再生ヘッドが**実際に**進んでいる向き。`PlaybackDirection` は設定した向きに過ぎず、`PlaybackStyle.PingPong` の戻りの脚では `PlaybackDirection` が `Forward` のままでもこれは `false` になります。**音声はこれでゲートしてください**（SpriteStudio に逆再生音声は無いため、後ろ向きの脚で跨いだキーは鳴らすべきものではありません） |
| `FrameNo` | `float` | 現在フレーム。`set` で任意フレームへシーク（小数可） |
| `TotalFrames` | `int`（読取） | 再生中の区間のフレーム数（両端を含む）。`SetAnimationSection` で区間を設定していればその区間（未ロード時 `0`） |
| `FrameRate` | `int` | 再生フレームレート (fps)。`set` で実行時変更。`0` 以下は値ではなく**上書きの解除**として扱われ、クリップに設定されたフレームレートへ戻ります。読み出しは常に実効値なので、`0` を書いて読み返すとクリップ本来の fps（例: `60`）が返ります |
| `PlaybackDirection` | `enum` | 設定した進行方向（`Forward` / `Backward`） |
| `PlaybackStyle` | `enum` | 終端での挙動（`Normal` / `PingPong`） |
| `SetAnimationSection(int start, int end)` | メソッド | 再生範囲をフレームで限定（両端を含む）。範囲外の値（`-1` など）を渡した側はアニメーションの端になる。両端がアニメーションの範囲内で終わりが始まりより前のときは `false` を返し、区間も再生ヘッドも変えない。そのときの警告は同じ組み合わせにつき最初の 1 回だけ |
| `SetAnimationSectionByLabel(string startLabel, string endLabel, int startOffset = 0, int endOffset = 0)` | メソッド | 再生範囲を今のアニメーションのラベルで指定する `SetAnimationSection`。`startLabel` のフレームに `startOffset` を足した位置から、`endLabel` のフレームに `endOffset` を足した位置までで、インスタンスパーツの開始・終了ラベルと同じ規則。`_start` と `_end` はアニメーション自身の最初と最後のフレーム。アニメーションにそのラベルが無いとき、または求めたフレームが `SetAnimationSection` の受け付けない区間になったときは `false` を返し、区間も再生ヘッドも変えない。そのときの警告は最初の 1 回だけ |
| `GetLabelTable(string animationName = null)` | メソッド | アニメーション（省略時は今のアニメーション）のラベルをフレーム順に並べたものと、アニメーション自身の最初と最後のフレーム（`StartFrame` / `EndFrame`）。アセットにそのアニメーションが無いとき、名前を省略してまだ何もセットアップしていないときは `null`。`Labels` の各要素は `Name` と `Frame` を持ち、`TryGetFrame(label, out frame)` で 1 つを引けます。呼ぶたびにアセットから読み出す |

プレイヤーの進行とメッシュの構築は、すべての `Update`・Timeline・Animator が終わった後、**LateUpdate** の早い段階（`DefaultExecutionOrder(-100)`）で行われます。そのため自前の `Update` から呼んだ `SetAnimation`・`Play`・`FrameNo` によるシークは、Animator への変更と同じく同じフレームで描画されます。自前の `LateUpdate` から呼んだものは次のフレームで描画されます。

### 例: 一時停止と再開

```csharp
_player.Pause();    // 現在フレームで保持
_player.Resume();   // そのフレームから再開

// 再生／一時停止ボタン 1 つで扱う場合:
if (_player.IsPausing) _player.Resume();
else if (_player.IsPlaying) _player.Pause();
else _player.Play();   // 停止中 — Play() は区間の先頭から再生し直す
```

独立再生に設定したインスタンスパーツとエフェクトパーツが動くのは、アニメーションの再生中だけです。`Pause()`・`Stop()` のほか、最後のループを終えたときも、その場で止まります。`Resume()` で続きから動き、`Play()` で最初からやり直します。

### 例: シークと区間再生

```csharp
_player.SetAnimation("run");
_player.SetAnimationSection(10, 30); // 10〜30 フレームの区間だけ再生。再生ヘッドは 10 フレームへ移る
_player.Play();
_player.FrameNo = 20f;               // 区間内の好きな位置へシーク

// _player.SetAnimationSectionByLabel("loop_start", "loop_end"); // 区間の両端をラベルで指定してもよい
```

### 例: 逆再生・ピンポン

```csharp
_player.SetAnimation("walk");
_player.PlaybackDirection = SpriteStudioPlaybackDirection.Backward;
_player.PlaybackStyle = SpriteStudioPlaybackStyle.PingPong;
_player.Play();
```

> `PlaybackDirection` / `PlaybackStyle` は `SetAnimation()` を跨いで保持されます。インスペクタ側の既定値は無いため、スクリプトで指定するまでは Forward / Normal です。これらはシリアライズされずランタイムが保持するため、コンポーネントを無効化する（または `AnimeAsset` を `null` にする）と破棄され、再び有効にしたコンポーネントは Forward / Normal から始まります。有効になった後で設定し直してください。`FrameRate` の上書きも同じく破棄されます。切り替えでリセットされるのは往復再生の進行中の向きだけで、新しいアニメーションは必ず往路から始まります。方向とスタイルは `SetPlaybackDirection(direction, style)` で 1 回にまとめて設定することもできます。

> コンポーネントを無効化する（または `AnimeAsset` を `null` にする）と、ランタイムごと保持していたものが破棄されます。これらのほかに、パーツオーバーライド（`Permanent` も含む）、トラックスタック、区間、一時停止、再生位置も失われます。描画も止まります（両コンポーネントとも）。シリアライズされている **Cellmap Texture Overrides** だけが残ります。

## 再生し終わったら処理をする

待機に戻る、使い捨ての演出を消すなど、アニメーションを再生し終えてから処理をするには、コルーチンで `IsFinished` が `true` になるまで待ちます。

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

`StartCoroutine(AttackThenWait())` で始めます。使い捨ての演出も同じように自分を消せます。

```csharp
IEnumerator PlayOnceAndDestroy(SpriteStudioPlayer effect)
{
    effect.LoopCount = 1;
    effect.Play();
    yield return new WaitUntil(() => effect.IsFinished);
    Destroy(effect.gameObject);
}
```

- `IsFinished` が `true` になるのは最後のループのあとだけです。既定の `LoopCount` は `-1` なので、そのままでは `true` にならず、待ちも終わりません。先に回数を設定してください。`Stop()` でも `true` になりません。
- ループ回数はアニメーションを切り替えても残ります。ループさせるアニメーションでは `-1` に戻します。
- 1 回きりでなく、終わるたびに処理するなら、`OnAnimationFinished` を購読します（[アニメーションの連続再生](./usage_scripting.md#実装例-アニメーションの連続再生)）。

## 次に読む

- アニメーションの終了・ループ・タイムラインのキーに応じて処理する: [イベント通知](./usage_scripting.md#イベント通知)
- 複数のアニメーションを同時に再生する、次のアニメーションへクロスフェードする: [モーションブレンド](./motion_blending.md)
