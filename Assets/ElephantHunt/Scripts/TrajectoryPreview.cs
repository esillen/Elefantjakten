using UnityEngine;

namespace ElephantHunt
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrajectoryPreview : MonoBehaviour
    {
        [SerializeField] private int pointCount = 54;
        [SerializeField] private float previewDuration = 2.2f;
        [SerializeField] private float lineWidth = 0.0675f;
        [SerializeField] private float impactMarkerSize = 0.34f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private LineRenderer line;
        private Vector3[] points;
        private Material lineMaterial;
        private GameObject impactMarker;
        private Texture2D markerTexture;
        private Sprite markerSprite;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            pointCount = Mathf.Clamp(pointCount, 8, 36);
            points = new Vector3[pointCount];
            line.useWorldSpace = true;
            line.widthMultiplier = lineWidth;
            line.numCornerVertices = 3;
            line.numCapVertices = 3;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.startColor = new Color(1f, 0.02f, 0.02f, 0.78f);
            line.endColor = new Color(1f, 0.05f, 0.05f, 0.55f);
            line.sortingOrder = 30;
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            lineMaterial.color = Color.white;
            lineMaterial.renderQueue = 4000;
            line.material = lineMaterial;
            CreateImpactMarker();
            Hide();
        }

        private void LateUpdate()
        {
            if (impactMarker == null || !impactMarker.activeSelf || Camera.main == null)
                return;

            Vector3 direction = impactMarker.transform.position - Camera.main.transform.position;
            if (direction.sqrMagnitude > 0.001f)
                impactMarker.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private void OnDestroy()
        {
            if (lineMaterial != null)
                Destroy(lineMaterial);
            if (markerSprite != null)
                Destroy(markerSprite);
            if (markerTexture != null)
                Destroy(markerTexture);
        }

        public void Show(Vector3 origin, Vector3 velocity)
        {
            float timeStep = previewDuration / (pointCount - 1);
            points[0] = origin;
            int visiblePoints = 1;
            impactMarker.SetActive(false);

            for (int i = 1; i < pointCount; i++)
            {
                float time = i * timeStep;
                Vector3 nextPoint = origin + velocity * time + Physics.gravity * (0.5f * time * time);

                if (Physics.Linecast(points[i - 1], nextPoint, out RaycastHit hit, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    points[i] = hit.point;
                    visiblePoints++;
                    if (ShouldMarkImpact(hit.collider))
                    {
                        impactMarker.transform.position = hit.point + hit.normal * 0.025f;
                        impactMarker.SetActive(true);
                    }
                    break;
                }

                points[i] = nextPoint;
                visiblePoints++;
            }

            line.enabled = true;
            line.positionCount = visiblePoints;
            line.SetPositions(points);
        }

        public void Hide()
        {
            line.enabled = false;
            line.positionCount = 0;
            if (impactMarker != null)
                impactMarker.SetActive(false);
        }

        private bool ShouldMarkImpact(Collider hitCollider)
        {
            return hitCollider.GetComponentInParent<AnimalWalker>() != null ||
                   hitCollider.GetComponentInParent<ElephantTarget>() != null ||
                   hitCollider.gameObject.name == "ClearingGround";
        }

        private void CreateImpactMarker()
        {
            const int textureSize = 32;
            markerTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false, false)
            {
                name = "TrajectoryImpactMarker"
            };
            var pixels = new Color32[textureSize * textureSize];
            Vector2 center = Vector2.one * (textureSize - 1) * 0.5f;
            float radius = textureSize * 0.43f;
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float edge = radius - Vector2.Distance(new Vector2(x, y), center);
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(edge + 0.5f) * 230f);
                    pixels[y * textureSize + x] = new Color32(255, 18, 12, alpha);
                }
            }
            markerTexture.SetPixels32(pixels);
            markerTexture.Apply(false, false);
            markerSprite = Sprite.Create(
                markerTexture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);

            impactMarker = new GameObject("ImpactMarker");
            impactMarker.transform.SetParent(transform, false);
            impactMarker.transform.localScale = Vector3.one * impactMarkerSize;
            SpriteRenderer renderer = impactMarker.AddComponent<SpriteRenderer>();
            renderer.sprite = markerSprite;
            renderer.sortingOrder = 31;
        }
    }
}
