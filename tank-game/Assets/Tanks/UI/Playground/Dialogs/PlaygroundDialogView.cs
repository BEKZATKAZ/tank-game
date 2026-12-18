using Tanks.Client.Input.Glyphs;
using Tanks.Client.Rendering;
using Tanks.UI.Elements;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Tanks.UI.Playground.Dialogs
{
    public sealed class PlaygroundDialogView : ViewBase<PlaygroundDialogViewModel>
    {
        private const float CONTINUE_FADE_SECONDS = 0.75f;

        [SerializeField] private Transform _guide;
        [SerializeField] private float _dialogHeight = 0.6f;

        [Inject] private readonly ICameraMainService _cameraMain;
        [Inject] private readonly IInputBindingDisplaySource _bindings;

        private VisualElement _panel;
        private VisualElement _root;
        private VisualElement _dialogue;
        private VisualElement _pointer;

        private Label _dialogueMeasure;
        private Label _label;
        private VisualElement _dialogueFooter;
        private InputGlyphLabel _continueLabel;
        private float? _continueShownAt;

        protected override VisualElement GetRootElement() => _root;

        protected override void Initialize(VisualElement root)
        {
            _panel = root;
            _root = root.Q("Dialogs");
            _dialogue = _root.Q("Dialogue");
            _pointer = _dialogue.Q("DialoguePointer");
            _dialogueMeasure = _dialogue.Q<Label>("DialogueMeasure");
            _label = _dialogue.Q<Label>("DialogueText");
            _dialogueFooter = _dialogue.Q("DialogueFooter");
            _continueLabel = _dialogueFooter.Q<InputGlyphLabel>();
        }

        protected override void Bind(PlaygroundDialogViewModel viewModel)
        {
            _continueLabel.SetBindingDisplaySource(_bindings);
            viewModel.FullDialogueText.Bind(OnFullDialogueTextChanged);
            viewModel.Label.Bind(OnDialogueTextChanged);
            viewModel.CanSkip.Bind(OnCanSkipChanged);
        }

        protected override void Unbind(PlaygroundDialogViewModel viewModel)
        {
            viewModel.FullDialogueText.Unbind(OnFullDialogueTextChanged);
            viewModel.Label.Unbind(OnDialogueTextChanged);
            viewModel.CanSkip.Unbind(OnCanSkipChanged);

            OnDialogueTextChanged(null);
            OnFullDialogueTextChanged(null);
            OnCanSkipChanged(false);
        }

        private void OnDialogueTextChanged(string value)
        {
            _label.text = value;
        }

        private void OnFullDialogueTextChanged(string value)
        {
            _dialogueMeasure.text = value;
            _dialogue.style.display = string.IsNullOrEmpty(value)
                ? DisplayStyle.None
                : DisplayStyle.Flex;
        }

        private void OnCanSkipChanged(bool canSkip)
        {
            _continueShownAt = null;
            _dialogueFooter.style.opacity = 0;

            if (canSkip) _continueLabel.Refresh();
        }

        protected override void Update()
        {
            base.Update();
            ViewModel?.Tick(Time.deltaTime);
        }

        private void LateUpdate()
        {
            PlaygroundDialogViewModel viewModel = ViewModel;

            if (viewModel == null ||
                string.IsNullOrEmpty(viewModel.FullDialogueText.Value))
            {
                return;
            }

            float2? worldAnchor = _guide == false
                ? null
                : (Vector2)_guide.position + Vector2.up * _dialogHeight;

            bool visible = viewModel.TryGetDialogPlacement(
                _cameraMain?.Get(), worldAnchor, _panel.contentRect.size,
                _dialogue.layout.size, out float2 position, out float pointerX);

            _dialogue.style.visibility = visible
                ? Visibility.Visible
                : Visibility.Hidden;

            if (visible == false) return;

            if (viewModel.CanSkip.Value) UpdateContinueFooter();

            _dialogue.style.left = position.x;
            _dialogue.style.top = position.y;
            _pointer.style.left = pointerX;
        }

        private void UpdateContinueFooter()
        {
            _continueLabel.Refresh();
            _continueShownAt ??= Time.time;

            float elapsed = Time.time - _continueShownAt.Value;
            _dialogueFooter.style.opacity = math.saturate(elapsed / CONTINUE_FADE_SECONDS);
        }
    }
}
