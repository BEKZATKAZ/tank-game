using LitMotion;
using UnityEngine.UIElements;

namespace Tanks.UI.Playground.Title
{
    public sealed class PlaygroundTitleView : ViewBase<PlaygroundTitleViewModel>
    {
        private Label _label;
        private MotionHandle _fade;

        protected override VisualElement GetRootElement() => _label;

        protected override void Initialize(VisualElement root)
        {
            _label = root.Q<Label>("Title");
            _label.style.opacity = 0;
        }

        protected override void Bind(PlaygroundTitleViewModel viewModel)
        {
            viewModel.Title.Bind(OnTitleChanged);
        }

        protected override void Unbind(PlaygroundTitleViewModel viewModel)
        {
            viewModel.Title.Unbind(OnTitleChanged);
            _fade.TryCancel();
            _label.style.opacity = 0;
        }

        private void OnTitleChanged(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return;

            _fade.TryCancel();
            _label.text = title;
            _label.style.opacity = 1;

            _fade = LMotion.Create(1f, 0f, duration: 2.5f)
                .Bind(opacity => _label.style.opacity = opacity);
        }
    }
}
