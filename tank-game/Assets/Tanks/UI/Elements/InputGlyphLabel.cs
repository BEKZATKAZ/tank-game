using System.Collections.Generic;
using System.Text.RegularExpressions;
using Tanks.Client.Input.Glyphs;
using Unity.Properties;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Tanks.UI.Elements
{
    [UxmlElement]
    public sealed partial class InputGlyphLabel : VisualElement
    {
        public InputGlyphLabel()
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            pickingMode = PickingMode.Ignore;
        }

        public InputGlyphLabel(
            string format,
            IInputBindingDisplaySource bindings,
            float glyphSize = 32) : this()
        {
            _bindings = bindings;
            _glyphSize = glyphSize;
            Format = format;
        }

        [UxmlAttribute, CreateProperty]
        public string Format
        {
            get => _format;
            set
            {
                if (_format == value) return;

                _format = value;
                Rebuild();
                NotifyPropertyChanged(nameof(Format));
            }
        }

        [UxmlAttribute]
        public float GlyphSize
        {
            get => _glyphSize;
            set
            {
                if (_glyphSize == value) return;
                _glyphSize = value;
                Rebuild();
            }
        }

        [UxmlAttribute]
        public float GlyphMargin
        {
            get => _glyphMargin;
            set
            {
                if (_glyphMargin == value) return;
                _glyphMargin = value;
                Rebuild();
            }
        }

        public void SetBindingDisplaySource(IInputBindingDisplaySource bindings)
        {
            if (_bindings == bindings) return;
            _bindings = bindings;
            Rebuild();
        }

        private void Rebuild()
        {
            Clear();
            _glyphs.Clear();

            string format = _format;
            if (string.IsNullOrEmpty(format)) return;

            int textStart = 0;

            foreach (Match token in _bindingToken.Matches(format))
            {
                AddText(format[textStart..token.Index]);

                Label glyph = new Label { pickingMode = PickingMode.Ignore };

                glyph.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                glyph.style.backgroundRepeat = new BackgroundRepeat(
                    Repeat.NoRepeat, Repeat.NoRepeat);

                glyph.style.backgroundPositionX = new BackgroundPosition(
                    BackgroundPositionKeyword.Center);

                glyph.style.backgroundPositionY = new BackgroundPosition(
                    BackgroundPositionKeyword.Center);

                glyph.style.unityBackgroundImageTintColor = Color.white;
                glyph.style.flexShrink = 0;
                glyph.style.marginLeft = _glyphMargin;
                glyph.style.marginRight = _glyphMargin;

                Add(glyph);
                _glyphs.Add((token.Groups[1].Value, glyph));
                textStart = token.Index + token.Length;
            }

            AddText(format[textStart..]);
            Refresh();
        }

        private static readonly Regex _bindingToken = new Regex(@"\{binding:([^{}]+/[^{}]+)\}");
        private static InputGlyphDatabase _database;

        private readonly List<(string Action, Label Label)> _glyphs = new();
        private IInputBindingDisplaySource _bindings;
        private string _format;
        private float _glyphSize = 32;
        private float _glyphMargin = 8;

        public void Refresh()
        {
            if (_bindings is null || _glyphs.Count == 0) return;

            if (_database == false)
            {
                _database = Resources.Load<InputGlyphDatabase>("InputGlyphDatabase");
            }

            foreach ((string action, Label label) in _glyphs)
            {
                string path = _bindings.GetCurrentBindingPath(action);

                if (label.userData is string previous && previous == (path ?? "")) continue;

                Sprite sprite = InputGlyphResolver.Resolve(_database, path);
                string fallback = string.IsNullOrEmpty(path)
                    ? ""
                    : InputControlPath.ToHumanReadableString(
                        path, InputControlPath.HumanReadableStringOptions.OmitDevice);

                label.userData = path ?? "";
                label.tooltip = fallback;
                label.text = sprite != null ? "" : fallback;

                label.style.backgroundImage = sprite != null
                    ? new StyleBackground(sprite)
                    : StyleKeyword.None;

                StyleLength size = sprite != null
                    ? new StyleLength(_glyphSize)
                    : StyleKeyword.Auto;

                label.style.width = size;
                label.style.height = size;
            }
        }

        private void AddText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            Label label = new Label(text) { pickingMode = PickingMode.Ignore };

            label.AddToClassList("input-glyph-label__text");
            Add(label);
        }
    }
}
