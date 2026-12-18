using System;
using Tanks.Audio;
using Tanks.Client.Input;
using Tanks.Client.Playground.Dialogs;
using Tanks.Localization;
using Tanks.Shared.Messaging;
using Tanks.UI.Gameplay.Input;
using Tanks.UI.Playground.ContextWindows;
using Tanks.Utils;

namespace Tanks.UI.Playground.Dialogs
{
    public sealed partial class PlaygroundDialogViewModel :
        IViewModel,
        IMessageHandler<DialogRequested>,
        IDisposable
    {
        public PlaygroundDialogViewModel(
            ILocalizationDatabase localization,
            IAudioFactory audioFactory,
            IMessageBus bus,
            IInputService<UIGameplayInput> uiInput,
            ContextWindowsViewModel contextWindows)
        {
            _localization = localization;
            _audioFactory = audioFactory;
            _bus = bus;
            _uiInput = uiInput;
            _contextWindows = contextWindows;

            _bus.RegisterHandler<DialogRequested>(this);
        }

        private const float CHARACTERS_PER_SECOND = 50;
        private const float DIALOGUE_LEAD_IN = 0.12f;

        public BindableProperty<string> Label { get; } = new();
        public BindableProperty<string> FullDialogueText { get; } = new();
        public BindableProperty<bool> CanSkip { get; } = new();

        private readonly ILocalizationDatabase _localization;
        private readonly IMessageBus _bus;
        private readonly IAudioFactory _audioFactory;
        private readonly IInputService<UIGameplayInput> _uiInput;
        private readonly ContextWindowsViewModel _contextWindows;

        private IAudioInstance _dialogueLoop;
        private DialogRequested _current;
        private int _visibleLength;
        private float _characterBudget;

        public void Dispose()
        {
            ClearDialogue();
            _bus.UnregisterHandler<DialogRequested>(this);
        }

        private void RequestNext()
        {
            DialogRequested current = _current;
            ClearDialogue();

            if (current.Behaviour == false) return;
            current.Behaviour.RequestNextServerRpc();
        }

        public void Handle(DialogRequested message, IMessageSender sender)
        {
            ClearDialogue();

            if (string.IsNullOrWhiteSpace(message.Key)) return;

            _current = message;
            _localization.TryGet("Playground", $"tutorial.prompt.{message.Key}", out var text);

            string dialogueText = text?.Get();

            FullDialogueText.Value = string.IsNullOrWhiteSpace(dialogueText)
                ? message.Key
                : dialogueText;
        }

        public void Tick(float deltaTime)
        {
            string dialogueText = FullDialogueText.Value;

            if (string.IsNullOrEmpty(dialogueText)) return;

            if (CanSkip.Value == false)
            {
                Reveal(dialogueText, deltaTime);
                return;
            }

            if (_contextWindows.IsOpen == false && _uiInput.Read().DialogueSkip)
            {
                RequestNext();
            }
        }

        private void Reveal(string dialogueText, float deltaTime)
        {
            _characterBudget += deltaTime * CHARACTERS_PER_SECOND;
            int previousLength = _visibleLength;
            float pause = 0;

            while (_characterBudget >= 1 && _visibleLength < dialogueText.Length)
            {
                pause = GetPunctuationPause(dialogueText, _visibleLength);

                _visibleLength++;
                _characterBudget -= 1 + pause * CHARACTERS_PER_SECOND;
            }

            if (_visibleLength != previousLength)
            {
                Label.Value = dialogueText[.._visibleLength];
            }

            bool finished = _visibleLength == dialogueText.Length;

            if (finished || (pause > 0 && _characterBudget < 1))
            {
                StopDialogueLoop();
            }
            else if (_visibleLength != previousLength && _dialogueLoop == null)
            {
                _dialogueLoop =
                    _audioFactory.CreateInstance("event:/UI/Tutorial/Dialogue_Loop");
                _dialogueLoop?.Play();
            }

            CanSkip.Value = finished;
        }

        private void StopDialogueLoop()
        {
            if (_dialogueLoop == null) return;

            _dialogueLoop.Stop(fadeOut: false);
            _dialogueLoop.Dispose();
            _dialogueLoop = null;
        }

        private void ClearDialogue()
        {
            StopDialogueLoop();

            _current = default;
            _visibleLength = 0;
            _characterBudget = -DIALOGUE_LEAD_IN * CHARACTERS_PER_SECOND;
            CanSkip.Value = false;
            Label.Value = "";
            FullDialogueText.Value = "";
        }

        public static float GetPunctuationPause(string text, int index)
        {
            if (text == null || index < 0 || index >= text.Length - 1 ||
                text[index + 1] != ' ')
            {
                return 0;
            }

            return text[index] switch
            {
                ',' => 0.15f,
                '.' or '?' or '!' => 0.3f,
                _ => 0
            };
        }
    }
}
