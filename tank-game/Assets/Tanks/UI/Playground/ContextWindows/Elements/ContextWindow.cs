using System;
using System.Collections.Generic;
using Tanks.UI.Elements;
using Tanks.UI.Menus;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace Tanks.UI.Playground.ContextWindows.Elements
{
    [UxmlElement]
    public sealed partial class ContextWindow : VisualElement
    {
        public ContextWindow()
        {
            VisualElement container = new VisualElement
            {
                name = "Container",
                pickingMode = PickingMode.Ignore
            };

            _header = new Label
            {
                name = "Header",
                pickingMode = PickingMode.Ignore
            };

            _columnViews = new VisualElement
            {
                name = "Images",
                pickingMode = PickingMode.Ignore
            };

            _header.AddToClassList("context-window__header");
            _columnViews.AddToClassList("context-window__columns");

            container.AddToClassList("context-window__container");
            container.Add(_header);
            container.Add(_columnViews);

            Add(container);
            AddToClassList("context-window");
            RegisterCallback<AttachToPanelEvent>(_ => StartVideos());
            RegisterCallback<DetachFromPanelEvent>(_ => Hide());
        }

        [UxmlAttribute, CreateProperty]
        public ContextWindowType Type { get; set; }

        [UxmlAttribute, CreateProperty]
        public string Header
        {
            get => _header.text;
            set
            {
                _header.text = value;
                NotifyPropertyChanged(nameof(Header));
            }
        }

        [UxmlObjectReference, CreateProperty]
        public List<ContextColumn> Columns
        {
            get => _columns ?? new();
            set
            {
                _columns = value;
                OnColumnsChanged();
                NotifyPropertyChanged(nameof(Columns));
            }
        }

        private readonly Dictionary<VisualElement, VideoPlayer> _videoPlayers = new();
        private readonly Label _header;
        private readonly VisualElement _columnViews;
        private List<ContextColumn> _columns;
        private bool _isOpen;

        public event Action Closed;

        public event Action<string> ButtonSelected;

        public void Show()
        {
            _isOpen = true;
            style.display = DisplayStyle.Flex;
            StartVideos();
        }

        public void Hide()
        {
            bool wasVisible = _isOpen;

            _isOpen = false;
            style.display = DisplayStyle.None;
            try
            {
                StopVideos();
            }
            finally
            {
                if (wasVisible) Closed?.Invoke();
            }
        }

        private void OnColumnsChanged()
        {
            StopVideos();
            _columnViews.Clear();

            if (_columns == null) return;

            foreach (ContextColumn column in _columns)
            {
                Button button = new CustomButton
                {
                    name = "Button"
                };

                Label description = new Label
                {
                    name = "Description",
                    pickingMode = PickingMode.Ignore
                };

                VisualElement image = new VisualElement
                {
                    name = "Image",
                    pickingMode = PickingMode.Ignore
                };

                VisualElement root = new VisualElement
                {
                    name = "Column",
                    pickingMode = PickingMode.Ignore
                };

                description.AddToClassList("context-window__column-description");
                button.AddToClassList("context-window__column-button");
                image.AddToClassList("context-window__column-image");
                root.AddToClassList("context-window__column");

                root.Add(image);
                root.Add(description);
                root.Add(button);
                root.AddManipulator(new MenuHighlightManipulator());

                button.clicked += () =>
                {
                    ButtonSelected?.Invoke(column.ButtonKey);
                    Hide();
                };
                image.style.display = DisplayStyle.None;

                if (column.Image)
                {
                    image.style.display = DisplayStyle.Flex;
                    image.style.backgroundImage = new StyleBackground(column.Image);
                    image.style.aspectRatio = (float)column.Image.width / column.Image.height;
                }
                else if (column.Video)
                {
                    image.style.aspectRatio =
                        (float)column.Video.width / column.Video.height;
                }

                BindText(description, column.DescriptionKey);
                BindText(button, column.ButtonKey);
                _columnViews.Add(root);
            }

            StartVideos();
        }

        private static void BindText(TextElement element, string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;

            LocalizedString text = new LocalizedString(
                "Playground", $"tutorial.context.{key}");

            element.SetBinding(nameof(TextElement.text), text);
        }

        private void StartVideos()
        {
            if (Application.isPlaying == false || panel == null || _columns == null ||
                _isOpen == false || _videoPlayers.Count > 0)
            {
                return;
            }

            for (int i = 0; i < _columnViews.childCount; i++)
            {
                ContextColumn column = _columns[i];

                if (column.Image || column.Video == false) continue;

                VisualElement image = _columnViews[i].Q("Image");
                VideoClip clip = column.Video;
                GameObject playerObject = new GameObject($"{clip.name} player");
                VideoPlayer player = playerObject.AddComponent<VideoPlayer>();

                player.renderMode = VideoRenderMode.RenderTexture;
                player.playOnAwake = false;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.isLooping = true;
                player.clip = clip;
                player.targetTexture = new RenderTexture(
                    (int)clip.width, (int)clip.height, 0);

                _videoPlayers.Add(image, player);

                image.style.backgroundImage =
                    Background.FromRenderTexture(player.targetTexture);

                image.style.display = DisplayStyle.Flex;
                player.Play();
            }
        }

        private void StopVideos()
        {
            foreach ((VisualElement image, VideoPlayer player) in _videoPlayers)
            {
                image.style.backgroundImage = StyleKeyword.None;
                image.style.display = DisplayStyle.None;

                player.Stop();

                RenderTexture texture = player.targetTexture;
                player.targetTexture = null;

                Object.Destroy(texture);
                Object.Destroy(player.gameObject);
            }

            _videoPlayers.Clear();
        }
    }
}
