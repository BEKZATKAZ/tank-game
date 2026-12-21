using Tanks.Shared;
using Tanks.Shared.Adapters;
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
        public PickupView(IClientItemDatabase database)
        {
            _database = database;
        }

        public SpriteRenderer IconRenderer { get; private set; }
        public Light2D GlowRenderer { get; private set; }

        public ITransform IconTransform { get; private set; }
        public ITransform GlowTransform { get; private set; }

        private readonly IClientItemDatabase _database;
        private float _elapsedSinceReset;

        public void Handle(PickupSpawned message)
        {
            IClientItemConfig config = _database.Get(message.ItemId);

            if (IconRenderer.sharedMaterial != config.IconMaterial)
            {
                IconRenderer.sharedMaterial = config.IconMaterial;
            }

            GlowRenderer.color = config.AccentColor;
            IconRenderer.sprite = config.Icon;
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

        protected override void OnUpdate(float deltaTime)
        {
            _elapsedSinceReset += deltaTime;
            float alpha = math.saturate(_elapsedSinceReset);

            IconRenderer.color = new Color(alpha, 1, 1, 1);
            GlowRenderer.intensity = math.lerp(8, 4, alpha);
        }
    }
}
