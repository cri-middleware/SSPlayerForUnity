# ⚡ パフォーマンスチューニングと高度な設定

[← ドキュメント目次へ戻る](../index.md)

本ページでは、表示・パフォーマンスを調整するための設定と、カスタムシェーダや Canvas 経路の制約など、一歩進んだトピックを扱います。

## 座標スケール（Pixels Per Unit / PPU）

`SpriteStudioPlayer`（ワールド）の **Pixels Per Unit (PPU)** は、SpriteStudio のピクセル座標を Unity のワールド単位へ換算する係数です。設定はスクリプトの `PixelsPerUnit` プロパティで行います（インスペクタには表示されません）。

- 既定値 `1` … ピクセル等倍（SS のピクセル座標がそのままワールド単位）。
- `100` など … Unity のスプライト慣習（1 ユニット = 100 px）に合わせたい場合に設定。

> Canvas (`SpriteStudioGraphic`) に PPU 設定はありません。アニメーションのキャンバスを `RectTransform` の矩形に収めて描きます（**Fit** / **Align**。[基本的な使い方](./usage_basic.md) を参照）。

## フレーム進行: Frame Skipping（実時間追従）

インスペクタの **Frame Skipping**（スクリプトからは `FrameSkipEnabled`）は、フレームの進め方を切り替えます。

| 設定 | 挙動 | 用途 |
|---|---|---|
| ON（既定 / timed） | 経過時間ぶんフレームを進める。負荷でフレーム落ちしても**再生時間が一定**に保たれる | 通常の再生 |
| OFF（fixed） | フレームを飛ばさない。update が追いつかないときは実時間より遅れる | 検証・収録など、確実に全フレーム描きたい場合 |

## サブフレーム補間（Sub-Frame Interpolation）

インスペクタの **Sub-Frame Interpolation**（スクリプトからは `SubFrameEnabled`）を有効にすると、フレーム間を補間して滑らかに描画します。低フレームレートのアニメーションを高リフレッシュレートで滑らかに見せたい場合に有効です。

## 再生速度（Speed Scale）

**Speed Scale** は再生速度の倍率です。`2.0` で 2 倍速、`0.5` で半分の速度になります。実行時にプロパティから変更すると即座に反映されます。

## SSAB と SSQB

コンバートは SpriteStudio のファイル 1 本につきバイナリを 1 本書き出し、どちらになるかはファイルで決まります。

- **SSAB (Animation Binary)** … `.ssae`（アニメーションパック）1 本につき 1 本で、`SpriteStudioAnimeAsset` としてインポートされます。プレイヤーが再生するのはこちらです。
- **SSQB (Sequence Binary)** … `.ssqe` 1 本につき 1 本で、SpriteStudio のシーケンス（複数のアニメーションを順に、それぞれ決めた回数だけ再生するリスト。例: `walk` → `run` → `jump`）です。`SpriteStudioSequenceAsset` としてインポートされます。

> [!IMPORTANT]
> **SSQB の現状**: `.ssqb` の**インポート（データとしての認識・参照）には対応**していますが、**シーケンス再生には対応していません**（[ROADMAP](https://github.com/cri-middleware/SSPlayerForUnity/blob/HEAD/ROADMAP.md) で管理しています）。アニメーションを続けて再生するには、それぞれに有限の `LoopCount` を設定し、終わったら次へ切り替えます。切り替えには `OnAnimationFinished` イベント（[アニメーションの連続再生](./usage_scripting.md#実装例-アニメーションの連続再生)）か、`IsFinished` を待つ方法（[再生し終わったら処理をする](./script_playback.md#再生し終わったら処理をする)）を使います。既定の `LoopCount` は `-1` で、そのままではアニメーションが終わりません。

## ゼロアロケーションについて

本プラグインの Tick / メッシュ構築ループは GC アロケーションを発生させません。

**イベント通知**は避けられない箇所のみ確保します。Signal のコマンドパラメータは再利用される型付きバッファに展開され（`SpriteStudioSignal.GetParam` / `TryGetParam` で取得）、数値パラメータは一切確保しません。残るのはパーツ名・コマンド ID・文字列パラメータのマネージド文字列生成のみ（不可避）で、Signal の数とバーストに比例します。そのため Signal を大量・高頻度に発火するアニメーションでは、モバイル / WebGL で軽微なヒッチの原因になり得ます。

## カスタムシェーダ / AddOn（パーツ単位）

ワールド経路（`SpriteStudioPlayer`）では、SpriteStudio のパーツに設定された AddOn（sepia / hsb / outline / blur / pixelate / noise / wave など）に対応します。`SpriteStudioGraphic` はすべてのパーツを 1 つの Canvas 用マテリアルで描画するため、Canvas では AddOn もカスタムシェーダも効きません。

- 組み込み AddOn は設定不要で動作します。パッケージには既定カタログ `Runtime/Resources/SpriteStudioAddOnCatalog.asset` が同梱されており、これが自動的に解決します。
- 独自のカスタムシェーダを追加するには、プロジェクトにカタログを作ってプレイヤーに持たせます。**Assets > Create > SpriteStudio > Shader Catalog** でカタログを作り、SpriteStudio エディタでパーツに設定したシェーダ ID と一致する **Id Name** と、AddOn 契約に従う **Shader** を持つエントリを追加して、プレイヤーの **Shader Catalog** に割り当ててください。プレイヤーは ID をまずこのカタログで引き、載っていないものは組み込み AddOn に回します。既定カタログはインストールされたパッケージの一部なので編集できません。
- AddOn 契約は、パッケージの `Runtime/Resources/Shaders/Includes/SpriteStudioAddOn.hlsl` の冒頭に書いてあります。`Runtime/Resources/Shaders/AddOns/SpriteStudioSepia.shader` などの組み込み AddOn をコピーして始めてください。エントリの **Is Per Part** にはチェックを入れてください。入れるとパーツが専用のマテリアルで描画され、外すとシェーダは共有の既定の描画経路にまとめられます。
- AddOn パーツは `MaterialPropertyBlock` を使わず、パーツごとに専用のマテリアルで描画します。そのため **SRP Batcher を阻害しません**。
- マスクで切り抜かれるパーツには AddOn が効きません。マスクの影響を受けないパーツには効きます。

> AddOn 経路は URP / Built-in の両方に対応しています。

## マスク / クリッピング

SpriteStudio のマスク / クリッピング（パーツ単位）に、ステンシルバッファを用いて対応します。

- **ワールド経路（`SpriteStudioPlayer`）**: SpriteStudio 内部のマスク機構を用いてステンシルで描画します。URP では SSAO / Deferred / Decal と併用してもマスクが破綻しないよう、使用するステンシルビットを限定しています。
- **Canvas 経路（`SpriteStudioGraphic`）**: SpriteStudio 内部のマスクは抑止し、代わりに uGUI の **Mask** / **Rect Mask 2D** に追従します（親にマスクを置くと、このグラフィックがクリップされます。グラフィック自身に **Mask** を置くと、その子がクリップされます）。

ワールド経路では、SpriteStudio の描画と同じ規則でマスクを解決します。マスクの内側に描く設定のパーツは、アニメーションにマスクが 1 つも無い場合でも、覆うマスクが無いところでは描かれません。インスタンスパーツの中のマスクの規則は、ランタイムの [マスクのガイド](https://github.com/cri-middleware/SpriteStudio-SDK/blob/HEAD/libs/ssruntime/docs/40_parts/40_mask.ja.md) にあります。

## Canvas (uGUI) 経路の制約

`SpriteStudioGraphic` は CanvasRenderer の「1 レンダラー = 1 メッシュ + 1 マテリアル」という制約に合わせて実装されています。次の点に注意してください。

- **単一アトラス前提**: 複数アトラスを使うアニメーションでは、最初のアトラスのみが描画され、他アトラスのパーツは正しいテクスチャをサンプリングできません（警告がログに出ます）。**1 つのアトラスへまとめる**か、**ワールド経路（`SpriteStudioPlayer`）を使用**してください。
- **パーツの描画モード**: MIX（ミックス） / ADD（加算） はシェーダ内で頂点単位に振り分けます。それ以外のブレンドは MIX に集約されます。
- **TexCoord1 / TexCoord2 の有効化**: パーツカラー用のデータを TEXCOORD1 と TEXCOORD2 で渡すため、対象 Canvas の `additionalShaderChannels` に `TexCoord1` と `TexCoord2` を自動付与します。頂点カラーは uGUI に任せており、`Image` と同じくグラフィックの **Color** を運びます。
- **パーツ単位のシェーダとメッシュエフェクトは効きません**: グラフィックは自らメッシュを渡すため、付けた `Shadow`・`Outline` などの `BaseMeshEffect` は何も変えず、パーツ単位の AddOn / カスタムシェーダも描画されません。これらが要るときはワールド経路（`SpriteStudioPlayer`）を使ってください。

複雑なブレンドや複数アトラスを正しく使いたい場合は、ワールド経路（`SpriteStudioPlayer`）の利用を推奨します。ワールド経路は Mul2 を Mul、Screen2 を Screen として描画し、Div2 / Overlay2 は MIX として描画します（[制限事項](../limitations.md) 参照）。

## レンダーパイプライン

Universal (URP) / Built-in (BRP) の両方に対応しています。
