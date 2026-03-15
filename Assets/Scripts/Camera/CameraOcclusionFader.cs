using System.Collections.Generic;
using UnityEngine;

public class CameraOcclusionFader : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] LayerMask occlusionMask = ~0;
    [SerializeField] float fadeAlpha = 0.15f;
    [SerializeField] float fadeSpeed = 8f;

    [Header("Target")]
    [SerializeField] Transform target;

    readonly Dictionary<Renderer, FadeState> trackedRenderers = new();
    readonly List<Renderer> toRestore = new();
    readonly HashSet<Renderer> currentlyHit = new();

    static readonly int SrcBlend = Shader.PropertyToID("_SrcBlend");
    static readonly int DstBlend = Shader.PropertyToID("_DstBlend");
    static readonly int ZWrite = Shader.PropertyToID("_ZWrite");
    static readonly int Surface = Shader.PropertyToID("_Surface");
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    struct FadeState
    {
        public float currentAlpha;
        public float targetAlpha;
        public Color originalColor;
        public bool wasTransparent;
    }

    void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        currentlyHit.Clear();

        Vector3 camPos = transform.position;
        Vector3 targetPos = target.position + Vector3.up * 1f;
        Vector3 dir = targetPos - camPos;
        float dist = dir.magnitude;

        var hits = Physics.RaycastAll(camPos, dir.normalized, dist, occlusionMask, QueryTriggerInteraction.Ignore);

        foreach (var hit in hits)
        {
            if (hit.transform == target) continue;
            if (hit.collider.GetComponent<PlayerController>() != null) continue;
            if (hit.collider.GetComponent<EnemyBase>() != null) continue;

            var rend = hit.collider.GetComponent<Renderer>();
            if (rend == null) rend = hit.transform.GetComponent<Renderer>();
            if (rend == null) continue;

            currentlyHit.Add(rend);

            if (!trackedRenderers.ContainsKey(rend))
            {
                var mat = rend.sharedMaterial;
                if (mat == null) continue;

                Color origColor = mat.HasProperty(BaseColor)
                    ? mat.GetColor(BaseColor)
                    : Color.white;

                trackedRenderers[rend] = new FadeState
                {
                    currentAlpha = origColor.a,
                    targetAlpha = fadeAlpha,
                    originalColor = origColor,
                    wasTransparent = mat.HasProperty(Surface) && mat.GetFloat(Surface) > 0.5f,
                };
            }
            else
            {
                var state = trackedRenderers[rend];
                state.targetAlpha = fadeAlpha;
                trackedRenderers[rend] = state;
            }
        }

        UpdateFades();
        RestoreCleared();
    }

    void UpdateFades()
    {
        toRestore.Clear();

        var keys = new List<Renderer>(trackedRenderers.Keys);
        foreach (var rend in keys)
        {
            if (rend == null) { toRestore.Add(rend); continue; }

            var state = trackedRenderers[rend];

            if (!currentlyHit.Contains(rend))
                state.targetAlpha = state.originalColor.a;

            state.currentAlpha = Mathf.MoveTowards(
                state.currentAlpha, state.targetAlpha, fadeSpeed * Time.deltaTime);

            if (!currentlyHit.Contains(rend) &&
                Mathf.Approximately(state.currentAlpha, state.originalColor.a))
            {
                RestoreRenderer(rend, state);
                toRestore.Add(rend);
                continue;
            }

            ApplyFade(rend, ref state);
            trackedRenderers[rend] = state;
        }
    }

    void RestoreCleared()
    {
        foreach (var rend in toRestore)
            trackedRenderers.Remove(rend);
    }

    void ApplyFade(Renderer rend, ref FadeState state)
    {
        foreach (var mat in rend.materials)
        {
            if (mat == null) continue;

            if (!state.wasTransparent)
            {
                mat.SetFloat(Surface, 1f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt(SrcBlend, (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt(DstBlend, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt(ZWrite, 0);
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            if (mat.HasProperty(BaseColor))
            {
                Color c = mat.GetColor(BaseColor);
                c.a = state.currentAlpha;
                mat.SetColor(BaseColor, c);
            }
        }
    }

    void RestoreRenderer(Renderer rend, FadeState state)
    {
        if (rend == null) return;

        foreach (var mat in rend.materials)
        {
            if (mat == null) continue;

            if (!state.wasTransparent)
            {
                mat.SetFloat(Surface, 0f);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.SetInt(SrcBlend, (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt(DstBlend, (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt(ZWrite, 1);
                mat.renderQueue = -1;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            if (mat.HasProperty(BaseColor))
                mat.SetColor(BaseColor, state.originalColor);
        }
    }

    void OnDestroy()
    {
        foreach (var kvp in trackedRenderers)
        {
            if (kvp.Key != null)
                RestoreRenderer(kvp.Key, kvp.Value);
        }
        trackedRenderers.Clear();
    }
}
