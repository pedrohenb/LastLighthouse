using UnityEngine;
using UnityEngine.InputSystem;

public class IsoCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Transform target;

    [Header("Follow")]
    [SerializeField] Vector3 offset = new Vector3(0f, 18f, -14f);
    [SerializeField] Vector3 rotationEuler = new Vector3(55f, 0f, 0f);
    [Tooltip("Higher = snappier follow. 0 = locked to target (no smoothing).")]
    [SerializeField] float followSharpness = 0f;

    [Header("Zoom (Scroll Wheel)")]
    [SerializeField] float minOrthoSize = 6f;
    [SerializeField] float maxOrthoSize = 25f;
    [SerializeField] float zoomSpeed = 3f;
    [SerializeField] float zoomSmoothTime = 0.12f;

    [Header("Portrait Orientation Fix")]
    [SerializeField] bool adjustFovForPortrait = true;
    [SerializeField] float referenceAspect = 16f / 9f;
    [Range(0f, 1f)]
    [SerializeField] float portraitCorrectionStrength = 0.25f;

    Rigidbody targetRb;
    Camera cam;
    float baseFov;
    float baseOrthoSize;
    float targetOrthoSize;
    float zoomVelocity;

    void Awake()
    {
        if (target == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go != null)
            {
                var rb = go.GetComponent<Rigidbody>();
                target = rb != null ? rb.transform : go.transform;
            }
        }

        if (target != null)
            targetRb = target.GetComponent<Rigidbody>();

        transform.rotation = Quaternion.Euler(rotationEuler);

        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            baseFov = cam.fieldOfView;
            baseOrthoSize = cam.orthographicSize;
            targetOrthoSize = baseOrthoSize;
        }

        if (targetRb != null && targetRb.interpolation == RigidbodyInterpolation.None)
            targetRb.interpolation = RigidbodyInterpolation.Interpolate;

        if (target != null)
            transform.position = target.position + transform.rotation * offset;
    }

    void LateUpdate()
    {
        HandleZoom();
        UpdatePortraitCorrection();

        if (target == null)
        {
            TryReacquire();
            if (target == null) return;
        }

        Vector3 targetPos = target.position;
        Vector3 desired = targetPos + transform.rotation * offset;

        if (followSharpness <= 0f)
            transform.position = desired;
        else
            transform.position = Vector3.Lerp(transform.position, desired,
                1f - Mathf.Exp(-followSharpness * Time.deltaTime));
    }

    void UpdatePortraitCorrection()
    {
        if (!adjustFovForPortrait || cam == null) return;

        float aspect = cam.aspect;
        if (aspect < referenceAspect)
        {
            float ratio = referenceAspect / aspect;
            float correction = Mathf.Pow(ratio, portraitCorrectionStrength);

            if (cam.orthographic)
                cam.orthographicSize = baseOrthoSize * correction;
            else
            {
                float targetHalfVFovRad = Mathf.Atan(Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad) * correction);
                cam.fieldOfView = 2f * targetHalfVFovRad * Mathf.Rad2Deg;
            }
        }
        else
        {
            if (cam.orthographic)
                cam.orthographicSize = baseOrthoSize;
            else
                cam.fieldOfView = baseFov;
        }
    }

    void HandleZoom()
    {
        if (cam == null) return;

        float scroll = Mouse.current != null
            ? Mouse.current.scroll.ReadValue().y / 120f
            : 0f;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed)
                scroll += zoomSpeed * Time.deltaTime * 2f;
            if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed)
                scroll -= zoomSpeed * Time.deltaTime * 2f;
        }

        if (Mathf.Abs(scroll) > 0.001f)
            targetOrthoSize = Mathf.Clamp(targetOrthoSize - scroll * zoomSpeed, minOrthoSize, maxOrthoSize);

        if (cam.orthographic)
            baseOrthoSize = Mathf.SmoothDamp(baseOrthoSize, targetOrthoSize, ref zoomVelocity, zoomSmoothTime);
        else
        {
            float currentFov = cam.fieldOfView;
            float targetFov = Mathf.Lerp(60f, 20f, Mathf.InverseLerp(minOrthoSize, maxOrthoSize, targetOrthoSize));
            cam.fieldOfView = Mathf.SmoothDamp(currentFov, targetFov, ref zoomVelocity, zoomSmoothTime);
        }
    }

    void TryReacquire()
    {
        var go = GameObject.FindWithTag("Player");
        if (go == null) return;
        var rb = go.GetComponent<Rigidbody>();
        target = rb != null ? rb.transform : go.transform;
        targetRb = rb;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        targetRb = target != null ? target.GetComponent<Rigidbody>() : null;
    }

}
