using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(Transform))]
    public class PlayerFlashlight : MonoBehaviour
    {
        [Header("Source & Input")]
        public Transform aimSource; // if null, uses this.transform
        public KeyCode toggleKey = KeyCode.F;

        [Header("Light Settings")]
        public Color color = Color.white;
        public float intensity = 2f;
        public float range = 12f;
        [Tooltip("Spot angle in degrees")]
        public float spotAngle = 45f;
        public LightShadows shadows = LightShadows.Soft;
        public bool startOn = false;

        Light lightInstance;

        void Awake()
        {
            if (aimSource == null)
            {
                if (Camera.main != null) aimSource = Camera.main.transform;
                else aimSource = transform;
            }

            // try find an existing child named "Flashlight" under the aim source first, then this transform
            Transform existing = null;
            if (aimSource != null) existing = aimSource.Find("Flashlight");
            if (existing == null) existing = transform.Find("Flashlight");

            if (existing != null)
            {
                lightInstance = existing.GetComponent<Light>();
            }

            if (lightInstance == null)
            {
                GameObject go = new GameObject("Flashlight");
                go.transform.SetParent(aimSource, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                lightInstance = go.AddComponent<Light>();
                lightInstance.type = LightType.Spot;
            }

            ApplySettings();
            lightInstance.enabled = startOn;
        }

        void Update()
        {
            if (lightInstance == null) return;

            // position the light at the aim source and point its forward direction
            lightInstance.transform.position = aimSource.position;
            Vector3 forward = aimSource.forward;
            if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;
            lightInstance.transform.rotation = Quaternion.LookRotation(forward, aimSource.up);

            if (Input.GetKeyDown(toggleKey))
            {
                lightInstance.enabled = !lightInstance.enabled;
            }
        }

        void ApplySettings()
        {
            if (lightInstance == null) return;
            lightInstance.color = color;
            lightInstance.intensity = intensity;
            lightInstance.range = range;
            lightInstance.spotAngle = spotAngle;
            lightInstance.shadows = shadows;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (lightInstance != null) ApplySettings();
        }
#endif
    }
}
