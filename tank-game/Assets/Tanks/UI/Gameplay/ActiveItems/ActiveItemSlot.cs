using LitMotion;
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
            RegisterCallback<DetachFromPanelEvent>(_ => CancelCooldownFailure());
        }

        private const float FAILURE_DURATION = 0.3f;
        private static readonly Color FailureColor = new Color(1, 0.35f, 0.25f);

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

                _remainingTime.style.display = value <= 0
                    ? DisplayStyle.None
                    : DisplayStyle.Flex;

                _remainingTime.text = value.ToString();

                if (value <= 0) CancelCooldownFailure();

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
                CancelCooldownFailure();

                NotifyPropertyChanged(nameof(Icon));
            }
        }

        private readonly Label _slotNumber;
        private readonly Label _remainingTime;
        private readonly VisualElement _icon;

        private MotionHandle _failureMotion;
        private Color _countdownColor;
        private int _slotNumberValue = 1;
        private int _remainingTimeValue;

        public void PlayCooldownFailure()
        {
            if (_remainingTimeValue <= 0 || panel is null) return;

            if (_failureMotion.TryCancel() == false)
                _countdownColor = _remainingTime.resolvedStyle.color;

            _failureMotion = LMotion.Create(0f, 1f, FAILURE_DURATION)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(ResetCooldownFailure)
                .Bind(AnimateCooldownFailure);
        }

        private void AnimateCooldownFailure(float progress)
        {
            float offset = Mathf.Sin(progress * Mathf.PI * 4) * (1 - progress) * 5;
            float pulse = Mathf.Min(progress * 10, (1 - progress) / 0.9f);

            style.translate = new Translate(offset, 0);
            _remainingTime.style.color = Color.Lerp(
                _countdownColor, FailureColor, pulse);
        }

        private void CancelCooldownFailure()
        {
            _failureMotion.TryCancel();
            ResetCooldownFailure();
        }

        private void ResetCooldownFailure()
        {
            style.translate = StyleKeyword.Null;
            _remainingTime.style.color = StyleKeyword.Null;
        }
    }
}
