using System.Collections.Generic;
using Tanks.Client.Entities;
using Tanks.Shared.Items.Behaviours;
using UnityEngine.Rendering.Universal;

namespace Tanks.Client.Items.Behaviours.OnPickup
{
    [ItemBehaviour("like-a-diamond")]
    public sealed class LikeADiamondBehaviour : ItemBehaviourBase
    {
        private readonly Dictionary<Light2D, float> _lights =
            new Dictionary<Light2D, float>();
        public override void OnPickup()
        {
            IEntityRenderer renderer = Owner.Entity.Require<IEntityRenderer>();
            if (renderer == null) return;

            foreach (Light2D light in renderer.GetAllLights())
            {
                if (light == false) continue;
                _lights[light] = light.intensity;
                light.intensity = light.intensity * 15 + 5;
            }
        }

        public override void OnDestroy()
        {
            foreach ((Light2D light, float intensity) in _lights)
            {
                if (light) light.intensity = intensity;
            }

            _lights.Clear();
        }
    }
}
