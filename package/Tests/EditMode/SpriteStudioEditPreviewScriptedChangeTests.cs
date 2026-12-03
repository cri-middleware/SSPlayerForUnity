using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpriteStudio.Runtime;
using UnityEngine;

namespace SpriteStudio.Runtime.EditModeTests
{
    /// <summary>
    /// What a script -- or an Editor tool writing the component -- changes in Edit mode is drawn and reported
    /// as an inspector change is: an asset assigned through the property is previewed, and an animation the
    /// asset lacks is named in the Console with the ones it has, not left on screen as the previous frame.
    /// </summary>
    public class SpriteStudioEditPreviewScriptedChangeTests
    {
        private const string RingoAssetPath = "Ringo/Ringo";
        private const string BasicAssetPath = "overall/Basic";

        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            _go = null;
        }

        private static SpriteStudioAnimeAsset Load(string path)
        {
            var asset = Resources.Load<SpriteStudioAnimeAsset>(path);
            Assert.IsNotNull(asset, $"{path} fixture must be importable (warm the Library and re-run if null).");
            Assert.IsNotEmpty(asset.AnimationNames);
            return asset;
        }

        private static SpriteStudioInternalPlayer GetInternal(object component)
        {
            var coreField = component.GetType().GetField("_core", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coreField, $"{component.GetType().Name}._core not found (was it renamed?).");
            return (coreField.GetValue(component) as SpriteStudioPlaybackCore)?.Internal;
        }

        private static object Invoke(object component, string method)
        {
            var m = component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(m, $"{component.GetType().Name}.{method} not found (was it renamed?).");
            return m.Invoke(component, null);
        }

        private static void SetAnimationNameField(object component, string name)
        {
            var field = component.GetType().GetField("_animationName", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{component.GetType().Name}._animationName not found (was it renamed?).");
            field.SetValue(component, name);
        }

        private static Regex MissingAnimationWarning(string name, SpriteStudioAnimeAsset asset) =>
            new Regex($"could not select animation '{Regex.Escape(name)}'.*\\. It has " +
                      Regex.Escape($"'{asset.AnimationNames[0]}'"));

        // Warnings do not fail a test unexpected, so how many were logged is counted here.
        private static int CountWarnings(Regex pattern, System.Action act)
        {
            int count = 0;
            void OnLog(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Warning && pattern.IsMatch(message)) count++;
            }
            Application.logMessageReceived += OnLog;
            try { act(); }
            finally { Application.logMessageReceived -= OnLog; }
            return count;
        }

        private SpriteStudioPlayer PlacePlayer(SpriteStudioAnimeAsset asset)
        {
            _go = new GameObject("ScriptedChangeTest");
            var player = _go.AddComponent<SpriteStudioPlayer>();
            player.AnimeAsset = asset;
            return player;
        }

        private SpriteStudioGraphic PlaceGraphic(SpriteStudioAnimeAsset asset)
        {
            _go = new GameObject("ScriptedChangeTest", typeof(RectTransform));
            var graphic = _go.AddComponent<SpriteStudioGraphic>();
            graphic.AnimeAsset = asset;
            return graphic;
        }

        [Test]
        public void Player_AssetAssignedFromScript_IsPreviewed()
        {
            var ringo = Load(RingoAssetPath);
            var basic = Load(BasicAssetPath);
            var player = PlacePlayer(ringo);
            Invoke(player, "LateUpdate");
            Assert.AreEqual(ringo.AnimationNames[0], GetInternal(player).CurrentAnimationName,
                "Precondition: the first preview shows the first asset.");

            player.AnimeAsset = basic;
            Invoke(player, "LateUpdate");

            Assert.AreEqual(basic.AnimationNames[0], GetInternal(player).CurrentAnimationName,
                "An asset assigned through the property must be previewed, not leave the previous one on screen.");
        }

        [Test]
        public void Graphic_AssetAssignedFromScript_IsPreviewed()
        {
            var ringo = Load(RingoAssetPath);
            var basic = Load(BasicAssetPath);
            var graphic = PlaceGraphic(ringo);
            Assert.IsTrue((bool)Invoke(graphic, "SetUpEditPreview"));
            Assert.AreEqual(ringo.AnimationNames[0], GetInternal(graphic).CurrentAnimationName,
                "Precondition: the first preview shows the first asset.");

            graphic.AnimeAsset = basic;

            Assert.IsTrue((bool)Invoke(graphic, "SetUpEditPreview"),
                "An asset assigned through the property must be set up for the preview.");
            Assert.AreEqual(basic.AnimationNames[0], GetInternal(graphic).CurrentAnimationName);
        }

        [Test]
        public void Player_MissingAnimation_IsReportedWithTheNamesTheAssetHas()
        {
            var ringo = Load(RingoAssetPath);
            var player = PlacePlayer(ringo);
            SetAnimationNameField(player, "no-such-animation");

            int warnings = CountWarnings(MissingAnimationWarning("no-such-animation", ringo),
                () => Invoke(player, "BuildEditPreview"));

            Assert.AreEqual(1, warnings, "Edit mode must say why nothing new is drawn, and name what the asset has.");
        }

        [Test]
        public void Graphic_MissingAnimation_IsReportedOnceWithTheNamesTheAssetHas()
        {
            var ringo = Load(RingoAssetPath);
            var graphic = PlaceGraphic(ringo);
            SetAnimationNameField(graphic, "no-such-animation");

            // The preview retries every editor frame while it cannot set up; the warning is not repeated.
            int warnings = CountWarnings(MissingAnimationWarning("no-such-animation", ringo), () =>
            {
                Assert.IsFalse((bool)Invoke(graphic, "SetUpEditPreview"));
                Assert.IsFalse((bool)Invoke(graphic, "SetUpEditPreview"));
            });

            Assert.AreEqual(1, warnings);
        }
    }
}
