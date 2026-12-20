using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.UIElements;

namespace Tanks.UI.Menus.Settings.Elements
{
    public static class BindingLabels
    {
        public static void Bind(VisualElement element, string property, string key)
        {
            element.SetBinding(property, new LocalizedString("Menus", "menu.settings." + key));
        }

        public static LocalizedString Display(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return new LocalizedString("Menus", "menu.settings.unassigned");
            }

            return new LocalizedString("Menus", "menu.settings.binding-name")
            {
                ["value"] = new StringVariable
                {
                    Value = InputControlPath.ToHumanReadableString(path,
                        InputControlPath.HumanReadableStringOptions.OmitDevice)
                }
            };
        }
    }
}
