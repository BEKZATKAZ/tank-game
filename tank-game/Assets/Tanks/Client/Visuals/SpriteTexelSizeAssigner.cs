using UnityEngine;

namespace Tanks.Client.Visuals
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteTexelSizeAssigner : MonoBehaviour
    {
        private void Start()
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            Sprite sprite = renderer.sprite;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);

            float value = 1f / sprite.pixelsPerUnit;
            block.SetVector("_TexelSize", Vector2.one * value);
            renderer.SetPropertyBlock(block);
        }
    }
}
