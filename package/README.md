# SpriteStudio Player for Unity

Plays animations made with [SpriteStudio](https://www.webtech.co.jp/eng/spritestudio/) (`.ssab`) in Unity 6.3 LTS and later, in URP and BRP: `SpriteStudioPlayer` in the world, `SpriteStudioGraphic` on a uGUI Canvas. You start without writing a script: drop a `.sspj` onto the importer, place the asset it makes, and press Play.

**Documentation:** <https://cri-middleware.github.io/SSPlayerForUnity/> · 日本語: <https://cri-middleware.github.io/SSPlayerForUnity/ja/>

<p align="center">
  <img src="https://raw.githubusercontent.com/cri-middleware/SSPlayerForUnity/HEAD/docs/en/assets/ringo-playback.webp" width="720" alt="SpriteStudio Player for Unity playing SpriteStudio animations">
</p>

## Install

1. In **Edit > Project Settings > Package Manager**, click the **＋** below the **Scoped Registries** list, enter Name `npmjs` (any name will do), URL `https://registry.npmjs.org` and Scope(s) `jp.co.cri-mw`, and click **Save**.

   ![The Package Manager page of Project Settings with a new scoped registry filled in: Name npmjs, URL https://registry.npmjs.org, Scope(s) jp.co.cri-mw. The ＋ below the list and the Save button are outlined.](https://raw.githubusercontent.com/cri-middleware/SSPlayerForUnity/HEAD/docs/en/assets/install-scoped-registry.webp)

2. In **Window > Package Manager**, choose **＋ > Install package by name...**, enter `jp.co.cri-mw.spritestudio.ssplayer-unity` and click **Install**. With the version left empty, it installs the latest.

The [Installation Guide](https://cri-middleware.github.io/SSPlayerForUnity/setup/install/) has the steps in full, and the other routes: OpenUPM and the tarball from GitHub Releases. *(Package Manager's "Install package from git URL..." does not work for this package, since the native binaries ship only in the released package.)*

## First frame

Projects have to be authored in **SpriteStudio 7.6 or later**.

1. Open **Window > SpriteStudio > Importer** and drag your `.sspj` onto the window. It is converted into the window's **Output Folder**, `Assets/ssab_generated/<sspj name>/` by default.
2. Drag the `.ssab` from there into the Hierarchy, and pick **SpriteStudioPlayer** (world space) or **SpriteStudioGraphic (Canvas UI)**.
3. Press Play. **Animation Name** starts on the asset's first animation; pick another from its list if you like.

No `.sspj` of your own yet? SpriteStudio's [official sample data](https://www.webtech.co.jp/help/ja/spritestudio7/download/sample/) works as-is: the page is in Japanese, the downloads are not. [Ringo](https://www.webtech.co.jp/help/ja/spritestudio7/download/sample/#ringo) is a good character to start with, and [Particle](https://www.webtech.co.jp/help/ja/spritestudio7/download/sample/#Perticle_sample) a good one for effects. To make your own, you use SpriteStudio itself — see [its site](https://www.webtech.co.jp/eng/spritestudio/).

**Read next:** [Installation Guide](https://cri-middleware.github.io/SSPlayerForUnity/setup/install/) · [Asset Import](https://cri-middleware.github.io/SSPlayerForUnity/workflow/usage_asset_pipeline/) · [Basic Usage](https://cri-middleware.github.io/SSPlayerForUnity/workflow/usage_basic/) · [Limitations & Scope](https://cri-middleware.github.io/SSPlayerForUnity/limitations/)

Source, issues and releases: <https://github.com/cri-middleware/SSPlayerForUnity> · License: BSD-3-Clause
