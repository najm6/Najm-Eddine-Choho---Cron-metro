using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Construye en la escena activa la UI del cronómetro según el prototipo de Stitch.
/// Se ejecuta sola una vez al compilar (si la escena activa es SampleScene) y
/// siempre que quieras desde Tools > Cronómetro > Construir UI (Stitch).
/// </summary>
[InitializeOnLoad]
public static class CronometroStitchBuilder
{
    const string Dir = "Assets/UI/Stitch/";
    const string RootName = "CronometroStitch";
    const float RefW = 390f, RefH = 884f;

    // Paleta (medida del prototipo)
    static readonly Color Bg = Hex(0x0C0C13);
    static readonly Color White = Hex(0xF4F4F8);
    static readonly Color Grey = Hex(0xBDBDCC);
    static readonly Color GreyDim = Hex(0xA3A3B5);
    static readonly Color Muted = Hex(0x6E6E80);
    static readonly Color Accent = Hex(0xA78BFA);
    static readonly Color Progress = Hex(0x7B5CF5);
    static readonly Color Track = Hex(0x1A1A24);
    static readonly Color BtnBorder = Hex(0x2A2A3A);
    static readonly Color BtnFill = Hex(0x181823);
    static readonly Color FlagBlue = Hex(0xA5B4FC);
    static readonly Color BadgeBorder = Hex(0xD9415E);
    static readonly Color BadgeFill = Hex(0x26101A);
    static readonly Color BadgeText = Hex(0xF2667D);
    static readonly Color NavBg = Hex(0x0A0A10);
    static readonly Color NavLine = Hex(0x1C1C26);
    static readonly Color NavInactive = Hex(0x8B8B9A);

    static Color Hex(int rgb, float a = 1f) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

    static CronometroStitchBuilder()
    {
        EditorApplication.delayCall += AutoBuildOnce;
    }

    static void AutoBuildOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        string key = "CronometroStitch_Built_v3_" + Application.dataPath;
        if (EditorPrefs.GetBool(key, false)) return;
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.path.EndsWith("SampleScene.unity")) return;
        EditorPrefs.SetBool(key, true);
        Build();
    }

    [MenuItem("Tools/Cronómetro/Construir UI (Stitch)")]
    public static void Build()
    {
        // ---------- Sprites ----------
        var sRing = LoadSprite("ring.png", Vector4.zero);
        var sCircle = LoadSprite("circle.png", Vector4.zero);
        var sGlow = LoadSprite("glow.png", Vector4.zero);
        var sPill = LoadSprite("pill.png", new Vector4(31, 31, 31, 31));
        var sRounded = LoadSprite("rounded.png", new Vector4(16, 16, 16, 16));
        var sArrow = LoadSprite("arrow_back.png", Vector4.zero);
        var sDotRing = LoadSprite("dot_ring.png", Vector4.zero);
        var sClock = LoadSprite("nav_clock.png", Vector4.zero);
        var sGrid = LoadSprite("nav_grid.png", Vector4.zero);
        var sChart = LoadSprite("nav_chart.png", Vector4.zero);
        var sUser = LoadSprite("nav_user.png", Vector4.zero);
        var sPause = LoadAnySprite("Assets/pause.png");
        var sPlay = LoadAnySprite("Assets/play.png");
        var sFlag = LoadAnySprite("Assets/flag.png");
        var sStop = LoadAnySprite("Assets/stop.png");
        var sEmptyBox = LoadAnySprite("Assets/Laps_EmptyBox.png");

        var font = TMP_Settings.defaultFontAsset;

        // ---------- Escena ----------
        var scene = SceneManager.GetActiveScene();
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.name == RootName) UnityEngine.Object.DestroyImmediate(go);
            else if (go.name == "Canvas" && go.GetComponent<Canvas>())
            {
                go.name = "Canvas (antiguo)";
                go.SetActive(false);
            }
        }

        var cam = Camera.main;
        if (cam)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Bg;
        }

        EnsureEventSystem();

        // ---------- Canvas ----------
        var canvasGO = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = 5;
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f; // ancho fijo, la altura extra se reparte
        // Fondo fuera del "móvil" (solo se ve si la pantalla es horizontal)
        var outside = Img(canvasGO.transform, "FondoExterior", null, Hex(0x050508));
        Stretch(outside.rectTransform);

        // Contenedor con forma de móvil: lo ajusta PantallaMovil en tiempo real
        var phone = NewRT("Telefono", canvasGO.transform);
        Stretch(phone);
        phone.gameObject.AddComponent<RectMask2D>();
        Transform root = phone;

        var bg = Img(root, "Fondo", null, Bg);
        Stretch(bg.rectTransform);

        // ---------- Cabecera ----------
        var back = Img(root, "BotonAtras", null, new Color(0, 0, 0, 0));
        back.raycastTarget = true;
        Top(back.rectTransform, 43, 68, 44, 44);
        var backBtn = back.gameObject.AddComponent<Button>();
        var arrow = Img(back.transform, "Icono", sArrow, White);
        Center(arrow.rectTransform, 0, 0, 20, 20);
        backBtn.targetGraphic = arrow;

        var title = Txt(root, "Titulo", "Rasion Project", font, 19, White, FontStyles.Bold, TextAlignmentOptions.Center);
        Top(title.rectTransform, 195, 68, 220, 30);

        var badge = Img(root, "BadgeWork", sPill, BadgeBorder, true);
        Top(badge.rectTransform, 335.5f, 68, 61, 26);
        var badgeFill = Img(badge.transform, "Relleno", sPill, BadgeFill, true);
        Stretch(badgeFill.rectTransform, 1.2f);
        var badgeTxt = Txt(badge.transform, "Texto", "WORK", font, 11, BadgeText, FontStyles.Normal, TextAlignmentOptions.Center);
        badgeTxt.characterSpacing = 6;
        Stretch(badgeTxt.rectTransform);

        // Todo lo propio de la pestaña Cronómetro va dentro de esta pantalla
        var homeScreen = NewRT("PantallaCronometro", root);
        Stretch(homeScreen);
        var mainRoot = root;
        root = homeScreen;

        var subIcon = Img(root, "IconoCategoria", sDotRing, Accent);
        Top(subIcon.rectTransform, 158, 122, 14, 14);
        var subTxt = Txt(root, "Categoria", "UI Design", font, 14, Grey, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        subTxt.characterSpacing = 2;
        Top(subTxt.rectTransform, 173 + 60, 122, 120, 22);

        // ---------- Zona central: anillo ----------
        var ringArea = NewRT("ZonaAnillo", root);
        ringArea.anchorMin = new Vector2(0, 0);
        ringArea.anchorMax = new Vector2(1, 1);
        ringArea.offsetMin = new Vector2(0, 345);
        ringArea.offsetMax = new Vector2(0, -140);

        var ringGroup = NewRT("Anillo", ringArea);
        Center(ringGroup, 0, 0, 300, 300);

        var glow = Img(ringGroup, "Halo", sGlow, new Color(Progress.r, Progress.g, Progress.b, 0.55f));
        Center(glow.rectTransform, 0, 0, 340, 340);
        var track = Img(ringGroup, "Pista", sRing, Track);
        Center(track.rectTransform, 0, 0, 220, 220);
        var fill = Img(ringGroup, "Progreso", sRing, Progress);
        Center(fill.rectTransform, 0, 0, 220, 220);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 10f / 60f;
        const float capR = 110f - 7.5f;
        var capStart = Img(ringGroup, "ExtremoInicio", sCircle, Progress);
        Center(capStart.rectTransform, 0, capR, 15, 15);
        var capEnd = Img(ringGroup, "ExtremoFin", sCircle, Progress);
        float a0 = 10f / 60f * Mathf.PI * 2f;
        Center(capEnd.rectTransform, Mathf.Sin(a0) * capR, Mathf.Cos(a0) * capR, 15, 15);

        var timer = Txt(ringGroup, "Tiempo", "<mspace=0.6em>32</mspace>:<mspace=0.6em>10</mspace>", font, 36, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
        Center(timer.rectTransform, 0, 10, 220, 50);
        var ms = Txt(ringGroup, "Milisegundos", ".00", font, 12, Hex(0x8D7BF7), FontStyles.Normal, TextAlignmentOptions.Center);
        ms.characterSpacing = 8;
        Center(ms.rectTransform, 0, -21, 80, 18);

        // ---------- Vueltas ----------
        var lapsTitle = Txt(root, "TituloVueltas", "VUELTAS (LAPS)", font, 12, GreyDim, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        lapsTitle.characterSpacing = 4;
        Bottom(lapsTitle.rectTransform, 36 + 90, 556, 180, 20);
        var lapsCount = Txt(root, "ContadorVueltas", "0 Registros", font, 12, Accent, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
        Bottom(lapsCount.rectTransform, 354 - 70, 556, 140, 20);

        var lapsArea = NewRT("ZonaVueltas", root);
        Bottom(lapsArea, 193, 572 + 58, 320, 116);

        var empty = Img(lapsArea, "SinVueltas", sEmptyBox, Color.white);
        var ert = empty.rectTransform;
        ert.anchorMin = new Vector2(0, 1); ert.anchorMax = new Vector2(1, 1);
        ert.pivot = new Vector2(0.5f, 1); ert.anchoredPosition = Vector2.zero; ert.sizeDelta = new Vector2(0, 65);
        var emptyTxt = Txt(empty.transform, "Texto", "Pulsa el botón de Vuelta para guardar tiempos", font, 12, Muted, FontStyles.Italic, TextAlignmentOptions.Center);
        Stretch(emptyTxt.rectTransform);

        var scrollGO = new GameObject("ListaVueltas", typeof(RectTransform), typeof(ScrollRect));
        scrollGO.layer = 5;
        scrollGO.transform.SetParent(lapsArea, false);
        var scrollRT = (RectTransform)scrollGO.transform;
        Stretch(scrollRT);
        var viewport = NewRT("Viewport", scrollRT);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var vpImg = viewport.gameObject.AddComponent<Image>();
        vpImg.color = new Color(0, 0, 0, 0);
        var content = NewRT("Contenido", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6; vlg.childControlHeight = true; vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
        var csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = scrollGO.GetComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = content;
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 20;
        scrollGO.SetActive(false);

        // ---------- Botones de control ----------
        var pause = RoundButton(root, "BotonPausa", 92, sCircle, sPause, Accent, 24, "Pause", font, out var pauseIcon, out var pauseLabel);
        var lap = RoundButton(root, "BotonVuelta", 195, sCircle, sFlag, FlagBlue, 20, "Vuelta", font, out _, out _);
        var quit = RoundButton(root, "BotonQuit", 298, sCircle, sStop, Hex(0xE8E8EF), 26, "Quit", font, out _, out _);

        root = mainRoot;

        // ---------- Pantallas de las otras pestañas ----------
        var projectsScreen = BuildProjectsScreen(root, font, sRounded, sPill, sDotRing,
            out var projTime, out var projLaps, out var projState, out var projOpen);
        var reportsScreen = BuildReportsScreen(root, font, sRounded,
            out var repTotal, out var repLaps, out var repBest, out var repWorst, out var repAvg);
        var settingsScreen = BuildSettingsScreen(root, font, sRounded, sPill, sCircle,
            out var swAuto, out var swAwake, out var swVibrate, out var resetBtn);
        projectsScreen.gameObject.SetActive(false);
        reportsScreen.gameObject.SetActive(false);
        settingsScreen.gameObject.SetActive(false);

        // ---------- Barra de navegación ----------
        var nav = Img(root, "BarraNavegacion", null, NavBg);
        var nrt = nav.rectTransform;
        nrt.anchorMin = new Vector2(0, 0); nrt.anchorMax = new Vector2(1, 0);
        nrt.pivot = new Vector2(0.5f, 0); nrt.anchoredPosition = Vector2.zero; nrt.sizeDelta = new Vector2(0, RefH - 796);
        var navLine = Img(nav.transform, "Linea", null, NavLine);
        var lrt = navLine.rectTransform;
        lrt.anchorMin = new Vector2(0, 1); lrt.anchorMax = new Vector2(1, 1);
        lrt.pivot = new Vector2(0.5f, 1); lrt.anchoredPosition = Vector2.zero; lrt.sizeDelta = new Vector2(0, 1);

        string[] navNames = { "Cronómetro", "Proyectos", "Reportes", "Ajustes" };
        Sprite[] navSprites = { sClock, sGrid, sChart, sUser };
        float[] navX = { 57, 158, 253, 342 };
        var navButtons = new Button[4];
        var navIcons = new Image[4];
        var navLabels = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            var item = Img(root, "Tab_" + navNames[i], null, new Color(0, 0, 0, 0));
            item.raycastTarget = true;
            Bottom(item.rectTransform, navX[i], 829, 84, 50);
            navButtons[i] = item.gameObject.AddComponent<Button>();
            navButtons[i].transition = Selectable.Transition.None;
            var c = i == 0 ? Accent : NavInactive;
            navIcons[i] = Img(item.transform, "Icono", navSprites[i], c);
            Center(navIcons[i].rectTransform, 0, 10, 20, 20);
            navLabels[i] = Txt(item.transform, "Texto", navNames[i], font, 10, c, FontStyles.Normal, TextAlignmentOptions.Center);
            Center(navLabels[i].rectTransform, 0, -11, 84, 14);
        }

        var home = Img(root, "IndicadorInicio", sPill, Hex(0x3B3B4A), true);
        Bottom(home.rectTransform, 195, 873, 128, 4);

        // ---------- Lógica ----------
        var logic = canvasGO.AddComponent<CronometroUGUI>();
        logic.timerText = timer;
        logic.millisText = ms;
        logic.progressFill = fill;
        logic.progressStartCap = capStart.rectTransform;
        logic.progressEndCap = capEnd.rectTransform;
        logic.capRadius = capR;
        logic.ringGroup = ringGroup;
        logic.ringArea = ringArea;
        logic.playPauseButton = pause;
        logic.playPauseIcon = pauseIcon;
        logic.playPauseLabel = pauseLabel;
        logic.pauseSprite = sPause;
        logic.playSprite = sPlay;
        logic.lapButton = lap;
        logic.quitButton = quit;
        logic.backButton = backBtn;
        logic.lapsCountText = lapsCount;
        logic.emptyState = empty.gameObject;
        logic.lapsScroll = scroll;
        logic.lapsContent = content;
        logic.rowSprite = sRounded;
        logic.navButtons = navButtons;
        logic.navIcons = navIcons;
        logic.navLabels = navLabels;
        logic.screens = new[] { homeScreen.gameObject, projectsScreen.gameObject, reportsScreen.gameObject, settingsScreen.gameObject };
        logic.titleText = title;
        logic.badge = badge.gameObject;
        logic.projectTimeText = projTime;
        logic.projectLapsText = projLaps;
        logic.projectStateText = projState;
        logic.projectOpenButton = projOpen;
        logic.reportTotalText = repTotal;
        logic.reportLapsText = repLaps;
        logic.reportBestText = repBest;
        logic.reportWorstText = repWorst;
        logic.reportAverageText = repAvg;
        logic.autoStartSwitch = swAuto;
        logic.keepAwakeSwitch = swAwake;
        logic.vibrateSwitch = swVibrate;
        logic.resetDataButton = resetBtn;

        var fitter = canvasGO.AddComponent<PantallaMovil>();
        fitter.telefono = phone;
        fitter.anchoReferencia = RefW;
        fitter.altoReferencia = RefH;

        // App de móvil en vertical
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        GameViewVertical();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = canvasGO;
        Debug.Log("[Cronómetro] UI de Stitch construida en " + scene.name + ". Pon la vista Game en vertical (p. ej. 1080x2400) y dale a Play.");
    }

    // ---------- Vista Game en vertical ----------

    const int GameW = 1080, GameH = 2400;

    [MenuItem("Tools/Cronómetro/Vista Game en vertical (1080x2400)")]
    public static void GameViewVertical()
    {
        try
        {
            var asm = typeof(EditorWindow).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = single.GetProperty("instance").GetValue(null);
            var group = sizesType.GetProperty("currentGroup").GetValue(sizes);
            var groupType = group.GetType();
            var getTotal = groupType.GetMethod("GetTotalCount");
            var getSize = groupType.GetMethod("GetGameViewSize");

            int index = -1, total = (int)getTotal.Invoke(group, null);
            for (int i = 0; i < total; i++)
            {
                var s = getSize.Invoke(group, new object[] { i });
                var st = s.GetType();
                if ((int)st.GetProperty("width").GetValue(s) == GameW && (int)st.GetProperty("height").GetValue(s) == GameH)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var kindType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { kindType, typeof(int), typeof(int), typeof(string) });
                var newSize = ctor.Invoke(new object[] { Enum.Parse(kindType, "FixedResolution"), GameW, GameH, "Móvil vertical" });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                sizesType.GetMethod("SaveToHDD")?.Invoke(sizes, null);
                index = (int)getTotal.Invoke(group, null) - 1;
            }

            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType, false, null, false);
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var prop = gvType.GetProperty("selectedSizeIndex", F);
            if (prop != null && prop.CanWrite) prop.SetValue(gv, index);
            else gvType.GetMethod("SizeSelectionCallback", F)?.Invoke(gv, new object[] { index, null });
            gv.Repaint();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Cronómetro] No pude poner la vista Game en vertical automáticamente (" + e.Message +
                             "). Elige una resolución vertical, p. ej. 1080x2400, en el desplegable de la vista Game.");
        }
    }

    // ---------- Pantallas extra ----------

    static readonly Color Good = Hex(0x4ADE80);
    static readonly Color SwitchOffCol = Hex(0x2A2A3A);

    static RectTransform NewScreen(Transform root, string name)
    {
        var s = NewRT(name, root);
        Stretch(s);
        return s;
    }

    static TextMeshProUGUI SectionLabel(Transform parent, string text, TMP_FontAsset font, float y)
    {
        var t = Txt(parent, "Seccion", text, font, 12, GreyDim, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        t.characterSpacing = 4;
        Top(t.rectTransform, 195, y, 318, 20);
        return t;
    }

    // Tarjeta redondeada con borde (coordenadas del prototipo, anclada arriba)
    static Image Card(Transform parent, string name, Sprite rounded, float y, float h, float x = 195, float w = 318)
    {
        var border = Img(parent, name, rounded, BtnBorder, true);
        Top(border.rectTransform, x, y, w, h);
        var fill = Img(border.transform, "Relleno", rounded, BtnFill, true);
        Stretch(fill.rectTransform, 1f);
        return border;
    }

    static TextMeshProUGUI CardText(Transform card, string name, string text, TMP_FontAsset font, float size, Color color,
        FontStyles style, TextAlignmentOptions align, float x, float y, float w, float h)
    {
        var t = Txt(card, name, text, font, size, color, style, align);
        Center(t.rectTransform, x, y, w, h);
        return t;
    }

    static RectTransform BuildProjectsScreen(Transform root, TMP_FontAsset font, Sprite rounded, Sprite pill, Sprite dotRing,
        out TMP_Text time, out TMP_Text laps, out TMP_Text state, out Button open)
    {
        var s = NewScreen(root, "PantallaProyectos");
        SectionLabel(s, "PROYECTO ACTIVO", font, 125);

        var card = Card(s, "TarjetaProyecto", rounded, 215, 130);
        card.raycastTarget = true;
        open = card.gameObject.AddComponent<Button>();
        open.targetGraphic = card.transform.Find("Relleno").GetComponent<Image>();
        open.navigation = new Navigation { mode = Navigation.Mode.None };

        var dot = Img(card.transform, "Icono", dotRing, Accent);
        Center(dot.rectTransform, -137, 37, 14, 14);
        CardText(card.transform, "Nombre", "Rasion Project", font, 16, White, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, -10, 37, 230, 22);
        CardText(card.transform, "Categoria", "UI Design", font, 12, Grey, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, -10, 15, 230, 18);

        var b = Img(card.transform, "BadgeWork", pill, BadgeBorder, true);
        Center(b.rectTransform, 118, 37, 54, 22);
        var bf = Img(b.transform, "Relleno", pill, BadgeFill, true);
        Stretch(bf.rectTransform, 1.2f);
        var bt = Txt(b.transform, "Texto", "WORK", font, 10, BadgeText, FontStyles.Normal, TextAlignmentOptions.Center);
        bt.characterSpacing = 6;
        Stretch(bt.rectTransform);

        var line = Img(card.transform, "Linea", null, NavLine);
        Center(line.rectTransform, 0, -5, 286, 1);

        time = CardText(card.transform, "Tiempo", "00:00.00", font, 22, White, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, -40, -33, 230, 30);
        state = CardText(card.transform, "Estado", "SIN EMPEZAR", font, 10, NavInactive, FontStyles.Normal, TextAlignmentOptions.MidlineRight, 70, -26, 150, 16);
        ((TextMeshProUGUI)state).characterSpacing = 4;
        laps = CardText(card.transform, "Vueltas", "0 vueltas", font, 12, Accent, FontStyles.Normal, TextAlignmentOptions.MidlineRight, 70, -44, 150, 16);

        var hint = Txt(s, "Ayuda", "Toca el proyecto para volver al cronómetro", font, 12, Muted, FontStyles.Italic, TextAlignmentOptions.Center);
        Top(hint.rectTransform, 195, 305, 318, 20);
        return s;
    }

    static RectTransform BuildReportsScreen(Transform root, TMP_FontAsset font, Sprite rounded,
        out TMP_Text total, out TMP_Text laps, out TMP_Text best, out TMP_Text worst, out TMP_Text avg)
    {
        var s = NewScreen(root, "PantallaReportes");
        SectionLabel(s, "RESUMEN DE LA SESIÓN", font, 125);

        total = StatTile(s, "TiempoTotal", "Tiempo total", font, rounded, 195, 195, 318, 30, White);
        laps = StatTile(s, "NumVueltas", "Vueltas", font, rounded, 112.5f, 290, 153, 22, White);
        avg = StatTile(s, "Media", "Media por vuelta", font, rounded, 277.5f, 290, 153, 22, Accent);
        best = StatTile(s, "MasRapida", "Vuelta más rápida", font, rounded, 112.5f, 385, 153, 22, Good);
        worst = StatTile(s, "MasLenta", "Vuelta más lenta", font, rounded, 277.5f, 385, 153, 22, BadgeText);

        var hint = Txt(s, "Ayuda", "Se actualiza en tiempo real mientras el cronómetro corre", font, 12, Muted, FontStyles.Italic, TextAlignmentOptions.Center);
        Top(hint.rectTransform, 195, 455, 318, 20);
        return s;
    }

    static TMP_Text StatTile(Transform parent, string name, string label, TMP_FontAsset font, Sprite rounded,
        float x, float y, float w, float valueSize, Color valueColor)
    {
        var card = Card(parent, name, rounded, y, 80, x, w);
        float left = -w / 2f + 16f;
        var l = Txt(card.transform, "Etiqueta", label, font, 11, GreyDim, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        Center(l.rectTransform, left + (w - 32f) / 2f, 18, w - 32f, 16);
        var v = Txt(card.transform, "Valor", "--", font, valueSize, valueColor, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
        Center(v.rectTransform, left + (w - 32f) / 2f, -10, w - 32f, 34);
        return v;
    }

    static RectTransform BuildSettingsScreen(Transform root, TMP_FontAsset font, Sprite rounded, Sprite pill, Sprite circle,
        out Button autoStart, out Button keepAwake, out Button vibrate, out Button reset)
    {
        var s = NewScreen(root, "PantallaAjustes");
        SectionLabel(s, "PREFERENCIAS", font, 125);

        autoStart = SettingRow(s, "AjusteAutoInicio", "Iniciar automáticamente", font, rounded, pill, circle, 180);
        keepAwake = SettingRow(s, "AjustePantalla", "Mantener pantalla encendida", font, rounded, pill, circle, 240);
        vibrate = SettingRow(s, "AjusteVibrar", "Vibrar al marcar vuelta", font, rounded, pill, circle, 300);

        SectionLabel(s, "DATOS", font, 365);
        var rb = Img(s, "BotonReiniciar", rounded, BadgeBorder, true);
        rb.raycastTarget = true;
        Top(rb.rectTransform, 195, 410, 318, 52);
        var rf = Img(rb.transform, "Relleno", rounded, BadgeFill, true);
        Stretch(rf.rectTransform, 1f);
        var rt = Txt(rb.transform, "Texto", "Reiniciar cronómetro y vueltas", font, 14, BadgeText, FontStyles.Normal, TextAlignmentOptions.Center);
        Stretch(rt.rectTransform);
        reset = rb.gameObject.AddComponent<Button>();
        reset.targetGraphic = rf;
        reset.navigation = new Navigation { mode = Navigation.Mode.None };

        var ver = Txt(s, "Version", "Cronómetro · v1.0", font, 11, Muted, FontStyles.Normal, TextAlignmentOptions.Center);
        Top(ver.rectTransform, 195, 470, 318, 18);
        return s;
    }

    static Button SettingRow(Transform parent, string name, string label, TMP_FontAsset font, Sprite rounded, Sprite pill, Sprite circle, float y)
    {
        var card = Card(parent, name, rounded, y, 52);
        CardText(card.transform, "Texto", label, font, 14, White, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, -35, 0, 216, 22);

        var track = Img(card.transform, "Interruptor", pill, SwitchOffCol, true);
        track.raycastTarget = true;
        Center(track.rectTransform, 121, 0, 44, 24);
        var knob = Img(track.transform, "Bola", circle, Color.white);
        Center(knob.rectTransform, -10, 0, 18, 18);
        var btn = track.gameObject.AddComponent<Button>();
        btn.targetGraphic = track;
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        return btn;
    }

    // ---------- Helpers ----------

    static Button RoundButton(Transform root, string name, float x, Sprite circle, Sprite icon, Color iconColor, float iconSize,
        string label, TMP_FontAsset font, out Image iconImg, out TMP_Text labelTxt)
    {
        var border = Img(root, name, circle, BtnBorder);
        border.raycastTarget = true;
        Bottom(border.rectTransform, x, 728, 64, 64);
        var inner = Img(border.transform, "Relleno", circle, BtnFill);
        Center(inner.rectTransform, 0, 0, 61, 61);
        iconImg = Img(border.transform, "Icono", icon, iconColor);
        iconImg.preserveAspect = true;
        Center(iconImg.rectTransform, 0, 0, iconSize, iconSize);
        var btn = border.gameObject.AddComponent<Button>();
        btn.targetGraphic = inner;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.3f, 1.3f, 1.45f, 1f);
        cb.pressedColor = new Color(1.8f, 1.7f, 2.3f, 1f);
        cb.selectedColor = Color.white;
        cb.colorMultiplier = 1f;
        btn.colors = cb;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };

        labelTxt = Txt(root, name + "_Texto", label, font, 12, Hex(0xC9C9D3), FontStyles.Normal, TextAlignmentOptions.Center);
        Bottom(labelTxt.rectTransform, x, 776, 100, 18);
        return btn;
    }

    static RectTransform NewRT(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
    {
        var rt = NewRT(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
        FontStyles style, TextAlignmentOptions align)
    {
        var rt = NewRT(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Center(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Coordenadas del prototipo (390x884, origen arriba-izquierda), anclado arriba
    static void Top(RectTransform rt, float x, float yFromTop, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x - RefW / 2f, -yFromTop);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Igual pero anclado abajo (para que en pantallas más altas se quede pegado abajo)
    static void Bottom(RectTransform rt, float x, float yFromTop, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x - RefW / 2f, RefH - yFromTop);
        rt.sizeDelta = new Vector2(w, h);
    }

    static Sprite LoadSprite(string file, Vector4 border)
    {
        string path = Dir + file;
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            bool changed = ti.textureType != TextureImporterType.Sprite
                           || ti.spriteImportMode != SpriteImportMode.Single
                           || ti.mipmapEnabled
                           || ti.spriteBorder != border
                           || ti.textureCompression != TextureImporterCompression.Uncompressed;
            if (changed)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.spriteBorder = border;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!s) Debug.LogWarning("[Cronómetro] No encuentro el sprite " + path);
        return s;
    }

    static Sprite LoadAnySprite(string path)
    {
        var s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (!s) Debug.LogWarning("[Cronómetro] No encuentro el sprite " + path);
        return s;
    }

    static void EnsureEventSystem()
    {
        var es = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
        if (es) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }
}
