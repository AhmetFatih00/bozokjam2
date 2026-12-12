using System;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Scrolls watercolor parallax background layers (Far Mountains, Mid Forest, Foreground Mist)
    /// strictly after CameraFollow2D with mirrored seamless horizontal looping.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ParallaxBackground : MonoBehaviour
    {
        [Serializable]
        public class ParallaxLayer
        {
            public string name = "Layer";
            public Transform layerTransform;
            [Tooltip("0 = static with world, 1 = locked to camera. Recommended: Far=0.85, Mid=0.58, Fore=0.35.")]
            public Vector2 parallaxMultiplier = new Vector2(0.5f, 0.1f);
            public bool infiniteHorizontalLoop = true;
            [Tooltip("Leave 0 to auto-detect from SpriteRenderer bounds.")]
            public float tileWidth;

            [HideInInspector] public Vector3 startPos;
        }

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private ParallaxLayer[] layers;

        private Vector3 _camStartPos;

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform == null) return;
            _camStartPos = cameraTransform.position;

            if (layers == null) return;
            for (int i = 0; i < layers.Length; i++)
            {
                ParallaxLayer layer = layers[i];
                if (layer.layerTransform == null) continue;

                // Center initial X on the camera so no tile edge ever starts visible on frame 1.
                Vector3 p = layer.layerTransform.position;
                layer.layerTransform.position = new Vector3(cameraTransform.position.x, p.y, p.z);
                layer.startPos = layer.layerTransform.position;

                if (layer.infiniteHorizontalLoop && layer.tileWidth <= 0f)
                {
                    SpriteRenderer sr = layer.layerTransform.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null)
                    {
                        layer.tileWidth = sr.bounds.size.x;
                    }
                }

                // Spawn mirrored left & right sibling tiles (-2, -1, +1, +2) so adjacent edges match seamlessly.
                if (layer.infiniteHorizontalLoop && layer.tileWidth > 0.1f && layer.layerTransform.childCount == 0)
                {
                    SpriteRenderer sr = layer.layerTransform.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        int[] offsets = { -2, -1, 1, 2 };
                        for (int k = 0; k < offsets.Length; k++)
                        {
                            int idx = offsets[k];
                            bool mirror = Mathf.Abs(idx) % 2 == 1;
                            CreateSiblingTile(sr, layer.layerTransform, idx * layer.tileWidth, $"Tile_{idx}", mirror);
                        }
                    }
                }
            }
        }

        private void CreateSiblingTile(SpriteRenderer source, Transform parent, float worldOffsetX, string tileName, bool flipX)
        {
            GameObject go = new GameObject(tileName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(worldOffsetX / Mathf.Max(0.001f, parent.lossyScale.x), 0f, 0f);
            SpriteRenderer clone = go.AddComponent<SpriteRenderer>();
            clone.sprite = source.sprite;
            clone.color = source.color;
            clone.sortingLayerID = source.sortingLayerID;
            clone.sortingOrder = source.sortingOrder;
            clone.sharedMaterial = source.sharedMaterial;
            clone.flipX = flipX ? !source.flipX : source.flipX;
        }

        private void LateUpdate()
        {
            if (cameraTransform == null || layers == null) return;

            Vector3 camDelta = cameraTransform.position - _camStartPos;

            for (int i = 0; i < layers.Length; i++)
            {
                ParallaxLayer layer = layers[i];
                if (layer.layerTransform == null) continue;

                float targetX = layer.startPos.x + camDelta.x * layer.parallaxMultiplier.x;
                float targetY = layer.startPos.y + camDelta.y * layer.parallaxMultiplier.y;

                if (layer.infiniteHorizontalLoop && layer.tileWidth > 0.1f)
                {
                    float relCamX = cameraTransform.position.x - targetX;
                    if (Mathf.Abs(relCamX) >= layer.tileWidth * 1.05f)
                    {
                        float doubleWidth = layer.tileWidth * 2f;
                        float wrapShift = Mathf.Round(relCamX / doubleWidth) * doubleWidth;
                        layer.startPos.x += wrapShift;
                        targetX += wrapShift;
                    }
                }

                layer.layerTransform.position = new Vector3(targetX, targetY, layer.startPos.z);
            }
        }
    }
}
