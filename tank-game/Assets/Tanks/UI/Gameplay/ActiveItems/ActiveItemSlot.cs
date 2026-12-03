using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.ActiveItems
{
    [UxmlElement]
    public sealed partial class ActiveItemSlot : VisualElement
    {
        public ActiveItemSlot()
        {
            _icon = new VisualElement()
            {
                name = "Icon",
                pickingMode = PickingMode.Ignore
            };

            _slotNumber = new Label("1")
            {
                name = "SlotNumber",
                pickingMode = PickingMode.Ignore
            };

            _remainingTime = new Label("")
            {
                name = "RemainingTime",
                pickingMode = PickingMode.Ignore
            };

            _remainingTime.style.display = DisplayStyle.None;

            _icon.AddToClassList("active-item__icon");
            _slotNumber.AddToClassList("active-item__slot-number");
            _remainingTime.AddToClassList("active-item__remaining-time");

            Add(_icon);
            Add(_remainingTime);
            Add(_slotNumber);
            AddToClassList("active-item");
        }

        [UxmlAttribute]
        [CreateProperty]
        public int SlotNumber
        {
            get => _slotNumberValue;
            set
            {
                if (_slotNumberValue == value) return;

                _slotNumberValue = value;
                _slotNumber.text = value.ToString();

                NotifyPropertyChanged(nameof(SlotNumber));
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public int RemainingTime
        {
            get => _remainingTimeValue;
            set
            {
                if (_remainingTimeValue == value) return;

                _remainingTimeValue = value;
                _remainingTime.style.display = value <= 0 ? DisplayStyle.None : DisplayStyle.Flex;
                _remainingTime.text = value.ToString();

                NotifyPropertyChanged(nameof(RemainingTime));
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public Sprite Icon
        {
            get => _icon.style.backgroundImage.value.sprite;
            set
            {
                if (_icon.style.backgroundImage.value.sprite == value) return;

                _icon.style.backgroundImage = new StyleBackground(value);

                NotifyPropertyChanged(nameof(Icon));
            }
        }

        private readonly Label _slotNumber;
        private readonly Label _remainingTime;
        private readonly VisualElement _icon;

        private int _slotNumberValue = 1;
        private int _remainingTimeValue;
    }
}
