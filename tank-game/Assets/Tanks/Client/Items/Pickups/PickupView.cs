using Tanks.Shared;
using Tanks.Shared.Adapters;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tanks.Client.Items.Pickups
{
    public sealed class PickupView :
        NetworkComponent<IPickupBehaviour>,
        INetworkMessageHandler<PickupSpawned>
    {
        public PickupView(IItemDatabase sharedDatabase, IClientItemDatabase clientDatabase)
        {
            _sharedDatabase = sharedDatabase;
            _clientDatabase = clientDatabase;
        }

        public SpriteRenderer IconRenderer { get; private set; }
        public Light2D GlowRenderer { get; private set; }

        public ITransform IconTransform { get; private set; }
        public ITransform GlowTransform { get; private set; }

        private readonly IItemDatabase _sharedDatabase;
        private readonly IClientItemDatabase _clientDatabase;
        private float _elapsedSinceReset;

        public void Handle(PickupSpawned message)
        {
            IItemConfig sharedConfig = _sharedDatabase.Get(message.ItemId);
            IClientItemConfig clientConfig = _clientDatabase.Get(message.ItemId);

            if (IconRenderer.sharedMaterial != clientConfig.IconMaterial)
            {
                IconRenderer.sharedMaterial = clientConfig.IconMaterial;
            }

            float g = sharedConfig.Tier is ItemTier.Unstable ? 1 : 0;

            GlowRenderer.color = clientConfig.AccentColor;
            IconRenderer.color = new Color(0, g, 1, 1);
            IconRenderer.sprite = clientConfig.Icon;

            _elapsedSinceReset = 0;
        }

        protected override void OnInitialize()
        {
            PickupVisualSetup.Setup(out var iconRenderer, out var glowRenderer);

            IconRenderer = iconRenderer;
            GlowRenderer = glowRenderer;

            IconTransform = new UnityTransform(IconRenderer.transform);
            GlowTransform = new UnityTransform(GlowRenderer.transform);

            IconTransform.SetParent(Transform, keepWorldPosition: false);
            GlowTransform.SetParent(Transform, keepWorldPosition: false);

            Behaviour.RegisterMessageHandler(this);
            OnDisable();
        }

        protected override void OnEnable()
        {
            IconRenderer.gameObject.SetActive(true);
            GlowRenderer.gameObject.SetActive(true);
        }

        protected override void OnDisable()
        {
            if (IconRenderer) IconRenderer.gameObject.SetActive(false);
            if (GlowRenderer) GlowRenderer.gameObject.SetActive(false);
        }

        protected override void OnLateUpdate(float deltaTime)
        {
            Color current = IconRenderer.color;
            if (current.r >= 1) return;

            _elapsedSinceReset += deltaTime;
            float alpha = math.saturate(_elapsedSinceReset);
            current.r = alpha;

            IconRenderer.color = current;
            GlowRenderer.intensity = math.lerp(8, 4, alpha);
        }
    }
}
