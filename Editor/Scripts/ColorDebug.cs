using AmplifyShaderEditor;
using HarmonyLib;
using System;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace Nessie.ASE.Editor
{
    [InitializeOnLoad]
    internal class ColorDebug
    {
        #region Private Fields

        private const string HARMONY_ID = "Nessie.ASE.ColorDebugPatch";

        private const string GLOBAL_EVENT_HANDLER = "globalEventHandler";
        private const string PREVIEW_TEXTURE = "PreviewTexture";

        private static readonly string[] _colorPrefixes = { "R", "G", "B", "A" };

        private static readonly FieldInfo _globalEventHandlerField = typeof(EditorApplication).GetField(GLOBAL_EVENT_HANDLER, ReflectionUtils.PRIVATE_STATIC);
        private static readonly PropertyInfo _previewTextureProperty = typeof(ParentNode).GetProperty(PREVIEW_TEXTURE, ReflectionUtils.PUBLIC_INSTANCED);

        private static Texture2D _previewPixel;

        private static readonly bool _didBindKeyPress;
        private static bool _isHoldingHotkey;
        private static bool _tooltipActive;

        #endregion Private Fields

        #region Public Properties

        public static bool UseHotkey => true;

        public static Texture2D PreviewPixel
        {
            get
            {
                if (_previewPixel == null)
                {
                    _previewPixel = new Texture2D(
                        1, 1,
                        GraphicsFormat.R32G32B32A32_SFloat,
                        TextureCreationFlags.None);
                }

                return _previewPixel;
            }
        }

        #endregion Public Properties

        #region Injection Methods

        static ColorDebug()
        {
            if (HasOfficialSupport())
            {
                StringBuilder deprecatedMsg = new();
                deprecatedMsg
                    .Append("ASE Color Debug does not support Amplify Shader Editor 1.9.9.13 or above.")
                    .AppendLine()
                    .Append("As of ASE 1.9.9.13, there is now official support for node preview debugging.")
                    .AppendLine()
                    .Append("If everyone using the project is using a newer version of ASE, please remove the ASE Color Debug package.");
                Debug.LogWarning(deprecatedMsg.ToString());
                return;
            }

            AssemblyReloadEvents.afterAssemblyReload += PostAssemblyReload;

            EditorApplication.CallbackFunction value = (EditorApplication.CallbackFunction)_globalEventHandlerField.GetValue(null);
            value += OnGlobalKeyPress;
            _globalEventHandlerField.SetValue(null, value);
            _didBindKeyPress = true;
        }

        private static bool HasOfficialSupport()
        {
            // Last supported version.
            const byte major = 1;
            const byte minor = 9;
            const byte release = 9;
            const byte revision = 12;
#pragma warning disable CS0162 // Unreachable code detected
            return VersionInfo.Major switch
            {
                > major => true,
                < major => false,
                _ => VersionInfo.Minor switch
                {
                    > minor => true,
                    < minor => false,
                    _ => VersionInfo.Release switch
                    {
                        > release => true,
                        < release => false,
                        _ => VersionInfo.Revision > revision,
                    },
                },
            };
#pragma warning restore CS0162 // Unreachable code detected
        }

        private static void PostAssemblyReload()
        {
            Harmony harmony = new(HARMONY_ID);

            harmony.PatchAll();
        }

        private static void OnGlobalKeyPress() => _isHoldingHotkey = Event.current != null && Event.current.control;

        [HarmonyPatch(typeof(AmplifyShaderEditorWindow), nameof(AmplifyShaderEditorWindow.UpdateNodePreviewListAndTime))]
        // ReSharper disable once UnusedType.Local
        private static class PatchWindowUpdate
        {
            // ReSharper disable once UnusedMember.Local
            // ReSharper disable InconsistentNaming
            private static void Prefix(AmplifyShaderEditorWindow __instance, ref bool ___m_repaintIsDirty)
                // ReSharper restore InconsistentNaming
            {
                if (!UseHotkey || !_didBindKeyPress)
                {
                    return;
                }

                if (UIUtils.CurrentWindow != __instance)
                {
                    return;
                }

                if (_isHoldingHotkey)
                {
                    _tooltipActive = true;
                    ___m_repaintIsDirty = true;
                }
                else if (_tooltipActive)
                {
                    _tooltipActive = false;
                    ___m_repaintIsDirty = true;
                }
            }
        }

        [HarmonyPatch(typeof(AmplifyShaderEditorWindow), "OnGUI")]
        // ReSharper disable once UnusedType.Local
        private static class PatchWindowOnGUI
        {
            // ReSharper disable once UnusedMember.Local
            // ReSharper disable InconsistentNaming
            private static void Postfix(ParentGraph ___m_customGraph, ParentGraph ___m_mainGraphInstance, Vector2 ___m_currentMousePos2D)
                // ReSharper restore InconsistentNaming
            {
                if (!_tooltipActive)
                {
                    return;
                }

                ParentGraph currentGraph = ___m_customGraph ? ___m_customGraph : ___m_mainGraphInstance;
                ParentNode node = ASEExtensions.GetActiveNode(___m_currentMousePos2D, currentGraph.AllNodes);
                if (!node)
                {
                    return;
                }

                ShowColorTooltip(___m_currentMousePos2D, node);
            }
        }

        [HarmonyPatch(typeof(AmplifyShaderEditorWindow), nameof(AmplifyShaderEditorWindow.OnDisable))]
        // ReSharper disable once UnusedType.Local
        private static class PatchDisable
        {
            // ReSharper disable once UnusedMember.Local
            private static void Postfix()
            {
                if (_previewPixel == null)
                {
                    Object.DestroyImmediate(PreviewPixel);
                }
            }
        }

        #endregion Injection Methods

        #region Tooltip Methods

        private static void ShowColorTooltip(Vector2 mousePos, ParentNode node)
        {
            Rect previewRect = node.GetPreviewRect();
            if (!previewRect.Contains(mousePos))
            {
                return;
            }

            if (!node.IsPreviewVisible())
            {
                return;
            }

            // Push a single pixel from a RT into a Tex2D.
            RenderTexture previousRT = RenderTexture.active;
            RenderTexture previewRT = (RenderTexture)_previewTextureProperty.GetValue(node);
            RenderTexture.active = previewRT;
            Vector2 texelPos = PointToTexelCoordinate(mousePos, previewRect, previewRT);
            PreviewPixel.ReadPixels(new Rect(texelPos.x, texelPos.y, 1f, 1f), 0, 0, false);
            RenderTexture.active = previousRT;

            // Each channel is represented with a full 32-bit float.
            Color color = UnpackColor(PreviewPixel.GetRawTextureData());
            DrawColorTooltip(node, mousePos, color);
        }

        private static Vector2 PointToTexelCoordinate(Vector2 point, Rect textureRect, Texture texture)
        {
            Vector2 normalizedRectPos = PointToRectNormalized(point, textureRect);
            if (!SystemInfo.graphicsUVStartsAtTop)
            {
                normalizedRectPos.y = 1f - normalizedRectPos.y;
            }

            return normalizedRectPos * new Vector2(texture.width, texture.height);
        }

        private static Vector2 PointToRectNormalized(Vector2 point, Rect rect) => (point - new Vector2(rect.x, rect.y)) / new Vector2(rect.width, rect.height);

        private static Color UnpackColor(byte[] bytes)
        {
            float r = BitConverter.ToSingle(bytes, 0);
            float g = BitConverter.ToSingle(bytes, 4);
            float b = BitConverter.ToSingle(bytes, 8);
            float a = BitConverter.ToSingle(bytes, 12);
            return new Color(r, g, b, a);
        }

        private static void DrawColorTooltip(ParentNode node, Vector2 mousePos, Color color)
        {
            string tooltip = FormatColorTooltip(node, color) ?? "No channels";

            GUIStyle tooltipStyle = EditorStyles.ColorTooltip;
            Vector2 rectSize = tooltipStyle.CalcSize(new GUIContent(tooltip));
            Rect labelRect = new(
                mousePos.x + EditorGUIUtility.singleLineHeight / 1.5f,
                mousePos.y + EditorGUIUtility.singleLineHeight / 1.5f,
                rectSize.x + 1f,
                rectSize.y);

            GUI.Label(labelRect, tooltip, tooltipStyle);
        }

        private static string FormatColorTooltip(ParentNode node, Color color)
        {
            bool[] previewChannels = node.GetPreviewChannels();
            int activeChannels = node.GetActiveChannels();
            int usedChannels = 0;
            StringBuilder labelText = new();
            for (int i = 0; i < activeChannels; i++)
            {
                if (!previewChannels[i])
                {
                    continue;
                }

                if (usedChannels > 0)
                {
                    labelText.AppendLine();
                }

                string colorPrefix = _colorPrefixes[i];
                string colorValue = color[i].ToString(CultureInfo.InvariantCulture);
                labelText.Append(colorPrefix).Append(": ").Append(colorValue);
                usedChannels++;
            }

            return usedChannels == 0 ? null : labelText.ToString();
        }

        #endregion Tooltip Methods
    }
}
