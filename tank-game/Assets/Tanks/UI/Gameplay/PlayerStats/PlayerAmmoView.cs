using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.PlayerStats
{
    public sealed class PlayerAmmoView : ViewBase<PlayerAmmoViewModel>
    {
        [SerializeField]
        private Gradient _ammoGradient = new Gradient
        {
            colorKeys = new[]
            {
                new GradientColorKey(Color.red, 0),
                new GradientColorKey(Color.yellow, 1f / 3),
                new GradientColorKey(Color.white, 0.5f),
                new GradientColorKey(Color.white, 1)
            },
            alphaKeys = new[]
            {
                new GradientAlphaKey(1, 0),
                new GradientAlphaKey(1, 1)
            }
        };

        private static readonly Color BackgroundColor = new Color32(64, 64, 64, 255);
        private static readonly Color EmptySlotColor = new Color32(32, 32, 32, 255);
        private static readonly Color FillColor = new Color32(128, 128, 128, 255);

        private const float PulseDuration = 0.8f;

        private VisualElement _root;
        private VisualElement _slotContainer;
        private Label _spectatorName;
        private readonly List<AmmoSlot> _slots = new List<AmmoSlot>();
        private Color _backgroundColor;
        private bool _isPulsing;
        private float _pulseElapsed;

        protected override VisualElement GetRootElement() => _root;

        protected override void Initialize(VisualElement root)
        {
            _root = root.Q("PlayerAmmo");
            _slotContainer = _root.Q("PlayerAmmoSlots");
            _spectatorName = _root.Q<Label>("PlayerAmmoName");
        }

        protected override void Bind(PlayerAmmoViewModel viewModel)
        {
            _slotContainer.Clear();
            _slots.Clear();

            ResetPulse();

            viewModel.Ammo.Bind(UpdateAmmo);
        }

        protected override void Unbind(PlayerAmmoViewModel viewModel)
        {
            viewModel.Ammo.Unbind(UpdateAmmo);

            _root.style.visibility = Visibility.Hidden;
            ResetPulse();
        }

        private void UpdateAmmo((ushort Current, ushort Max) ammo)
        {
            if (_slots.Count != ammo.Max)
            {
                _slotContainer.Clear();
                _slots.Clear();

                ResetPulse();

                for (int i = 0; i < ammo.Max; i++)
                {
                    VisualElement slot = new VisualElement
                    {
                        pickingMode = PickingMode.Ignore
                    };

                    slot.AddToClassList("player-ammo__slot");
                    slot.style.marginRight = i < ammo.Max - 1 ? 2 : 0;

                    VisualElement fill = new VisualElement
                    {
                        pickingMode = PickingMode.Ignore
                    };

                    fill.AddToClassList("player-ammo__fill");

                    slot.Add(fill);

                    _slots.Add(new AmmoSlot(fill, i < ammo.Current));
                    _slotContainer.Add(slot);
                }
            }

            float ratio = ammo.Max > 0 ? Mathf.Clamp01((float)ammo.Current / ammo.Max) : 0;
            Color tint = _ammoGradient.Evaluate(ratio);

            _backgroundColor = BackgroundColor * tint;
            _slotContainer.style.backgroundColor = _backgroundColor;

            bool isEmpty = ammo.Max > 0 && ammo.Current == 0;

            if (_isPulsing != isEmpty)
            {
                _pulseElapsed = 0;
                _isPulsing = isEmpty;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                _slotContainer[i].style.backgroundColor = EmptySlotColor * tint;
                _slotContainer[i][0].style.backgroundColor = FillColor * tint;

                _slots[i].SetFilled(i < ammo.Current);
            }
        }

        private void LateUpdate()
        {
            if (ViewModel == null || _root.panel == null) return;

            ViewModel.Update();
            UpdateOverlay();

            TickPulse(Time.unscaledDeltaTime);

            foreach (AmmoSlot slot in _slots)
            {
                slot.Tick(Time.unscaledDeltaTime);
            }
        }

        private void UpdateOverlay()
        {
            if (ViewModel.ScreenPosition is not Vector2 position)
            {
                _root.style.visibility = Visibility.Hidden;
                return;
            }

            Vector2 screen = Vector2.Scale(
                position, new Vector2(Screen.width, Screen.height));

            Vector2 panel = RuntimePanelUtils.ScreenToPanel(_root.panel, screen);
            Vector2 local = _root.parent.WorldToLocal(panel);
            string name = ViewModel.SpectatorName;

            if (_spectatorName.text != name) _spectatorName.text = name;

            _spectatorName.style.display = name.Length > 0
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            _root.style.left = local.x;
            _root.style.top = local.y;
            _root.style.visibility = Visibility.Visible;
        }

        private void ResetPulse()
        {
            _isPulsing = false;
            _pulseElapsed = 0;

            _slotContainer.style.backgroundColor = _backgroundColor;
        }

        private void TickPulse(float deltaTime)
        {
            if (_isPulsing == false) return;

            _pulseElapsed = Mathf.Repeat(_pulseElapsed + deltaTime, PulseDuration);

            float phase = _pulseElapsed / PulseDuration * Mathf.PI * 2;
            float intensity = 0.5f - 0.5f * Mathf.Cos(phase);

            Color color = Color.Lerp(_backgroundColor, _ammoGradient.Evaluate(0), intensity);
            color.a = _backgroundColor.a;

            _slotContainer.style.backgroundColor = color;
        }
    }
}
