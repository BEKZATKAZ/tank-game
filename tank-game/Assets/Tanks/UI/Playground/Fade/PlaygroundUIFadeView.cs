using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Playground.Fade
{
    public sealed class PlaygroundUIFadeView : ViewBase<PlaygroundFadeViewModel>
    {
        private VisualElement _root;

        protected override VisualElement GetRootElement() => _root;

        protected override void Initialize(VisualElement root)
        {
            _root = root;
        }

        private void LateUpdate()
        {
            float current = _root.style.opacity.value;
            float target = (ViewModel?.Visible.Value ?? false) ? 1 : 0;
            _root.style.opacity = Mathf.MoveTowards(current, target, Time.deltaTime * 2);
        }
    }
}
