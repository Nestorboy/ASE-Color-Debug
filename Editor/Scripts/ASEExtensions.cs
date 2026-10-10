using AmplifyShaderEditor;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Nessie.ASE.Editor
{
    public static class ASEExtensions
    {
        private const string PREVIEW_RECT = "m_previewRect";
        private const string PREVIEW_CHANNELS = "m_previewChannels";
        private const string DRAW_PREVIEW = "m_drawPreview";

        private static readonly Type _parentNodeType = typeof(ParentNode);
        private static readonly FieldInfo _previewRectField = _parentNodeType.GetField(PREVIEW_RECT, ReflectionUtils.PRIVATE);
        private static readonly FieldInfo _previewChannelsField = _parentNodeType.GetField(PREVIEW_CHANNELS, ReflectionUtils.PRIVATE);
        private static readonly FieldInfo _drawPreviewField = _parentNodeType.GetField(DRAW_PREVIEW, ReflectionUtils.PRIVATE);

        public static ParentNode GetActiveNode(Vector2 mousePos, List<ParentNode> nodes)
        {
            int nodeCount = nodes.Count;
            for (int i = nodeCount - 1; i >= 0; i--)
            {
                ParentNode node = nodes[i];
                if (!node.IsVisible || node.IsMoving)
                {
                    continue;
                }

                if (node.GlobalPosition.Contains(mousePos))
                {
                    return node;
                }
            }

            return null;
        }

        public static Rect GetPreviewRect(this ParentNode node) => (Rect)_previewRectField.GetValue(node);

        public static bool[] GetPreviewChannels(this ParentNode node) => (bool[])_previewChannelsField.GetValue(node);

        public static int GetActiveChannels(this ParentNode node)
        {
            return node.OutputPorts[0].DataType switch
            {
                WirePortDataType.FLOAT => 1,
                WirePortDataType.FLOAT2 => 2,
                WirePortDataType.COLOR or
                    WirePortDataType.FLOAT4 or
                    WirePortDataType.SAMPLER1D or
                    WirePortDataType.SAMPLER2D or
                    WirePortDataType.SAMPLER3D or
                    WirePortDataType.SAMPLERCUBE or
                    WirePortDataType.SAMPLER2DARRAY => 4,
                _ => 3,
            };
        }

        public static bool IsPreviewVisible(this ParentNode node)
        {
            if (!node.ShowPreview && !node.ContainerGraph.ParentWindow.GlobalPreview)
            {
                return false;
            }

            if (node is TexturePropertyNode textureNode)
            {
                return textureNode.IsValid;
            }

            return (bool)_drawPreviewField.GetValue(node);
        }
    }
}
