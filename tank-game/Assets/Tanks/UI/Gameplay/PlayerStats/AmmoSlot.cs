using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.PlayerStats
{
    internal sealed class AmmoSlot
    {
        public AmmoSlot(VisualElement fill, bool filled)
        {
            _fill = fill;

            _width = filled ? 100 : 0;
            _targetWidth = _width;

            _fill.style.width = Length.Percent(_width);
        }

        private const float Duration = 0.12f;

        private readonly VisualElement _fill;
        private float _width;
        private float _startWidth;
        private float _targetWidth;
        private float _elapsed;

        public void SetFilled(bool filled)
        {
            float target = filled ? 100 : 0;

            if (_targetWidth == target) return;

            _startWidth = _width;
            _targetWidth = target;
            _elapsed = 0;
        }

        public void Tick(float deltaTime)
        {
            if (_width == _targetWidth) return;

            _elapsed += deltaTime;

            float t = Mathf.Clamp01(_elapsed / Duration);
            float eased = 1 - (1 - t) * (1 - t) * (1 - t);

            _width = Mathf.Lerp(_startWidth, _targetWidth, eased);

            _fill.style.width = Length.Percent(_width);
        }
    }
}
