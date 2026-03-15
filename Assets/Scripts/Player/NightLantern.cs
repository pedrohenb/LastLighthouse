using UnityEngine;

public class NightLantern : MonoBehaviour
{
    [Tooltip("If empty, toggles this entire GameObject. If set, only toggles these specific children (e.g. just the light + glow mesh).")]
    [SerializeField] GameObject[] targets;

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += OnStateChanged;

        var state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Day;
        Apply(state == GameState.Dusk || state == GameState.Night);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        Apply(next == GameState.Dusk || next == GameState.Night);
    }

    void Apply(bool visible)
    {
        if (targets != null && targets.Length > 0)
        {
            foreach (var t in targets)
                if (t != null) t.SetActive(visible);
        }
        else
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
            foreach (var l in GetComponentsInChildren<Light>(true))
                l.enabled = visible;
        }
    }
}
