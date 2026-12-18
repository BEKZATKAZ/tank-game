using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace Tanks.UI.Playground.ContextWindows.Elements
{
    [UxmlObject]
    public sealed partial class ContextColumn
    {
        [UxmlAttribute] public Texture2D Image;
        [UxmlAttribute] public VideoClip Video;
        [UxmlAttribute] public string DescriptionKey;
        [UxmlAttribute] public string ButtonKey;
    }
}
