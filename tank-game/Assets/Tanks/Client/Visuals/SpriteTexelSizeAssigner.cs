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

            block.SetVector("_TexelSize", sprite.texture.texelSize);
            renderer.SetPropertyBlock(block);
        }
    }
}
