using UnityEngine;

namespace Tanks.UI.Gameplay.ActiveItems
{
    public readonly struct ActiveItemSlotState
    {
        public ActiveItemSlotState(Sprite icon, int seconds, bool selected)
        {
            Icon = icon;
            Seconds = seconds;
            Selected = selected;
        }

        public Sprite Icon { get; }
        public int Seconds { get; }
        public bool Selected { get; }

        internal bool Matches(ActiveItemSlotState other)
        {
            return Icon == other.Icon && Seconds == other.Seconds
                && Selected == other.Selected;
        }
    }
}
