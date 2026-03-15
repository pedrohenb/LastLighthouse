using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class HUDManager : MonoBehaviour
{
    [Header("Colors")]
    [SerializeField] Color woodColor = new(0.65f, 0.45f, 0.2f);
    [SerializeField] Color oilColor = new(0.9f, 0.75f, 0.2f);
    [SerializeField] Color scrapColor = new(0.6f, 0.6f, 0.65f);

    Text woodText, oilText, scrapText;
    Text phaseText, waveText, lighthouseHPText;
    Text interactPrompt;
    Text startNightPrompt;
    Text controlsHint;
    Text abilityCooldownText;
    Text unlockNotificationText;
    GameObject gameOverPanel;
    Text gameOverText;
    GameObject buildMenuPanel;
    Text buildMenuText;

    float unlockNotificationTimer;

    Canvas canvas;

    void Start()
    {
        CreateUI();

        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnResourceChanged += OnResourceChanged;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += OnStateChanged;
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.OnUnlockNotification += OnUnlockNotification;

        RefreshResources();
    }

    void OnDestroy()
    {
        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnResourceChanged -= OnResourceChanged;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= OnStateChanged;
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.OnUnlockNotification -= OnUnlockNotification;
    }

    void Update()
    {
        UpdatePhaseDisplay();
        UpdateInteractPrompt();
        UpdateBuildMenu();
        UpdateStartNightPrompt();
        UpdateAbilityCooldown();
        UpdateUnlockNotification();
        HandleGameOverInput();
        HandleStartNightInput();
    }

    void UpdatePhaseDisplay()
    {
        var gm = GameManager.Instance;
        if (gm == null || phaseText == null) return;

        string phaseLabel = gm.CurrentState switch
        {
            GameState.Day => "DAY  -  Gather & Build",
            GameState.Dusk => "DUSK  -  They are coming...",
            GameState.Night => "NIGHT  -  Defend the light!",
            GameState.Dawn => "DAWN  -  You survived!",
            GameState.GameOver => "",
            _ => ""
        };
        phaseText.text = phaseLabel;
        phaseText.color = gm.CurrentState switch
        {
            GameState.Day => new Color(1f, 0.9f, 0.5f),
            GameState.Dusk => new Color(0.9f, 0.4f, 0.2f),
            GameState.Night => new Color(0.5f, 0.5f, 1f),
            GameState.Dawn => new Color(0.7f, 0.9f, 0.4f),
            _ => Color.white
        };

        if (WaveManager.Instance != null && waveText != null)
        {
            int night = WaveManager.Instance.WaveNumber;
            int enemies = WaveManager.Instance.ActiveEnemyCount;
            waveText.text = gm.CurrentState switch
            {
                GameState.Night => $"Night {night}  |  Enemies remaining: {enemies}",
                GameState.Day when night > 0 => $"Survived {night} night(s)  |  Prepare for the next!",
                GameState.Day => "First night ahead  |  Explore & build defenses",
                _ => ""
            };
        }

        if (Lighthouse.Instance != null && Lighthouse.Instance.Health != null && lighthouseHPText != null)
        {
            var hp = Lighthouse.Instance.Health;
            lighthouseHPText.text = $"Lighthouse HP: {Mathf.CeilToInt(hp.CurrentHP)} / {Mathf.CeilToInt(hp.MaxHP)}";
            lighthouseHPText.color = Color.Lerp(Color.red, Color.white, hp.HPRatio);
        }
    }

    void UpdateStartNightPrompt()
    {
        if (startNightPrompt == null) return;
        var gm = GameManager.Instance;
        bool showPrompt = gm != null && gm.CurrentState == GameState.Day;
        startNightPrompt.enabled = showPrompt;
    }

    void HandleStartNightInput()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState != GameState.Day) return;

        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame)
        {
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.StartNight();
        }
    }

    void UpdateInteractPrompt()
    {
        if (interactPrompt == null) return;

        var player = PlayerController.Instance;
        if (player == null) { interactPrompt.enabled = false; return; }

        string prompt = "";
        Collider[] nearby = Physics.OverlapSphere(player.transform.position, 3f);
        foreach (var col in nearby)
        {
            var wall = col.GetComponent<Wall>();
            if (wall != null)
            {
                var dmg = wall.GetComponent<Damageable>();
                if (dmg != null && dmg.IsAlive && dmg.HPRatio < 1f)
                {
                    prompt = "[E] Repair Wall";
                    break;
                }
            }

            var node = col.GetComponent<ResourceNode>();
            if (node != null)
            {
                prompt = "[E] Collect Resource";
                break;
            }
        }

        if (string.IsNullOrEmpty(prompt) && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Day)
        {
            foreach (var col in nearby)
            {
                var upg = col.GetComponent<Upgradeable>();
                if (upg != null && upg.CanUpgrade)
                {
                    var pm = ProgressionManager.Instance;
                    if (pm == null || pm.IsUpgradeUnlocked())
                    {
                        prompt = $"[E] Upgrade (Lv{upg.CurrentLevel + 1}) - {upg.GetUpgradeCost()} Wood";
                        break;
                    }
                }
            }
        }

        var bp = BuildingPlacer.Instance;
        if (bp != null && !bp.IsBuildMenuOpen && string.IsNullOrEmpty(prompt))
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Day)
            {
                var nearbyPads = Physics.OverlapSphere(player.transform.position, 4f, ~0, QueryTriggerInteraction.Collide);
                foreach (var col in nearbyPads)
                {
                    var pad = col.GetComponent<BuildPad>();
                    if (pad != null && !pad.IsOccupied)
                    {
                        prompt = "[B] Build";
                        break;
                    }
                }
            }
        }

        interactPrompt.text = prompt;
        interactPrompt.enabled = prompt.Length > 0;
    }

    void UpdateBuildMenu()
    {
        var bp = BuildingPlacer.Instance;
        if (bp == null || buildMenuPanel == null) return;

        buildMenuPanel.SetActive(bp.IsBuildMenuOpen);
        if (!bp.IsBuildMenuOpen) return;

        var rm = ResourceManager.Instance;
        if (rm == null) return;

        var pm = ProgressionManager.Instance;

        string Afford(bool ok) => ok ? "" : "  <color=#ff6666>(not enough)</color>";
        bool U(BuildingType t) => pm == null || pm.IsBuildingUnlocked(t);

        string menu = "=== BUILD MENU ===\n\n";
        if (U(BuildingType.Wall))
            menu += $"[1] Wall  -  5 Wood{Afford(rm.CanAfford(5, 0))}\n";
        if (U(BuildingType.Ballista))
            menu += $"[2] Ballista  -  10 Wood, 5 Scrap{Afford(rm.CanAfford(10, 0, 5))}\n";
        if (U(BuildingType.OilStill))
            menu += $"[3] Oil Still  -  10 Wood{Afford(rm.CanAfford(10, 0))}\n";
        if (U(BuildingType.WoodCamp))
            menu += $"[4] Wood Camp  -  8 Wood{Afford(rm.CanAfford(8, 0))}\n";
        if (U(BuildingType.SpikeTrap))
            menu += $"[5] Spike Trap  -  3 Wood, 2 Scrap{Afford(rm.CanAfford(3, 0, 2))}\n";
        if (U(BuildingType.BeaconTower))
            menu += $"[6] Beacon  -  6 Wood, 3 Oil{Afford(rm.CanAfford(6, 3))}\n";
        if (U(BuildingType.Storage))
            menu += $"[7] Storage  -  12 Wood{Afford(rm.CanAfford(12, 0))}\n";
        menu += "\n[Esc] Cancel";

        buildMenuText.text = menu;
    }

    void HandleGameOverInput()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.GameOver)
            return;

        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
            GameManager.Instance.RestartGame();
    }

    void OnResourceChanged(ResourceType type, int amount)
    {
        RefreshResources();
    }

    void RefreshResources()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;
        if (woodText != null) woodText.text = $"Wood: {rm.Wood}";
        if (oilText != null) oilText.text = $"Oil: {rm.Oil}";
        if (scrapText != null) scrapText.text = $"Scrap: {rm.Scrap}";
    }

    void UpdateAbilityCooldown()
    {
        if (abilityCooldownText == null) return;

        var pc = PlayerController.Instance;
        if (pc == null || pc.Attacks == null)
        {
            abilityCooldownText.enabled = false;
            return;
        }

        PlayerAttack activeAbility = null;
        foreach (var atk in pc.Attacks)
        {
            if (atk != null && !atk.IsAutoAttack)
            {
                activeAbility = atk;
                break;
            }
        }

        if (activeAbility == null || activeAbility.Data == null)
        {
            abilityCooldownText.enabled = false;
            return;
        }

        string label = activeAbility.Data.attackType == AttackType.Melee ? "Melee" : "Ability";
        if (activeAbility.IsReady)
        {
            abilityCooldownText.text = $"[Q] {label}  READY";
            abilityCooldownText.color = new Color(0.7f, 0.85f, 1f);
        }
        else
        {
            abilityCooldownText.text = $"[Q] {label}  {activeAbility.CooldownRemaining:F1}s";
            abilityCooldownText.color = new Color(0.4f, 0.5f, 0.6f);
        }
        abilityCooldownText.enabled = true;
    }

    void UpdateUnlockNotification()
    {
        if (unlockNotificationText == null) return;

        if (unlockNotificationTimer > 0f)
        {
            unlockNotificationTimer -= Time.deltaTime;
            float alpha = Mathf.Clamp01(unlockNotificationTimer / 1f);
            Color c = unlockNotificationText.color;
            c.a = alpha;
            unlockNotificationText.color = c;
            unlockNotificationText.enabled = true;
        }
        else
        {
            unlockNotificationText.enabled = false;
        }
    }

    void OnUnlockNotification(string message)
    {
        if (unlockNotificationText != null)
        {
            unlockNotificationText.text = message;
            unlockNotificationText.color = new Color(0.3f, 1f, 0.5f, 1f);
            unlockNotificationTimer = 4f;
        }
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(next == GameState.GameOver);

        if (next == GameState.GameOver && gameOverText != null)
        {
            int nights = WaveManager.Instance != null ? WaveManager.Instance.WaveNumber : 0;
            gameOverText.text = $"THE LIGHT HAS FALLEN\n\nSurvived {nights} night(s)\n\n[R] Try Again";
        }
    }

    void CreateUI()
    {
        canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
        }

        var scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        if (gameObject.GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // --- Top-left: Resources ---
        woodText = CreateText("WoodText", new Vector2(20, -20), font, 24, TextAnchor.UpperLeft);
        woodText.color = woodColor;
        oilText = CreateText("OilText", new Vector2(20, -52), font, 24, TextAnchor.UpperLeft);
        oilText.color = oilColor;
        scrapText = CreateText("ScrapText", new Vector2(20, -84), font, 24, TextAnchor.UpperLeft);
        scrapText.color = scrapColor;

        // --- Top-center: Phase & wave ---
        phaseText = CreateText("PhaseText", new Vector2(0, -20), font, 30, TextAnchor.UpperCenter);
        phaseText.rectTransform.anchorMin = new Vector2(0.5f, 1);
        phaseText.rectTransform.anchorMax = new Vector2(0.5f, 1);
        phaseText.rectTransform.sizeDelta = new Vector2(800, 45);

        waveText = CreateText("WaveText", new Vector2(0, -60), font, 20, TextAnchor.UpperCenter);
        waveText.rectTransform.anchorMin = new Vector2(0.5f, 1);
        waveText.rectTransform.anchorMax = new Vector2(0.5f, 1);
        waveText.rectTransform.sizeDelta = new Vector2(800, 35);
        waveText.color = new Color(0.8f, 0.8f, 0.8f);

        // --- Top-right: Lighthouse HP ---
        lighthouseHPText = CreateText("LHHP", new Vector2(-20, -20), font, 24, TextAnchor.UpperRight);
        lighthouseHPText.rectTransform.anchorMin = new Vector2(1, 1);
        lighthouseHPText.rectTransform.anchorMax = new Vector2(1, 1);
        lighthouseHPText.rectTransform.pivot = new Vector2(1, 1);
        lighthouseHPText.rectTransform.sizeDelta = new Vector2(400, 40);

        // --- Center-bottom: Start Night prompt ---
        startNightPrompt = CreateText("StartNight", new Vector2(0, 110), font, 32, TextAnchor.LowerCenter);
        startNightPrompt.rectTransform.anchorMin = new Vector2(0.5f, 0);
        startNightPrompt.rectTransform.anchorMax = new Vector2(0.5f, 0);
        startNightPrompt.rectTransform.pivot = new Vector2(0.5f, 0);
        startNightPrompt.rectTransform.sizeDelta = new Vector2(600, 50);
        startNightPrompt.text = ">>> Press  [ SPACE ]  to Start Night <<<";
        startNightPrompt.color = new Color(1f, 0.7f, 0.3f);

        // --- Bottom-right: Ability cooldown ---
        abilityCooldownText = CreateText("AbilityCD", new Vector2(-20, -120), font, 22, TextAnchor.UpperRight);
        abilityCooldownText.rectTransform.anchorMin = new Vector2(1, 1);
        abilityCooldownText.rectTransform.anchorMax = new Vector2(1, 1);
        abilityCooldownText.rectTransform.pivot = new Vector2(1, 1);
        abilityCooldownText.rectTransform.sizeDelta = new Vector2(350, 35);
        abilityCooldownText.enabled = false;

        // --- Center: Unlock notification ---
        unlockNotificationText = CreateText("UnlockNotif", new Vector2(0, -120), font, 28, TextAnchor.UpperCenter);
        unlockNotificationText.rectTransform.anchorMin = new Vector2(0.5f, 1);
        unlockNotificationText.rectTransform.anchorMax = new Vector2(0.5f, 1);
        unlockNotificationText.rectTransform.pivot = new Vector2(0.5f, 1);
        unlockNotificationText.rectTransform.sizeDelta = new Vector2(600, 40);
        unlockNotificationText.fontStyle = FontStyle.Bold;
        unlockNotificationText.enabled = false;

        // --- Bottom-center: Interact prompt ---
        interactPrompt = CreateText("Prompt", new Vector2(0, 60), font, 24, TextAnchor.LowerCenter);
        interactPrompt.rectTransform.anchorMin = new Vector2(0.5f, 0);
        interactPrompt.rectTransform.anchorMax = new Vector2(0.5f, 0);
        interactPrompt.rectTransform.pivot = new Vector2(0.5f, 0);
        interactPrompt.rectTransform.sizeDelta = new Vector2(500, 40);
        interactPrompt.color = Color.white;

        // --- Bottom-left: Controls hint ---
        controlsHint = CreateText("Controls", new Vector2(20, 20), font, 16, TextAnchor.LowerLeft);
        controlsHint.rectTransform.anchorMin = new Vector2(0, 0);
        controlsHint.rectTransform.anchorMax = new Vector2(0, 0);
        controlsHint.rectTransform.pivot = new Vector2(0, 0);
        controlsHint.rectTransform.sizeDelta = new Vector2(520, 140);
        controlsHint.text =
            "WASD - Move  |  Shift - Sprint  |  Q - Melee Slash\n" +
            "Auto-Attack: bow fires at illuminated enemies\n" +
            "E - Repair / Upgrade  |  B - Build\n" +
            "Space - Start Night  |  1-7 - Build options";
        controlsHint.color = new Color(0.6f, 0.6f, 0.6f, 0.7f);

        // --- Build menu panel (center) ---
        buildMenuPanel = new GameObject("BuildMenu");
        buildMenuPanel.transform.SetParent(canvas.transform, false);
        var bmRect = buildMenuPanel.AddComponent<RectTransform>();
        bmRect.anchorMin = new Vector2(0.3f, 0.25f);
        bmRect.anchorMax = new Vector2(0.7f, 0.75f);
        bmRect.offsetMin = Vector2.zero;
        bmRect.offsetMax = Vector2.zero;
        var bmBg = buildMenuPanel.AddComponent<Image>();
        bmBg.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);
        buildMenuText = CreateTextChild(buildMenuPanel, "BMText", font, 24, TextAnchor.MiddleCenter);
        buildMenuText.color = Color.white;
        buildMenuPanel.SetActive(false);

        // --- Game over panel ---
        gameOverPanel = new GameObject("GameOver");
        gameOverPanel.transform.SetParent(canvas.transform, false);
        var goRect = gameOverPanel.AddComponent<RectTransform>();
        goRect.anchorMin = Vector2.zero;
        goRect.anchorMax = Vector2.one;
        goRect.offsetMin = Vector2.zero;
        goRect.offsetMax = Vector2.zero;
        var goBg = gameOverPanel.AddComponent<Image>();
        goBg.color = new Color(0.05f, 0.02f, 0.02f, 0.85f);
        gameOverText = CreateTextChild(gameOverPanel, "GOText", font, 36, TextAnchor.MiddleCenter);
        gameOverText.color = new Color(1f, 0.8f, 0.3f);
        gameOverPanel.SetActive(false);
    }

    Text CreateText(string name, Vector2 pos, Font font, int size, TextAnchor anchor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(canvas.transform, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(400, 40);
        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return text;
    }

    Text CreateTextChild(GameObject parent, string name, Font font, int size, TextAnchor anchor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(20, 20);
        rect.offsetMax = new Vector2(-20, -20);
        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        return text;
    }
}
