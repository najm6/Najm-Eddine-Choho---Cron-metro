using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Lógica del cronómetro (diseño Stitch): play/pausa, vueltas, reset, anillo de progreso,
/// pestañas (Cronómetro / Proyectos / Reportes / Ajustes) y guardado del estado entre sesiones.
/// La UI la crea Tools > Cronómetro > Construir UI (Stitch).
/// </summary>
public class CronometroUGUI : MonoBehaviour
{
    [Header("Tiempo")]
    public TMP_Text timerText;
    public TMP_Text millisText;
    [Tooltip("Valor por defecto del ajuste 'Iniciar automáticamente'")]
    public bool autoStart = true;

    [Header("Anillo de progreso (1 vuelta = 60 s)")]
    public Image progressFill;
    public RectTransform progressStartCap;
    public RectTransform progressEndCap;
    public float capRadius = 102.5f;
    public RectTransform ringGroup;
    public RectTransform ringArea;
    public float ringGroupMinHeight = 250f;

    [Header("Botones")]
    public Button playPauseButton;
    public Image playPauseIcon;
    public TMP_Text playPauseLabel;
    public Sprite pauseSprite;
    public Sprite playSprite;
    public Button lapButton;
    public Button quitButton;
    public Button backButton;

    [Header("Vueltas")]
    public TMP_Text lapsCountText;
    public GameObject emptyState;
    public ScrollRect lapsScroll;
    public RectTransform lapsContent;
    public Sprite rowSprite;

    [Header("Barra de navegación")]
    public Button[] navButtons;
    public Image[] navIcons;
    public TMP_Text[] navLabels;

    [Header("Pantallas (mismo orden que las pestañas)")]
    public GameObject[] screens;
    public TMP_Text titleText;
    public GameObject badge;
    public string[] screenTitles = { "Rasion Project", "Proyectos", "Reportes", "Ajustes" };

    [Header("Proyectos")]
    public TMP_Text projectTimeText;
    public TMP_Text projectLapsText;
    public TMP_Text projectStateText;
    public Button projectOpenButton;

    [Header("Reportes")]
    public TMP_Text reportTotalText;
    public TMP_Text reportLapsText;
    public TMP_Text reportBestText;
    public TMP_Text reportWorstText;
    public TMP_Text reportAverageText;

    [Header("Ajustes")]
    public Button autoStartSwitch;
    public Button keepAwakeSwitch;
    public Button vibrateSwitch;
    public Button resetDataButton;

    static readonly Color Accent = new Color32(0xA7, 0x8B, 0xFA, 0xFF);
    static readonly Color NavInactive = new Color32(0x8B, 0x8B, 0x9A, 0xFF);
    static readonly Color RowColor = new Color32(0x15, 0x15, 0x20, 0xFF);
    static readonly Color RowTextDim = new Color32(0x8E, 0x8E, 0xA0, 0xFF);
    static readonly Color BestColor = new Color32(0x4A, 0xDE, 0x80, 0xFF);
    static readonly Color WorstColor = new Color32(0xF2, 0x66, 0x7D, 0xFF);
    static readonly Color SwitchOff = new Color32(0x2A, 0x2A, 0x3A, 0xFF);

    // Claves de guardado
    const string KAcc = "crono_acumulado";
    const string KRunning = "crono_corriendo";
    const string KStart = "crono_inicio";
    const string KLaps = "crono_vueltas";
    const string KAutoStart = "crono_cfg_autostart";
    const string KKeepAwake = "crono_cfg_pantalla";
    const string KVibrate = "crono_cfg_vibrar";

    struct LapRow
    {
        public GameObject go;
        public TMP_Text split;
        public float splitTime;
    }

    double accumulated;      // segundos acumulados antes de la carrera actual
    long runStartTicks;      // DateTime.UtcNow.Ticks al arrancar
    bool running;
    int currentTab;
    bool cfgAutoStart, cfgKeepAwake, cfgVibrate;

    readonly List<double> lapTotals = new List<double>();
    readonly List<LapRow> lapRows = new List<LapRow>();

    float Elapsed => (float)(accumulated + (running ? (DateTime.UtcNow.Ticks - runStartTicks) / (double)TimeSpan.TicksPerSecond : 0d));

    void Awake()
    {
        if (playPauseButton) playPauseButton.onClick.AddListener(TogglePlayPause);
        if (lapButton) lapButton.onClick.AddListener(Lap);
        if (quitButton) quitButton.onClick.AddListener(ResetAll);
        if (backButton) backButton.onClick.AddListener(Back);
        if (projectOpenButton) projectOpenButton.onClick.AddListener(() => SelectTab(0));
        if (autoStartSwitch) autoStartSwitch.onClick.AddListener(() => { cfgAutoStart = !cfgAutoStart; SaveSettings(); });
        if (keepAwakeSwitch) keepAwakeSwitch.onClick.AddListener(() => { cfgKeepAwake = !cfgKeepAwake; SaveSettings(); });
        if (vibrateSwitch) vibrateSwitch.onClick.AddListener(() => { cfgVibrate = !cfgVibrate; SaveSettings(); });
        if (resetDataButton) resetDataButton.onClick.AddListener(() => { ResetAll(); SelectTab(0); });
        if (navButtons != null)
            for (int i = 0; i < navButtons.Length; i++)
            {
                int idx = i;
                if (navButtons[i]) navButtons[i].onClick.AddListener(() => SelectTab(idx));
            }
    }

    void Start()
    {
        LoadSettings();
        LoadState();
        SelectTab(0);
        RefreshAll();
    }

    void Update()
    {
        RefreshTime();
        FitRing();
        if (currentTab != 0) RefreshStats();

#if ENABLE_INPUT_SYSTEM
        // Botón "atrás" de Android = Escape
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
#else
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
#endif
    }

    void OnApplicationPause(bool paused) { if (paused) SaveState(); }
    void OnApplicationQuit() { SaveState(); }

    // ---------- Acciones ----------

    public void TogglePlayPause()
    {
        if (running)
        {
            accumulated = Elapsed;
            running = false;
        }
        else
        {
            runStartTicks = DateTime.UtcNow.Ticks;
            running = true;
        }
        SaveState();
        RefreshButtons();
    }

    public void Lap()
    {
        float total = Elapsed;
        if (total <= 0f) return;
        float prev = lapTotals.Count > 0 ? (float)lapTotals[lapTotals.Count - 1] : 0f;
        lapTotals.Add(total);
        AddLapRow(lapTotals.Count, total - prev, total);
        SaveState();
        RefreshLaps(true);
        if (cfgVibrate) Vibrate();
    }

    public void ResetAll()
    {
        running = false;
        accumulated = 0d;
        lapTotals.Clear();
        foreach (var r in lapRows) if (r.go) Destroy(r.go);
        lapRows.Clear();
        SaveState();
        RefreshAll();
    }

    public void Back()
    {
        if (currentTab != 0)
        {
            SelectTab(0);
            return;
        }
        SaveState();
#if UNITY_EDITOR
        Debug.Log("[Cronómetro] Atrás en la pantalla principal: en el móvil la app se cierra.");
#else
        Application.Quit();
#endif
    }

    public void SelectTab(int index)
    {
        currentTab = index;
        if (navIcons != null)
            for (int i = 0; i < navIcons.Length; i++)
            {
                var c = i == index ? Accent : NavInactive;
                if (navIcons[i]) navIcons[i].color = c;
                if (navLabels != null && i < navLabels.Length && navLabels[i]) navLabels[i].color = c;
            }
        if (screens != null)
            for (int i = 0; i < screens.Length; i++)
                if (screens[i]) screens[i].SetActive(i == index);
        if (titleText && screenTitles != null && index < screenTitles.Length) titleText.text = screenTitles[index];
        if (badge) badge.SetActive(index == 0);
        RefreshStats();
        RefreshSettings();
    }

    // ---------- Guardado ----------

    void SaveState()
    {
        PlayerPrefs.SetString(KAcc, (running ? Elapsed : accumulated).ToString("R", CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(KRunning, running ? 1 : 0);
        PlayerPrefs.SetString(KStart, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
        var parts = new string[lapTotals.Count];
        for (int i = 0; i < parts.Length; i++) parts[i] = lapTotals[i].ToString("R", CultureInfo.InvariantCulture);
        PlayerPrefs.SetString(KLaps, string.Join(";", parts));
        PlayerPrefs.Save();
    }

    void LoadState()
    {
        bool hasSave = PlayerPrefs.HasKey(KAcc);
        double.TryParse(PlayerPrefs.GetString(KAcc, "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out accumulated);
        bool wasRunning = PlayerPrefs.GetInt(KRunning, 0) == 1;

        lapTotals.Clear();
        string laps = PlayerPrefs.GetString(KLaps, "");
        if (!string.IsNullOrEmpty(laps))
            foreach (var p in laps.Split(';'))
                if (double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) lapTotals.Add(v);

        if (wasRunning && long.TryParse(PlayerPrefs.GetString(KStart, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var saved) && saved > 0)
        {
            // Sigue contando el tiempo que la app estuvo cerrada
            double away = (DateTime.UtcNow.Ticks - saved) / (double)TimeSpan.TicksPerSecond;
            if (away > 0) accumulated += away;
            running = true;
        }
        else
        {
            running = (!hasSave || (accumulated <= 0d && lapTotals.Count == 0)) && cfgAutoStart;
        }
        runStartTicks = DateTime.UtcNow.Ticks;

        double prev = 0;
        for (int i = 0; i < lapTotals.Count; i++)
        {
            AddLapRow(i + 1, (float)(lapTotals[i] - prev), (float)lapTotals[i]);
            prev = lapTotals[i];
        }
    }

    void LoadSettings()
    {
        cfgAutoStart = PlayerPrefs.GetInt(KAutoStart, autoStart ? 1 : 0) == 1;
        cfgKeepAwake = PlayerPrefs.GetInt(KKeepAwake, 1) == 1;
        cfgVibrate = PlayerPrefs.GetInt(KVibrate, 1) == 1;
        ApplyKeepAwake();
    }

    void SaveSettings()
    {
        PlayerPrefs.SetInt(KAutoStart, cfgAutoStart ? 1 : 0);
        PlayerPrefs.SetInt(KKeepAwake, cfgKeepAwake ? 1 : 0);
        PlayerPrefs.SetInt(KVibrate, cfgVibrate ? 1 : 0);
        PlayerPrefs.Save();
        ApplyKeepAwake();
        RefreshSettings();
    }

    void ApplyKeepAwake()
    {
        Screen.sleepTimeout = cfgKeepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
    }

    static void Vibrate()
    {
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    // ---------- Refresco ----------

    void RefreshAll()
    {
        RefreshTime();
        RefreshButtons();
        RefreshLaps(true);
        RefreshStats();
        RefreshSettings();
    }

    void RefreshTime()
    {
        float elapsed = Elapsed;
        if (timerText) timerText.text = FormatMain(elapsed);
        if (millisText) millisText.text = "." + ((int)(elapsed * 100f) % 100).ToString("00");

        float fill = (elapsed % 60f) / 60f;
        if (progressFill) progressFill.fillAmount = fill;
        bool caps = fill > 0.004f;
        if (progressStartCap) progressStartCap.gameObject.SetActive(caps);
        if (progressEndCap)
        {
            progressEndCap.gameObject.SetActive(caps);
            float a = fill * Mathf.PI * 2f; // sentido horario desde las 12
            progressEndCap.anchoredPosition = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * capRadius;
        }
    }

    void RefreshButtons()
    {
        if (playPauseIcon) playPauseIcon.sprite = running ? pauseSprite : playSprite;
        if (playPauseLabel) playPauseLabel.text = running ? "Pause" : "Play";
        if (playPauseIcon && playPauseIcon.rectTransform)
            playPauseIcon.rectTransform.anchoredPosition = running ? Vector2.zero : new Vector2(2f, 0f);
    }

    void RefreshLaps(bool scrollToTop)
    {
        int n = lapRows.Count;
        if (lapsCountText) lapsCountText.text = n == 1 ? "1 Registro" : n + " Registros";
        if (emptyState) emptyState.SetActive(n == 0);
        if (lapsScroll) lapsScroll.gameObject.SetActive(n > 0);

        // Resalta la vuelta más rápida (verde) y la más lenta (rojo) a partir de 3 vueltas
        int best = -1, worst = -1;
        if (n >= 3)
            for (int i = 0; i < n; i++)
            {
                if (best < 0 || lapRows[i].splitTime < lapRows[best].splitTime) best = i;
                if (worst < 0 || lapRows[i].splitTime > lapRows[worst].splitTime) worst = i;
            }
        for (int i = 0; i < n; i++)
            if (lapRows[i].split)
                lapRows[i].split.color = i == best ? BestColor : i == worst ? WorstColor : RowTextDim;

        if (scrollToTop && lapsScroll && n > 0 && lapsScroll.gameObject.activeInHierarchy)
        {
            Canvas.ForceUpdateCanvases();
            lapsScroll.verticalNormalizedPosition = 1f;
        }
    }

    void RefreshStats()
    {
        float total = Elapsed;
        int n = lapTotals.Count;
        float best = 0f, worst = 0f, avg = 0f;
        if (n > 0)
        {
            best = float.MaxValue;
            double prev = 0;
            for (int i = 0; i < n; i++)
            {
                float s = (float)(lapTotals[i] - prev);
                prev = lapTotals[i];
                if (s < best) best = s;
                if (s > worst) worst = s;
            }
            avg = (float)(lapTotals[n - 1] / n);
        }

        if (reportTotalText) reportTotalText.text = FormatFull(total);
        if (reportLapsText) reportLapsText.text = n.ToString();
        if (reportBestText) reportBestText.text = n > 0 ? FormatFull(best) : "--";
        if (reportWorstText) reportWorstText.text = n > 0 ? FormatFull(worst) : "--";
        if (reportAverageText) reportAverageText.text = n > 0 ? FormatFull(avg) : "--";

        if (projectTimeText) projectTimeText.text = FormatFull(total);
        if (projectLapsText) projectLapsText.text = n == 1 ? "1 vuelta" : n + " vueltas";
        if (projectStateText)
        {
            projectStateText.text = running ? "EN CURSO" : total > 0f ? "EN PAUSA" : "SIN EMPEZAR";
            projectStateText.color = running ? BestColor : NavInactive;
        }
    }

    void RefreshSettings()
    {
        SetSwitch(autoStartSwitch, cfgAutoStart);
        SetSwitch(keepAwakeSwitch, cfgKeepAwake);
        SetSwitch(vibrateSwitch, cfgVibrate);
    }

    static void SetSwitch(Button sw, bool on)
    {
        if (!sw) return;
        if (sw.targetGraphic) sw.targetGraphic.color = on ? Accent : SwitchOff;
        var knob = sw.transform.Find("Bola") as RectTransform;
        if (knob) knob.anchoredPosition = new Vector2(on ? 10f : -10f, 0f);
    }

    void FitRing()
    {
        if (!ringGroup || !ringArea || !ringArea.gameObject.activeInHierarchy) return;
        float h = ringArea.rect.height;
        float s = Mathf.Clamp(h / ringGroupMinHeight, 0.5f, 1f);
        ringGroup.localScale = new Vector3(s, s, 1f);
    }

    // ---------- Formato ----------

    static string Mono(string s) => "<mspace=0.6em>" + s + "</mspace>";

    static string FormatMain(float t)
    {
        int total = (int)t;
        int h = total / 3600, m = (total / 60) % 60, s = total % 60;
        return h > 0
            ? Mono(h.ToString()) + ":" + Mono(m.ToString("00")) + ":" + Mono(s.ToString("00"))
            : Mono(m.ToString("00")) + ":" + Mono(s.ToString("00"));
    }

    static string FormatFull(float t)
    {
        int total = (int)t;
        int h = total / 3600, m = (total / 60) % 60, s = total % 60, cs = (int)(t * 100f) % 100;
        return h > 0 ? $"{h}:{m:00}:{s:00}.{cs:00}" : $"{m:00}:{s:00}.{cs:00}";
    }

    // ---------- Filas de vuelta ----------

    void AddLapRow(int number, float split, float total)
    {
        if (!lapsContent) return;
        var font = timerText ? timerText.font : null;

        var row = new GameObject("Vuelta " + number, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        row.layer = gameObject.layer;
        row.transform.SetParent(lapsContent, false);
        row.transform.SetAsFirstSibling(); // la más reciente arriba
        var img = row.GetComponent<Image>();
        img.sprite = rowSprite;
        img.type = Image.Type.Sliced;
        img.color = RowColor;
        img.raycastTarget = true; // permite arrastrar el scroll
        row.GetComponent<LayoutElement>().preferredHeight = 40f;

        MakeRowText(row.transform, "Num", "Vuelta " + number.ToString("00"), font, 13, Color.white,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(0.4f, 1f), 16f);
        var splitTxt = MakeRowText(row.transform, "Split", "+" + FormatFull(split), font, 12, RowTextDim,
            TextAlignmentOptions.Midline, new Vector2(0.33f, 0f), new Vector2(0.7f, 1f), 0f);
        MakeRowText(row.transform, "Total", FormatFull(total), font, 13, Accent,
            TextAlignmentOptions.MidlineRight, new Vector2(0.6f, 0f), new Vector2(1f, 1f), -16f);

        lapRows.Add(new LapRow { go = row, split = splitTxt, splitTime = split });
    }

    static TMP_Text MakeRowText(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, float xOffset)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = new Vector2(xOffset, 0f); rt.offsetMax = new Vector2(xOffset, 0f);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }
}
