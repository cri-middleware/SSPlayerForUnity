# 🤖 Conversion Features and CI/CD

[← Back to documentation index](../index.md)

This document summarizes the import-time optimizations, batch conversion features, and CI/CD integration related to converting `.sspj` to `.ssab`.

For the basic import procedure, see [Asset Import and Editor Integration](./usage_asset_pipeline.md).

## Configuring the output location

The output location for conversion results is set via **Output Folder** in the SS Importer window (default: `Assets/ssab_generated`); any folder under `Assets/` will do — drag a folder from the Project window onto the field (or pick one with the circle button); **Reset** returns to `Assets/ssab_generated`. Anything else — a file, or a folder outside `Assets/` — is refused with the reason, and the field goes back to the folder the next import will actually use. The setting is saved in `EditorUserSettings` (`UserSettings/EditorUserSettings.asset`), so it is per project and per person.

## Automatic configuration on import into Unity (textures and materials)

When an optimized binary (`.ssab`) to be used in Unity is added to the project, the internal `AssetPostprocessor` detects it and automatically applies the following asset settings.

This automatic configuration works correctly in both cases: **when the file was converted and output from the SS Importer window**, and **when a `.ssab` already converted by an external tool such as `ssconverter-cli` is manually copied (imported) into the Unity project**.

- **Texture import settings**: For textures (image files) in the same folder as the `.ssab`, and those in a subfolder that the `.ssab` refers to, optimal import settings for 2D animation (uncompressed, Clamp, Mipmap disabled, alpha transparency, etc.) are applied automatically. They are applied the first time Unity imports a texture, and only if the `.ssab` is already there at that moment: copy the textures in **together with** their `.ssab`, not before it. Textures that came in first keep Unity's defaults (compressed, mipmaps on, Repeat); set them in the Inspector by hand.
- **Automatic shared material generation**: A single `.mat` file corresponding to each texture referenced by the `.ssab` is automatically generated adjacent to the texture.

## Batch conversion of folders

Dropping a **folder** into the drop area of the SS Importer window (Unity menu: **Window > SpriteStudio > Importer**) **recursively batch-converts** the `.sspj` files within it **to `.ssab`**. Dropping multiple files at once is also supported.

## Reflecting animation changes (re-conversion)

When you modify an animation on the SpriteStudio side, there are several ways to reload the latest `.sspj` and update (re-convert) the `.ssab` in Unity.

- **Inspector**: You can run it from the **Reconvert** button in the `SpriteStudioAnimeAsset` inspector, or from the same button under **Anime Asset** in a `SpriteStudioPlayer` / `SpriteStudioGraphic` inspector. It writes back into the folder that asset is in, so it still lands in the right place after you have moved or renamed the folder.
- **Project browser right-click**: **SpriteStudio > Reconvert** on one or more `.ssab` does the same for each of them.
- **Recent list in the SS Importer window**: Clicking a row triggers re-conversion. You can also run it from **Reconvert** in the right-click menu. These start from the `.sspj`, so they write into **Output Folder**, exactly as a fresh drop would.

## Notes

- **We recommend managing `.sspj` outside the Unity project (e.g., outside the repository).** By dropping it onto the SS Importer window, only the conversion result (`.ssab`) is generated in the output location (Output Folder) within the Unity project. This lets you operate without including source data that the game does not need in the Unity project.

---

## For CI/CD: Converting with the SDK CLI

If you want to convert from the command line without launching the Unity editor (e.g., integration into CI/CD or build pipelines, or batch conversion of large numbers of assets), you can use the standalone command-line converter bundled with the SpriteStudio-SDK. It is the same engine, `libssconverter`, that the editor's built-in importer uses behind the scenes.

1. Download the CLI converter for your platform (Windows / macOS / Linux) from the [table in the `ssconverter-cli` README](https://github.com/cri-middleware/SpriteStudio-SDK/blob/HEAD/cli/README.md#prebuilt-binaries-recommended).
2. Open a terminal (or command prompt) and run it, passing the path to the `.sspj` file as an argument.

    **Windows:**

    ```powershell
    .\ssconverter-cli.exe path\to\Ringo.sspj -o my_game\Assets\ssab_generated\Ringo
    ```

    **macOS / Linux:**

    ```bash
    ./ssconverter-cli path/to/Ringo.sspj -o my_game/Assets/ssab_generated/Ringo
    ```

    With `-o`, the `.ssab` (and `.ssqb`) along with the image files go into the folder given. Give the one the SS Importer window writes: the folder named after the `.sspj` inside **Output Folder** (`Assets/ssab_generated` unless you changed it). Without `-o`, a folder named `<sspj name>/` is created in the same directory as the original `.sspj`, and the output goes beneath it.

    Run it without `-e` / `--embedded`: this player reads the default output, where the images stay as separate files next to the `.ssab`.

3. Without `-o`, place the **entire `<sspj name>/` folder** under the `Assets/` directory of the Unity project. Either way, it is then automatically imported as a `SpriteStudioAnimeAsset`, and the automatic texture and material configuration described above is performed the same way.

The run exits with a non-zero status when a path given does not exist, when no `.sspj` is found, or when a project fails to convert, and names each of them on stderr. For every binary it wrote, it prints a line, `Wrote <path> (animations: …)`, naming the animations a player can play. For detailed options and specifications, refer to the [`ssconverter-cli` README](https://github.com/cri-middleware/SpriteStudio-SDK/blob/HEAD/cli/README.md) in the SDK repository.

### Binding the folder to its `.sspj`

A folder written from the command line plays and builds as it is. What it does not have yet is the importer's record of its `.sspj` in `ProjectSettings/SpriteStudioSourceMap.json`, which **Open SSPJ** and **Reconvert** read, so its inspector shows **Relink SSPJ...** in their place.

Press **Relink SSPJ...** once, or **SpriteStudio > Reconvert** from the Project browser's right-click menu, and pick the `.sspj`. Every `.ssab` in that folder is linked to it and reconverted into the same folder. From then on, **Open SSPJ** and **Reconvert** work on that folder without asking, and the command line can keep writing to it.

## For CI/CD: Converting with the importer in batch mode

To convert with the importer itself, without opening the editor, add an editor script to the project that calls its public API, and run Unity in batch mode. It converts into **Output Folder** as a drop on the SS Importer window does, applies the texture and material settings, and records the `.sspj`, so there is no relink step.

1. Add the script under an `Editor` folder:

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

2. Close the editor on that project, then run Unity with the method and the absolute path of the `.sspj`. Leave out `-quit`: the script quits once the conversion is done.

    **macOS:**

    ```bash
    /Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity -batchmode -projectPath my_game -executeMethod SpriteStudioBatchImport.Run -sspj /work/Ringo/Ringo.sspj -logFile unity.log
    ```

    **Windows:**

    ```powershell
    & "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" -batchmode -projectPath my_game -executeMethod SpriteStudioBatchImport.Run -sspj C:\work\Ringo\Ringo.sspj -logFile unity.log
    ```

The exit status is `0` when the project converted and `1` when it did not. The log file holds the importer's `[SSPlayer]` lines: the `Wrote <path> (animations: …)` lines, and the converter's message when a project fails. To write into a folder of your choice instead of **Output Folder**, call `SpriteStudioImporter.ReconvertInto(sspjPath, outputFolder)` in place of `ImportPaths`.
