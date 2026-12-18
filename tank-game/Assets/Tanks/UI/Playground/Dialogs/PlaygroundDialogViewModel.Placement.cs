using Tanks.Client.Rendering;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Playground.Dialogs
{
    public sealed partial class PlaygroundDialogViewModel
    {
        private const float EDGE_PADDING = 12;
        private const float POINTER_GAP = 7;

        public bool TryGetDialogPlacement(
            ICamera camera,
            float2? worldAnchor,
            float2 panelSize,
            float2 boxSize,
            out float2 position,
            out float pointerX)
        {
            position = default;
            pointerX = 0;

            if (camera == null || worldAnchor.HasValue == false ||
                boxSize.x <= 0 || boxSize.y <= 0 ||
                float.IsNaN(boxSize.x) || float.IsNaN(boxSize.y))
            {
                return false;
            }

            float2 world = worldAnchor.Value;
            float2 viewport = camera.WorldToRenderedViewportPoint(world);

            Rect rect = camera.ViewportRect;
            float2 anchor = new float2(
                (rect.x + viewport.x * rect.width) * panelSize.x,
                (1 - rect.y - viewport.y * rect.height) * panelSize.y);

            float maxX = math.max(EDGE_PADDING, panelSize.x - boxSize.x - EDGE_PADDING);
            float maxY = math.max(EDGE_PADDING, panelSize.y - boxSize.y - EDGE_PADDING);
            float x = math.clamp(anchor.x - boxSize.x / 2, EDGE_PADDING, maxX);
            float y = math.clamp(anchor.y - boxSize.y - POINTER_GAP, EDGE_PADDING, maxY);

            position = new float2(x, y);
            pointerX = math.clamp(
                anchor.x - x - POINTER_GAP, POINTER_GAP, boxSize.x - 3 * POINTER_GAP);

            return true;
        }
    }
}
