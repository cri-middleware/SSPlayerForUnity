# 🤖 各種コンバート機能と CI/CD

[← ドキュメント目次へ戻る](../index.md)

`.sspj` から `.ssab` へのコンバートに関する、インポート時の最適化処理や一括変換機能、および CI/CD への組み込みについてまとめます。

基本的なインポート手順は [アセットのインポートとエディタ連携](./usage_asset_pipeline.md) を参照してください。

## 出力先の設定

変換結果の出力先は SS Importer ウィンドウの **Output Folder** で設定します（既定 `Assets/ssab_generated`）。`Assets/` 配下であれば任意のフォルダを指定できます。フォルダは Project ウィンドウからフィールドへドラッグするか、丸いボタンで選びます。**Reset** で `Assets/ssab_generated` に戻ります。それ以外（ファイル、`Assets/` の外のフォルダ）を指定すると理由を出して拒否し、次のインポートが実際に使うフォルダへ表示を戻します。設定は `EditorUserSettings`（`UserSettings/EditorUserSettings.asset`）に保存されるため、プロジェクトごと・作業者ごとの設定になります。

## Unity へのインポート時の自動設定（テクスチャ・マテリアル）

Unity 上で扱う最適化バイナリ（`.ssab`）がプロジェクト内に追加される際、内部の `AssetPostprocessor` がそれを検知して以下のアセット設定を自動で行います。

この自動設定は、**SS Importer ウィンドウからコンバートして出力された場合**でも、**外部の `ssconverter-cli` などで変換済みの `.ssab` を手動で Unity プロジェクト内にコピー（インポート）した場合**のどちらでも、問題なく適切に処理されます。

- **テクスチャのインポート設定**: `.ssab` と同フォルダにあるテクスチャ（画像ファイル）と、`.ssab` がサブフォルダのパスで参照しているテクスチャに対して、2D アニメーション向けの最適なインポート設定（無圧縮・Clamp・Mipmap 無効・アルファ透過など）が自動適用されます。適用されるのは Unity がテクスチャを初めて取り込むときで、その時点で `.ssab` がある場合だけです。テクスチャは `.ssab` より先にではなく、**一緒に**コピーしてください。先に取り込まれたテクスチャは Unity の既定値（圧縮あり・Mipmap 有効・Repeat）のままになるので、Inspector で手動で設定してください。
- **共有マテリアルの自動生成**: `.ssab` が参照するテクスチャに対応する `.mat` ファイルが、テクスチャに隣接する位置に 1 つだけ自動生成されます。

## フォルダの一括変換

SS Importer ウィンドウ（Unity メニュー: **Window > SpriteStudio > Importer**）のドロップ領域に**フォルダ**をドロップすると、その中の `.sspj` を**再帰的に `.ssab` へ一括変換**します。複数ファイルの同時ドロップにも対応しています。

## アニメーション変更の反映（再コンバート）

SpriteStudio 側でアニメーションを修正した際、最新の `.sspj` を再度読み込んで Unity 上の `.ssab` を更新する（再コンバートする）方法は複数あります。

- **インスペクタ**: `SpriteStudioAnimeAsset` のインスペクタ、または `SpriteStudioPlayer` / `SpriteStudioGraphic` のインスペクタで **Anime Asset** の下にある **Reconvert** ボタンから実行できます。書き先はそのアセットがあるフォルダなので、フォルダを移動・リネームした後でも正しい場所に書き戻されます。
- **プロジェクトブラウザの右クリック**: `.ssab` を選んで **SpriteStudio > Reconvert** を実行すると、選択した分だけ同じことを行います。
- **SS Importer ウィンドウの Recent リスト**: 行をクリックすると再コンバートが走ります。右クリックメニューの **Reconvert** からも実行できます。こちらは `.sspj` を起点にするため、書き先は新規ドロップと同じく **Output Folder** です。

## 注意点

- **`.sspj` は Unity プロジェクト外（リポジトリ外など）で管理することを推奨します**。SS Importer ウィンドウへドロップすれば、Unity プロジェクト内の出力先（Output Folder）に変換結果（`.ssab`）のみが生成されます。ゲームに不要な元データを Unity プロジェクトに含めない運用が可能です。

---

## CI/CD 向け: SDK の CLI で変換する

Unity エディタを起動せずにコマンドラインから変換したい場合（CI/CD やビルドパイプラインへの組み込み、大量アセットの一括変換など）は、SpriteStudio-SDK に同梱されている独立したコマンドラインコンバータを使用できます。エディタ内蔵のインポータが裏で利用している `libssconverter` と同じエンジンです。

1. [`ssconverter-cli` の README にある表](https://github.com/cri-middleware/SpriteStudio-SDK/blob/HEAD/cli/README.ja.md#ビルド済みバイナリ推奨)から、該当プラットフォーム（Windows / macOS / Linux）向けの CLI コンバータをダウンロードします。
2. ターミナル（またはコマンドプロンプト）を開き、`.sspj` ファイルへのパスを引数に渡して実行します。

    **Windows:**

    ```powershell
    .\ssconverter-cli.exe path\to\Ringo.sspj -o my_game\Assets\ssab_generated\Ringo
    ```

    **macOS / Linux:**

    ```bash
    ./ssconverter-cli path/to/Ringo.sspj -o my_game/Assets/ssab_generated/Ringo
    ```

    `-o` を付けると、`.ssab`（および `.ssqb`）と画像ファイルが、指定したフォルダに出力されます。指定するのは、SS Importer ウィンドウが書くフォルダ、つまり **Output Folder**（変えていなければ `Assets/ssab_generated`）の中の、`.sspj` と同じ名前のフォルダです。`-o` を付けないと、元の `.sspj` と同じディレクトリに `<sspj名>/` というフォルダが作成され、その配下に出力されます。

    `-e` / `--embedded` は付けずに実行してください。本プレイヤーが読むのは既定の出力で、画像が `.ssab` の隣に別ファイルで並びます。

3. `-o` を付けなかったときは、出力された **`<sspj名>/` フォルダごと**、Unity プロジェクトの `Assets/` 配下へ配置します。どちらの場合も、`SpriteStudioAnimeAsset` として自動的にインポートされ、上記のテクスチャやマテリアルの自動設定も同様に行われます。

指定したパスが存在しないとき、`.sspj` が見つからないとき、プロジェクトの変換に失敗したときは、0 以外の終了ステータスで終わり、該当するものをそれぞれ標準エラーに出します。書き出したバイナリごとに `Wrote <path> (animations: …)` の行を出すので、再生できるアニメーションの名前が分かります。詳細なオプションや仕様は、SDK リポジトリの [`ssconverter-cli` の README](https://github.com/cri-middleware/SpriteStudio-SDK/blob/HEAD/cli/README.ja.md) を参照してください。

### フォルダを `.sspj` に結ぶ

コマンドラインで書いたフォルダは、そのまま再生・ビルドできます。まだ無いのは、インポーターが `ProjectSettings/SpriteStudioSourceMap.json` に残す `.sspj` の記録です。**Open SSPJ** と **Reconvert** はこの記録を読むので、そのフォルダのインスペクターには、代わりに **Relink SSPJ...** が出ます。

**Relink SSPJ...**（またはプロジェクトブラウザの右クリックメニューの **SpriteStudio > Reconvert**）を 1 回押し、`.sspj` を選んでください。そのフォルダの `.ssab` がすべてその `.sspj` に結ばれ、同じフォルダへ変換し直されます。以後は **Open SSPJ** と **Reconvert** が尋ねずに動き、コマンドラインからも同じフォルダへ書き続けられます。

## CI/CD 向け: バッチモードでインポーターを使って変換する

エディタを開かずにインポーター自身で変換するには、その公開 API を呼ぶエディタスクリプトをプロジェクトに足し、Unity をバッチモードで動かします。SS Importer ウィンドウへのドロップと同じように **Output Folder** へ変換し、テクスチャとマテリアルを設定し、`.sspj` も記録するので、結び直す手順は要りません。

1. スクリプトを `Editor` フォルダの下に置きます:

    ```csharp
    // Assets/Editor/SpriteStudioBatchImport.cs
    using System;
    using SpriteStudio.Editor;
    using UnityEditor;
    using UnityEngine;

    public static class SpriteStudioBatchImport
    {
        public static void Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-sspj");
            if (at < 0 || at + 1 >= args.Length)
            {
                Debug.LogError("Pass the project as -sspj <absolute path to .sspj>.");
                EditorApplication.Exit(1);
                return;
            }

            int finished = 0;
            int failed = 0;
            SpriteStudioConversionRunner.JobFinished += (sspj, converted) =>
            {
                finished++;
                if (!converted) failed++;
            };
            SpriteStudioImporter.ImportPaths(new[] { args[at + 1] }, interactive: false);

            EditorApplication.update += WaitForTheConversion;

            void WaitForTheConversion()
            {
                if (SpriteStudioConversionRunner.IsProcessing) return;
                EditorApplication.update -= WaitForTheConversion;
                // Quit on a delayCall: the package makes the materials for what it imported on an earlier one.
                EditorApplication.delayCall += () => EditorApplication.Exit(finished > 0 && failed == 0 ? 0 : 1);
            }
        }
    }
    ```

2. そのプロジェクトを開いているエディタを閉じてから、メソッドと `.sspj` の絶対パスを渡して Unity を起動します。`-quit` は付けません。変換が終わると、スクリプトが終了させます。

    **macOS:**

    ```bash
    /Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity -batchmode -projectPath my_game -executeMethod SpriteStudioBatchImport.Run -sspj /work/Ringo/Ringo.sspj -logFile unity.log
    ```

    **Windows:**

    ```powershell
    & "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" -batchmode -projectPath my_game -executeMethod SpriteStudioBatchImport.Run -sspj C:\work\Ringo\Ringo.sspj -logFile unity.log
    ```

終了ステータスは、変換できたときに `0`、できなかったときに `1` です。ログファイルには、インポーターの `[SSPlayer]` の行が残ります。`Wrote <path> (animations: …)` の行と、失敗したときの変換器のメッセージです。**Output Folder** でなく好きなフォルダへ書くには、`ImportPaths` の代わりに `SpriteStudioImporter.ReconvertInto(sspjPath, outputFolder)` を呼びます。
