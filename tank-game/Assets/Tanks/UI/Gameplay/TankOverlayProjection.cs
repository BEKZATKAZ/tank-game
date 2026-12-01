using Tanks.Client.Entities;
using Tanks.Client.Rendering;
using Tanks.Shared.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Gameplay
{
    public static class TankOverlayProjection
    {
        public static bool TryProject(
            IEntityBehaviour entity,
            ICamera camera,
            out Vector2 screenPosition)
        {
            screenPosition = default;
            if (camera == null) return false;

            IEntityRenderer renderer = entity.Require<IEntityRenderer>();
            if (renderer == null || HasEnabledSprite(renderer) == false) return false;

            float2 position = entity.Transform.WorldPosition;
            float2 viewport = camera.WorldToRenderedViewportPoint(position);
            if (IsOnScreen(viewport) == false) return false;

            position.y += entity.Size.y * 0.5f;
            viewport = camera.WorldToRenderedViewportPoint(position);
            if (IsOnScreen(viewport) == false) return false;

            Rect rect = camera.ViewportRect;
            screenPosition = new Vector2(
                rect.x + viewport.x * rect.width,
                1 - (rect.y + viewport.y * rect.height));

            return true;
        }

        private static bool HasEnabledSprite(IEntityRenderer renderer)
        {
            foreach (SpriteRenderer sprite in renderer.GetAllSpriteRenderers())
            {
                if (sprite.enabled) return true;
            }

            return false;
        }

        private static bool IsOnScreen(float2 position)
        {
            return math.all(math.isfinite(position)) &&
                math.all(position >= 0) && math.all(position <= 1);
        }
    }
}
