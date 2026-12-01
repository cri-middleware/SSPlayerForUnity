using UnityEditor;
using UnityEngine;
using SpriteStudio.Runtime;
using System.Linq;

namespace SpriteStudio.Editor
{
    [CustomEditor(typeof(SpriteStudioPlayer))]
    [CanEditMultipleObjects]
    public class SpriteStudioPlayerEditor : UnityEditor.Editor
    {
        private SerializedProperty _animeAssetProp;
        private SerializedProperty _animationNameProp;
        private SerializedProperty _autoPlayProp;
        private SerializedProperty _loopProp;
        private SerializedProperty _speedScaleProp;
        private SerializedProperty _subFrameEnabledProp;
        private SerializedProperty _skipFramesProp;
        private SerializedProperty _flipXProp;
        private SerializedProperty _flipYProp;
        private SerializedProperty _offsetProp;
        private SerializedProperty _partTrackersProp;
        private SerializedProperty _shaderCatalogProp;
        private SerializedProperty _cellmapTextureOverridesProp;
        private SerializedProperty _playAudioProp;
        private SerializedProperty _audioVolumeProp;

        private SerializedProperty _onAnimationStartedEventProp;
        private SerializedProperty _onAnimationFinishedEventProp;
        private SerializedProperty _onAnimationLoopedEventProp;
        private SerializedProperty _onUserDataEventProp;
        private SerializedProperty _onSignalEventProp;
        private SerializedProperty _onAudioEventProp;

        private static readonly GUIContent _frameSkippingLabel = new GUIContent("Frame Skipping",
            "ON: advance by elapsed time even when frames are dropped under load (real-time tracking). OFF: never skip a frame, and fall behind the clock instead when updates cannot keep up.");
        private static readonly GUIContent _subFrameInterpolationLabel = new GUIContent("Sub-Frame Interpolation",
            "ON: interpolate between frames for smooth rendering (fluid at high FPS). OFF: snap to keyframes (stepped look).");

        private void OnEnable()
        {
            _animeAssetProp = serializedObject.FindProperty("_animeAsset");
            _animationNameProp = serializedObject.FindProperty("_animationName");
            _autoPlayProp = serializedObject.FindProperty("_autoPlay");
            _loopProp = serializedObject.FindProperty("_loopCount");
            _speedScaleProp = serializedObject.FindProperty("_speedScale");
            _subFrameEnabledProp = serializedObject.FindProperty("_subFrameEnabled");
            _skipFramesProp = serializedObject.FindProperty("_skipFrames");
            _flipXProp = serializedObject.FindProperty("_flipX");
            _flipYProp = serializedObject.FindProperty("_flipY");
            _offsetProp = serializedObject.FindProperty("_offset");
            _partTrackersProp = serializedObject.FindProperty("_partTrackers");
            _shaderCatalogProp = serializedObject.FindProperty("_shaderCatalog");
            _cellmapTextureOverridesProp = serializedObject.FindProperty("_cellmapTextureOverrides");
            _playAudioProp = serializedObject.FindProperty("_playAudio");
            _audioVolumeProp = serializedObject.FindProperty("_audioVolume");

            _onAnimationStartedEventProp = serializedObject.FindProperty("OnAnimationStartedEvent");
            _onAnimationFinishedEventProp = serializedObject.FindProperty("OnAnimationFinishedEvent");
            _onAnimationLoopedEventProp = serializedObject.FindProperty("OnAnimationLoopedEvent");
            _onUserDataEventProp = serializedObject.FindProperty("OnUserDataEvent");
            _onSignalEventProp = serializedObject.FindProperty("OnSignalEvent");
            _onAudioEventProp = serializedObject.FindProperty("OnAudioEvent");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SpriteStudioAnimationNameField.DrawAsset(_animeAssetProp, _animationNameProp);
            SpriteStudioSourceSspjGUI.DrawRow(_animeAssetProp);
            SpriteStudioAnimationNameField.DrawName(_animeAssetProp, _animationNameProp);
            SpriteStudioEditModePreviewGUI.Draw(this);

            EditorGUILayout.PropertyField(_autoPlayProp);
            EditorGUILayout.PropertyField(_loopProp);
            EditorGUILayout.Slider(_speedScaleProp, 0f, 4f);
            // Order: Frame Skipping (real-time tracking) → Sub-Frame Interpolation (inter-frame interpolation).
            EditorGUILayout.PropertyField(_skipFramesProp, _frameSkippingLabel);
            EditorGUILayout.PropertyField(_subFrameEnabledProp, _subFrameInterpolationLabel);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_flipXProp);
            EditorGUILayout.PropertyField(_flipYProp);
            EditorGUILayout.PropertyField(_offsetProp);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_shaderCatalogProp);
            EditorGUILayout.PropertyField(_partTrackersProp, true);
            EditorGUILayout.PropertyField(_cellmapTextureOverridesProp, true);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_playAudioProp);   // The [Header("Audio")] on the field renders the section label.
            // Volume only takes effect while Play Audio is on (it is the master switch).
            using (new EditorGUI.DisabledScope(!_playAudioProp.boolValue))
            {
                EditorGUILayout.PropertyField(_audioVolumeProp);
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_onAnimationStartedEventProp);
            EditorGUILayout.PropertyField(_onAnimationFinishedEventProp);
            EditorGUILayout.PropertyField(_onAnimationLoopedEventProp);
            EditorGUILayout.PropertyField(_onUserDataEventProp);
            EditorGUILayout.PropertyField(_onSignalEventProp);
            EditorGUILayout.PropertyField(_onAudioEventProp);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
