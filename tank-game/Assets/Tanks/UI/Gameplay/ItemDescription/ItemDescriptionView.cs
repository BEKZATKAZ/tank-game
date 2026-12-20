using NaughtyAttributes;
using Tanks.Client.Effects;
using Tanks.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.ItemDescription
{
    public sealed class ItemDescriptionView : ViewBase<ItemDescriptionViewModel>
    {
        [Required]
        [Expandable]
        [SerializeField]
        private EffectListConfig _effectsConfig;

        private VisualElement _container;
        private VisualElement _fill;
        private VisualElement _icon;
        private Label _name;
        private Label _category;
        private Label _description;
        private Label _tier;

        protected override VisualElement GetRootElement() => _container;

        protected override void Initialize(VisualElement root)
        {
            _container = root.Q("ItemDescriptionContainer");
            _fill = _container.Q("Fill");
            _icon = root.Q("ItemIcon");
            _name = _container.Q<Label>("ItemName");
            _category = _container.Q<Label>("ItemCategory");
            _description = _container.Q<Label>("ItemDescription");
            _tier = _container.Q<Label>("ItemTier");
        }

        private void LateUpdate()
        {
            ViewModel?.RefreshClosestPickup();
        }

        protected override void Bind(ItemDescriptionViewModel viewModel)
        {
            viewModel.SetConfig(_effectsConfig);

            viewModel.Name.Bind(x => _name.text = x);
            viewModel.CategoryName.Bind(x => _category.text = x);
            viewModel.Description.Bind(x => _description.text = x);
            viewModel.TierName.Bind(x => _tier.text = x);

            viewModel.AccentColor.Bind(x =>
            {
                _category.style.color = x;
                _tier.style.color = x;
                _fill.SetSpriteBorderColor(x);
            });

            viewModel.Icon.Bind(x => _icon.style.backgroundImage = new StyleBackground(x));
            viewModel.Opacity.Bind(x => _container.style.opacity = x);
        }
    }
}
