using Tanks.Client.Input;
using Tanks.Client.Input.Bindings;

namespace Tanks.UI.Gameplay.Input
{
    public struct UIGameplayInput
    {
        public bool DialogueSkip;
        public bool Pause;
        public bool GameStatsOpen;
        public bool PreviousSpectatorTarget;
        public bool NextSpectatorTarget;
    }

    public sealed class UIGameplayInputService : InputServiceBase<UIGameplayInput>
    {
        public UIGameplayInputService(IControlBindingService bindings = null) : base(bindings) { }

        public override UIGameplayInput Read()
        {
            if (IsEnabled == false) return default;

            Controls.UIActions ui = Controls.UI;

            return new UIGameplayInput
            {
                DialogueSkip = ui.DialogueSkip.WasPressedThisFrame(),
                Pause = ui.Pause.WasPressedThisFrame(),
                GameStatsOpen = ui.GameStats.IsPressed(),
                PreviousSpectatorTarget = ui.PreviousSpectatorTarget.WasPressedThisFrame(),
                NextSpectatorTarget = ui.NextSpectatorTarget.WasPressedThisFrame()
            };
        }
    }
}
