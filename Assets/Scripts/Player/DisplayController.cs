using UnityEngine;

public class DisplayController : MonoBehaviour
{
    // references to item prefabs shown in the player's hand
    [Header("Item Models")]
    [SerializeField] private GameObject rockModel;
    [SerializeField] private GameObject diamondModel;

    // position, rotation, and scale of the held item relative to the camera
    [Header("Hand Position")]
    [SerializeField] private Vector3 itemPosition = new Vector3(0.5f, -0.4f, 0.6f);
    [SerializeField] private Vector3 itemRotation = new Vector3(0f, -45f, 0f);
    [SerializeField] private float itemScale = 0.15f;

    // simple idle animation settings for held items
    [Header("Animation")]
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float bobAmount = 0.02f;
    [SerializeField] private bool enableBobbing = true;

    // runtime references and state tracking
    private Camera playerCamera;
    private GameObject currentItemInstance;
    private string currentItemType = "";
    private Transform itemHolder;
    private float bobTimer = 0f;

    void Start()
    {
        // find the player camera
        playerCamera = GetComponentInChildren<Camera>();

        // disable the script if no camera is found
        if (playerCamera == null)
        {
            Debug.LogError("DisplayController: No camera found on player!");
            enabled = false;
            return;
        }

        // create a holder object attached to the camera for held items
        GameObject holderObj = new GameObject("ItemHolder");
        itemHolder = holderObj.transform;
        itemHolder.SetParent(playerCamera.transform, false);
        itemHolder.localPosition = itemPosition;
        itemHolder.localRotation = Quaternion.Euler(itemRotation);
        itemHolder.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        // debug confirmation of setup
        Debug.Log("DisplayController: Initialized successfully");
        Debug.Log($"DisplayController: Rock Model = {(rockModel != null ? rockModel.name : "NULL")}");
        Debug.Log($"DisplayController: Diamond Model = {(diamondModel != null ? diamondModel.name : "NULL")}");
    }

    void LateUpdate()
    {
        // apply bobbing animation after camera movement
        if (itemHolder == null || playerCamera == null) return;

        if (enableBobbing && currentItemInstance != null)
        {
            bobTimer += Time.deltaTime * bobSpeed;
            float bobOffset = Mathf.Sin(bobTimer) * bobAmount;
            itemHolder.localPosition = itemPosition + new Vector3(0, bobOffset, 0);
        }
    }

    public void ShowItem(string itemType, int count)
    {
        // fail-safe if holder is missing
        if (itemHolder == null)
        {
            Debug.LogWarning("DisplayController: itemHolder is null");
            return;
        }

        Debug.Log($"=== DisplayController.ShowItem: type='{itemType}', count={count} ===");

        // hide item if count is zero or item type is invalid
        if (count <= 0 || string.IsNullOrEmpty(itemType))
        {
            Debug.Log("DisplayController: Hiding item (count 0 or empty type)");
            HideItem();
            return;
        }

        // skip recreation if the same item is already displayed
        if (currentItemType == itemType && currentItemInstance != null)
        {
            Debug.Log($"DisplayController: Item '{itemType}' already displayed");
            return;
        }

        // remove the previous item before showing a new one
        HideItem();

        // select prefab based on item type
        GameObject prefab = null;
        if (itemType == "rock")
        {
            prefab = rockModel;
            Debug.Log($"DisplayController: Showing rock. Prefab {(rockModel != null ? "ASSIGNED" : "NULL")}");
        }
        else if (itemType == "diamond")
        {
            prefab = diamondModel;
            Debug.Log($"DisplayController: Showing diamond. Prefab {(diamondModel != null ? "ASSIGNED" : "NULL")}");
        }
        else
        {
            Debug.LogWarning($"DisplayController: Unknown item type '{itemType}'");
            return;
        }

        // create from prefab or fallback primitive
        if (prefab != null)
        {
            CreateFromPrefab(prefab, itemType);
        }
        else
        {
            Debug.LogWarning($"DisplayController: No prefab for '{itemType}', creating fallback");
            CreateSimplePrimitive(itemType);
        }
    }

    void CreateFromPrefab(GameObject prefab, string itemType)
    {
        // temporarily disable prefab to prevent its scripts from running on instantiate
        bool wasActive = prefab.activeSelf;
        prefab.SetActive(false);

        // instantiate the held item under the item holder
        currentItemInstance = Instantiate(prefab, itemHolder);
        currentItemInstance.name = $"Held_{itemType}";

        // restore prefab active state
        prefab.SetActive(wasActive);

        // reset transform and apply scale
        currentItemInstance.transform.localPosition = Vector3.zero;
        currentItemInstance.transform.localRotation = Quaternion.identity;
        currentItemInstance.transform.localScale = Vector3.one * itemScale;

        // force all children onto ignore raycast layer
        SetLayerRecursively(currentItemInstance, LayerMask.NameToLayer("Ignore Raycast"));

        // remove all scripts to prevent gameplay logic from running on the held item
        MonoBehaviour[] allScripts = currentItemInstance.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour script in allScripts)
        {
            if (script != null)
            {
                DestroyImmediate(script);
            }
        }

        // remove physics components so the item is purely visual
        foreach (Collider col in currentItemInstance.GetComponentsInChildren<Collider>(true))
        {
            DestroyImmediate(col);
        }

        foreach (Rigidbody rb in currentItemInstance.GetComponentsInChildren<Rigidbody>(true))
        {
            DestroyImmediate(rb);
        }

        // activate the visual-only instance
        currentItemInstance.SetActive(true);
        currentItemType = itemType;

        Debug.Log($"✓ DisplayController: Successfully showing {itemType}");
    }

    public void HideItem()
    {
        // destroy the currently displayed item
        if (currentItemInstance != null)
        {
            Debug.Log($"DisplayController: Hiding {currentItemType}");
            Destroy(currentItemInstance);
            currentItemInstance = null;
        }
        currentItemType = "";
    }

    void CreateSimplePrimitive(string itemType)
    {
        // create a simple visual fallback if no prefab exists
        GameObject primitive;

        if (itemType == "rock")
        {
            primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            primitive.GetComponent<Renderer>().material.color = new Color(0.4f, 0.4f, 0.4f);
        }
        else if (itemType == "diamond")
        {
            primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            primitive.transform.localRotation = Quaternion.Euler(45, 45, 45);
            primitive.GetComponent<Renderer>().material.color = new Color(0.5f, 0.8f, 1f);
        }
        else
        {
            return;
        }

        // attach and configure the fallback item
        primitive.transform.SetParent(itemHolder, false);
        primitive.transform.localPosition = Vector3.zero;
        primitive.transform.localScale = Vector3.one * itemScale;
        primitive.layer = LayerMask.NameToLayer("Ignore Raycast");

        // remove collider to keep it visual-only
        Collider col = primitive.GetComponent<Collider>();
        if (col != null) DestroyImmediate(col);

        currentItemInstance = primitive;
        currentItemType = itemType;

        Debug.Log($"✓ DisplayController: Created fallback {itemType} primitive");
    }

    void SetLayerRecursively(GameObject obj, int layer)
    {
        // apply layer to object and all children
        if (obj == null) return;
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}
