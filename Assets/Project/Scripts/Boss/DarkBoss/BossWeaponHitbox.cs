using System.Collections.Generic;
using UnityEngine;

public class BossWeaponHitbox : MonoBehaviour
{
    [Header("自動フィット設定（大剣用：チェックを入れるとメッシュに自動吸着）")]
    public bool autoFitOnStart = true;
    public Renderer weaponMeshRenderer;
    public float bladeRadius = 0.08f;

    private Collider hitboxCollider;
    private float currentDamage = 10f;
    private bool isActive = false;

    private readonly HashSet<GameObject> hitTargets = new HashSet<GameObject>();

    private void Awake()
    {
        if (autoFitOnStart)
        {
            SetupAutoCollider();
        }
        else
        {
            // 第1形態などの手動コライダー（SphereCollider等）をそのまま使う
            hitboxCollider = GetComponent<Collider>();
            if (hitboxCollider != null)
            {
                hitboxCollider.isTrigger = true;
                hitboxCollider.enabled = false;
            }
        }
    }

    private void Start()
    {
        if (autoFitOnStart)
        {
            FitToWeaponMesh();
        }
    }

    private void SetupAutoCollider()
    {
        var oldCol = GetComponent<Collider>();
        if (oldCol != null) oldCol.enabled = false;

        Transform child = transform.Find("AutoSwordHitbox");
        GameObject hitboxObj = (child != null) ? child.gameObject : new GameObject("AutoSwordHitbox");
        hitboxObj.transform.SetParent(transform, false);

        var cap = hitboxObj.GetComponent<CapsuleCollider>();
        if (cap == null) cap = hitboxObj.AddComponent<CapsuleCollider>();

        cap.isTrigger = true;
        cap.direction = 2;
        cap.enabled = false;
        hitboxCollider = cap;

        var relay = hitboxObj.GetComponent<HitboxTriggerRelay>();
        if (relay == null) relay = hitboxObj.AddComponent<HitboxTriggerRelay>();
        relay.owner = this;
    }

    [ContextMenu("大剣の見た目に自動フィット")]
    public void FitToWeaponMesh()
    {
        if (hitboxCollider == null || !(hitboxCollider is CapsuleCollider cap))
        {
            SetupAutoCollider();
            cap = hitboxCollider as CapsuleCollider;
        }

        if (weaponMeshRenderer == null)
        {
            foreach (var r in transform.root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.ToLower().Contains("sword") || r.name.ToLower().Contains("weapon"))
                {
                    weaponMeshRenderer = r;
                    break;
                }
            }
        }

        if (weaponMeshRenderer == null || cap == null) return;

        Bounds b = weaponMeshRenderer.bounds;
        Vector3 handleWorld = transform.position;
        Vector3 dirWorld = (b.center - handleWorld);
        if (dirWorld.sqrMagnitude < 0.0001f) dirWorld = transform.forward;
        dirWorld.Normalize();

        Vector3[] corners = new Vector3[8];
        Vector3 ext = b.extents;
        int idx = 0;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    corners[idx++] = b.center + new Vector3(ext.x * x, ext.y * y, ext.z * z);

        float maxProj = 0.5f;
        foreach (var c in corners)
        {
            float proj = Vector3.Dot(c - handleWorld, dirWorld);
            if (proj > maxProj) maxProj = proj;
        }

        Transform hbTrans = cap.transform;
        hbTrans.position = handleWorld;
        hbTrans.rotation = Quaternion.LookRotation(dirWorld, transform.up);

        float localScale = Mathf.Max(0.0001f, hbTrans.lossyScale.z);
        float localLength = maxProj / localScale;

        cap.radius = bladeRadius / localScale;
        cap.height = localLength;
        cap.center = new Vector3(0f, 0f, localLength * 0.5f);
    }

    public void EnableHitbox(float damage)
    {
        currentDamage = damage;
        hitTargets.Clear();
        isActive = true;
        if (hitboxCollider != null) hitboxCollider.enabled = true;
    }

    public void DisableHitbox()
    {
        isActive = false;
        if (hitboxCollider != null) hitboxCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleTrigger(other);
    }

    public void HandleTrigger(Collider other)
    {
        if (!isActive) return;
        if (!other.CompareTag("Player")) return;

        GameObject rootTarget = other.transform.root.gameObject;
        if (hitTargets.Contains(rootTarget)) return;

        var playerCtrl = other.GetComponentInParent<PlayerController>();
        if (playerCtrl != null)
        {
            hitTargets.Add(rootTarget);
            playerCtrl.TakeDamage(currentDamage);
        }
        else
        {
            hitTargets.Add(rootTarget);
            other.SendMessageUpwards("TakeDamage", currentDamage, SendMessageOptions.DontRequireReceiver);
        }
    }

    private class HitboxTriggerRelay : MonoBehaviour
    {
        public BossWeaponHitbox owner;
        private void OnTriggerEnter(Collider other)
        {
            if (owner != null) owner.HandleTrigger(other);
        }
    }
}