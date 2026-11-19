using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    [DefaultExecutionOrder(50)]
    public class HUDController : MonoBehaviour
    {
        public ResourceBar healthBar;
        public ResourceBar waterBar;
        public ResourceBar electricityBar;
        public DashIndicator dash;
        public SlideIndicator slide;
        public ChargeBar charge;
        public WallRunIndicator wallRun;
        public WeaponHud weapons;
        public ChipHud chips;
        public RageHud rage;
        public PointsHud points;
        public Image memoryOverlay;
        public Image rageOverlay;
        public Text ammoText;
        public Text titleText;
        public Text fpsText;
        public Text taskText;
        public Image tint;

        public static Sprite BarSprite;
        public static Sprite PipSprite;

        PlayerResources resources;
        PlayerMotor motor;
        float fpsTimer;
        int frames;
        float fps = 60f;

        static Sprite White => BarSprite != null ? BarSprite : PrototypeAssets.White;
        static Sprite Circle => PipSprite != null ? PipSprite : PrototypeAssets.Circle;

        void Awake()
        {
            Application.targetFrameRate = QualitySettings.vSyncCount > 0 ? -1 : 60;
        }

        void OnEnable()
        {
            Bind();
        }

        void OnDisable()
        {
            Unbind();
        }

        void Start()
        {
            if (titleText != null)
                titleText.text = "STEAMBLOOD — PROTOTYPE";
            if (wallRun == null)
                wallRun = MakeWallRun((RectTransform)transform);
            if (weapons == null)
                weapons = WeaponHud.Create((RectTransform)transform, ammoText);
            if (chips == null)
                chips = ChipHud.Create((RectTransform)transform);
            if (rage == null)
                rage = RageHud.Create((RectTransform)transform);
            if (points == null)
                points = GetComponentInChildren<PointsHud>(true);
            if (points == null)
                points = PointsHud.Create((RectTransform)transform);
            SoftenBars();
            EnsureTask();
            MountVisor();
            if (memoryOverlay == null)
                memoryOverlay = MakeOverlay("MemoryVeil", new Color(0.02f, 0.1f, 0.04f, 0.4f));
            if (rageOverlay == null)
                rageOverlay = MakeOverlay("RageVeil", new Color(0.5f, 0.02f, 0.02f, 0f));
            PushAll();
        }

        void Update()
        {
            if (!visorMounted)
                MountVisor();
            frames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.25f)
            {
                fps = frames / fpsTimer;
                frames = 0;
                fpsTimer = 0f;
            }
            if (fpsText != null)
                fpsText.text = $"{Mathf.RoundToInt(fps)} FPS";
            GlitchBars();

            if (resources == null || motor == null)
                Bind();

            if (weapons != null)
                weapons.Refresh();
            RefreshLoadout();
            if (chips != null)
                chips.Refresh();
            if (rage != null)
                rage.Refresh();
            PulseMemory();
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                if (bannerTimer <= 0f && bannerText != null)
                    bannerText.gameObject.SetActive(false);
            }
            if (weapons == null && resources != null && ammoText != null)
                ammoText.text = $"PISTOL  {resources.Magazine}/{resources.Reserve}";

            if (motor != null)
            {
                charge?.SetCharge(motor.Charge01, motor.IsCharging);
                slide?.SetReady(motor.SlideReady01);
                wallRun?.Set(motor.WallRunRemaining01, motor.IsWallRunning);
            }
            TickTask();
            TickMarks();
            RefreshGod();
            RefreshPrompt();
            PulseDanger();
        }

        Image lowHpVeil;
        Text lastChanceText;
        static Sprite vignetteSprite;

        void PulseDanger()
        {
            if (lowHpVeil == null)
            {
                lowHpVeil = MakeOverlay("LowHealthVeil", new Color(0.7f, 0.04f, 0.04f, 0f));
                lowHpVeil.sprite = VignetteSprite();
                lowHpVeil.gameObject.SetActive(false);
            }
            bool rage = RageSystem.Instance != null && RageSystem.Instance.Blend > 0.15f;
            float hp = resources != null && resources.MaxHealth > 1f ? resources.Health / resources.MaxHealth : 1f;
            bool low = hp > 0.01f && hp < 0.25f;
            lowHpVeil.gameObject.SetActive(rage || low);
            if (rage || low)
            {
                float pulse = 0.45f + Mathf.PingPong(Time.unscaledTime * 2.4f, 0.4f);
                lowHpVeil.color = rage
                    ? new Color(1f, 0.78f, 0.15f, pulse * RageSystem.Instance.Blend)
                    : new Color(0.75f, 0.04f, 0.05f, pulse);
            }

            var guns = motor != null ? motor.GetComponent<WeaponManager>() : null;
            var pistol = guns != null && guns.slots != null && guns.slots.Length > 0 ? guns.slots[0] as Pistol : null;
            bool chance = pistol != null && pistol.LastChanceReady;
            if (lastChanceText == null)
            {
                lastChanceText = MakeText(transform, "LastChance", "ПОСЛЕДНИЙ ШАНС", 28, new Color(1f, 0.75f, 0.2f, 1f), TextAnchor.MiddleCenter);
                var rt = lastChanceText.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.72f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(560f, 48f);
                lastChanceText.gameObject.SetActive(false);
            }
            bool spent = Pistol.SpentNotice > 0f;
            if (spent)
                Pistol.SpentNotice -= Time.unscaledDeltaTime;
            bool show = chance || spent;
            if (lastChanceText.gameObject.activeSelf != show)
                lastChanceText.gameObject.SetActive(show);
            if (spent)
            {
                lastChanceText.text = "ПОСЛЕДНИЙ ШАНС ИСПОЛЬЗОВАН";
                lastChanceText.color = new Color(0.62f, 0.5f, 0.32f, 1f);
            }
            else if (chance)
            {
                lastChanceText.text = "ПОСЛЕДНИЙ ШАНС";
                float blink = 0.35f + Mathf.PingPong(Time.unscaledTime * 4f, 0.65f);
                lastChanceText.color = new Color(1f, 0.78f, 0.22f, blink);
            }
        }

        static Sprite VignetteSprite()
        {
            if (vignetteSprite != null)
                return vignetteSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (n - 1f) * 2f - 1f;
                    float v = y / (n - 1f) * 2f - 1f;
                    float edge = Mathf.Clamp01((Mathf.Sqrt(u * u + v * v) - 0.35f) / 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, edge * edge));
                }
            }
            tex.Apply();
            vignetteSprite = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f));
            return vignetteSprite;
        }

        void RefreshGod()
        {
            if (godText == null)
                godText = MakeText(transform, "GodMode", "НЕУЯЗВИМ  ·  F8", 20, new Color(1f, 0.55f, 0.35f, 1f), TextAnchor.MiddleCenter);
            var rt = godText.rectTransform;
            if (rt.anchoredPosition.y < 1f)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 22f);
                rt.sizeDelta = new Vector2(280f, 28f);
            }
            bool on = resources != null && resources.GodMode;
            if (godText.gameObject.activeSelf != on)
                godText.gameObject.SetActive(on);
        }

        public bool Memory { get; private set; }
        public bool Menu { get; private set; }
        public bool Story { get; private set; }
        public bool Rewind { get; private set; }
        public string Banner => bannerText != null && bannerText.gameObject.activeSelf ? bannerText.text : "";
        public string Prompt => promptText != null && promptText.gameObject.activeSelf ? promptText.text : "";
        Text promptText;
        Image[] streaks;
        Text bannerText;
        Text godText;
        float bannerTimer;

        public void SetMemory(bool on)
        {
            Memory = on;
            ApplyChrome();
            if (memoryOverlay != null)
                memoryOverlay.gameObject.SetActive(on);
        }

        public void SetMenu(bool on)
        {
            Menu = on;
            ApplyChrome();
        }

        public void SetStory(bool on)
        {
            Story = on;
            ApplyChrome();
        }

        string taskMessage;
        RectTransform taskPlate;
        Image taskFill;
        float taskTarget;
        float taskShown = -1f;
        bool visorMounted;
        const float VisorDistance = 1.2f;
        Vector3 visorRest = new Vector3(0f, 0f, VisorDistance);
        Quaternion visorRestRot = Quaternion.Euler(1.5f, 0f, 0f);
        Text weaponTitle;
        Text questHeader;
        bool laidOut;
        Quaternion lastCamRot;
        bool haveCamRot;
        Vector3 lagShift;
        Vector2 lagTilt;
        RectTransform markRoot;
        readonly System.Collections.Generic.List<VisorMark> visorMarks = new System.Collections.Generic.List<VisorMark>();

        public void SetTask(string message)
        {
            SetTask(message, 0f);
        }

        public void SetTask(string message, float progress)
        {
            taskMessage = message ?? "";
            taskTarget = string.IsNullOrEmpty(taskMessage) ? 0f : Mathf.Clamp01(progress);
            if (taskShown < 0f)
                taskShown = taskTarget;
            EnsureTask();
            ApplyChrome();
        }

        void SoftenBars()
        {
            LayoutReadout();
        }

        void LayoutReadout()
        {
            PlaceBar(healthBar, new Vector2(40f, 156f), "HP", new Color(0.9f, 0.18f, 0.2f, 1f));
            PlaceBar(waterBar, new Vector2(40f, 100f), "Lb", new Color(0.28f, 0.72f, 0.98f, 1f));
            PlaceBar(electricityBar, new Vector2(40f, 44f), "Mah", new Color(0.95f, 0.9f, 0.22f, 1f));
            PlaceAmmo();
            PlaceSideWidgets();
            PlaceStatGlass();
            laidOut = healthBar != null;
        }

        void GlitchBars()
        {
            float hurt = WorldLook.Instance != null ? WorldLook.Instance.Hurt : 0f;
            Nudge(healthBar, new Vector2(40f, 156f), hurt);
            Nudge(waterBar, new Vector2(40f, 100f), hurt);
            Nudge(electricityBar, new Vector2(40f, 44f), hurt);
        }

        static void Nudge(ResourceBar bar, Vector2 rest, float hurt)
        {
            if (bar == null)
                return;
            var rt = bar.GetComponent<RectTransform>();
            if (hurt > 0.05f)
                rt.anchoredPosition = rest + new Vector2(Random.Range(-6f, 6f), Random.Range(-3f, 3f));
            else
                rt.anchoredPosition = rest;
        }

        void PlaceBar(ResourceBar bar, Vector2 pos, string caption, Color fill)
        {
            if (bar == null)
                return;
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(390f, 16f);
            bar.Configure(caption, fill, new Color(0.06f, 0.05f, 0.05f, 0.72f));
            if (bar.number == null)
                return;
            var text = bar.number.rectTransform;
            text.anchorMin = text.anchorMax = new Vector2(0f, 0f);
            text.pivot = new Vector2(0f, 1f);
            text.anchoredPosition = new Vector2(0f, -2f);
            text.sizeDelta = new Vector2(390f, 22f);
            bar.number.alignment = TextAnchor.UpperLeft;
            bar.number.fontSize = 18;
            bar.number.color = fill;
        }

        void PlaceAmmo()
        {
            if (ammoText != null)
            {
                var rt = ammoText.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-40f, 28f);
                rt.sizeDelta = new Vector2(520f, 72f);
                ammoText.fontSize = 52;
                ammoText.alignment = TextAnchor.LowerRight;
                ammoText.color = new Color(0.96f, 0.94f, 0.88f, 1f);
            }
            if (weaponTitle == null)
            {
                weaponTitle = MakeText(transform, "WeaponTitle", "", 22, new Color(1f, 0.82f, 0.46f, 1f), TextAnchor.LowerRight);
                weaponTitle.gameObject.SetActive(false);
            }
            var title = weaponTitle.rectTransform;
            title.anchorMin = title.anchorMax = new Vector2(1f, 0f);
            title.pivot = new Vector2(1f, 0f);
            title.anchoredPosition = new Vector2(-40f, 104f);
            title.sizeDelta = new Vector2(560f, 32f);
        }

        void PlaceSideWidgets()
        {
            if (chips != null)
            {
                var rt = chips.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(40f, 230f);
            }
            if (weapons != null)
            {
                var rt = weapons.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-40f, 168f);
            }
            if (fpsText != null)
            {
                var rt = fpsText.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(40f, -18f);
                rt.sizeDelta = new Vector2(160f, 24f);
                fpsText.alignment = TextAnchor.UpperLeft;
            }
            if (titleText != null)
                titleText.gameObject.SetActive(false);
        }

        void PlaceStatGlass()
        {
            var glass = transform.Find("StatGlass") as RectTransform;
            if (glass == null)
            {
                var image = MakeImage(transform, "StatGlass", White, new Color(0f, 0f, 0f, 0f));
                glass = image.rectTransform;
                image.transform.SetAsFirstSibling();
            }
            var plate = glass.GetComponent<Image>();
            if (plate != null)
                plate.color = new Color(0f, 0f, 0f, 0f);
            glass.anchorMin = glass.anchorMax = new Vector2(0f, 0f);
            glass.pivot = new Vector2(0f, 0f);
            glass.anchoredPosition = new Vector2(24f, 16f);
            glass.sizeDelta = new Vector2(424f, 176f);
        }

        void RefreshLoadout()
        {
            if (!laidOut)
                LayoutReadout();
            var guns = motor != null ? motor.GetComponent<WeaponManager>() : null;
            var gun = guns != null ? guns.Current : null;
            bool armed = gun != null && gun.data != null && !(gun is EmptyHolster);
            if (weaponTitle != null)
            {
                weaponTitle.gameObject.SetActive(armed && !Memory && !Menu && !Story);
                weaponTitle.text = armed ? gun.WeaponName.ToUpper() : "";
            }
            if (ammoText == null)
                return;
            if (!armed)
            {
                ammoText.text = "—";
                return;
            }
            int spare = gun.Reserve;
            if (gun is SteamRifle rifle)
                spare = rifle.Balloons;
            ammoText.text = gun.Ammo + " / " + spare;
        }

        void EnsureTask()
        {
            if (taskPlate == null)
            {
                var plate = new GameObject("TaskPlate", typeof(RectTransform));
                plate.transform.SetParent(transform, false);
                taskPlate = plate.GetComponent<RectTransform>();
                var glass = MakeImage(taskPlate, "Glass", White, new Color(0.03f, 0.03f, 0.04f, 0.45f));
                Stretch(glass.rectTransform);
                questHeader = MakeText(taskPlate, "Header", "ЗАДАНИЯ", 20, new Color(1f, 0.78f, 0.38f, 1f), TextAnchor.UpperLeft);
                var headerRt = questHeader.rectTransform;
                headerRt.anchorMin = headerRt.anchorMax = new Vector2(0f, 1f);
                headerRt.pivot = new Vector2(0f, 1f);
                headerRt.anchoredPosition = new Vector2(16f, -12f);
                headerRt.sizeDelta = new Vector2(360f, 26f);
                taskText = MakeText(taskPlate, "Task", "Нет активных", 18, new Color(0.45f, 0.95f, 1f, 1f), TextAnchor.UpperLeft);
                taskText.horizontalOverflow = HorizontalWrapMode.Wrap;
                var textRt = taskText.rectTransform;
                textRt.anchorMin = new Vector2(0f, 1f);
                textRt.anchorMax = new Vector2(1f, 1f);
                textRt.pivot = new Vector2(0f, 1f);
                textRt.anchoredPosition = new Vector2(16f, -50f);
                textRt.sizeDelta = new Vector2(-32f, 64f);
                var track = MakeImage(taskPlate, "Track", White, new Color(0.1f, 0.08f, 0.07f, 0.9f));
                var trackRt = track.rectTransform;
                trackRt.anchorMin = new Vector2(0f, 0f);
                trackRt.anchorMax = new Vector2(1f, 0f);
                trackRt.pivot = new Vector2(0.5f, 0f);
                trackRt.anchoredPosition = new Vector2(0f, 14f);
                trackRt.sizeDelta = new Vector2(-32f, 8f);
                taskFill = MakeImage(trackRt, "Fill", White, new Color(1f, 0.78f, 0.42f, 1f));
                taskFill.type = Image.Type.Filled;
                taskFill.fillMethod = Image.FillMethod.Horizontal;
                taskFill.fillAmount = 0f;
                Stretch(taskFill.rectTransform, 1f, 1f, 1f, 1f);
            }
            taskPlate.anchorMin = taskPlate.anchorMax = new Vector2(1f, 1f);
            taskPlate.pivot = new Vector2(1f, 1f);
            taskPlate.anchoredPosition = new Vector2(-36f, -28f);
            taskPlate.sizeDelta = new Vector2(440f, 156f);
            if (taskText != null)
                taskText.text = string.IsNullOrEmpty(taskMessage) ? "Нет активных" : taskMessage;
        }

        void TickTask()
        {
            if (taskFill == null)
                return;
            if (taskShown < 0f)
                taskShown = taskTarget;
            taskShown = Mathf.Lerp(taskShown, taskTarget, 1f - Mathf.Exp(-4.5f * Time.unscaledDeltaTime));
            if (Mathf.Abs(taskShown - taskTarget) < 0.002f)
                taskShown = taskTarget;
            taskFill.fillAmount = taskShown;
            float glow = 0.72f + Mathf.PingPong(Time.unscaledTime * 0.7f, 0.28f);
            taskFill.color = new Color(1f, 0.8f, 0.46f, glow);
        }

        void MountVisor()
        {
            if (visorMounted)
                return;
            var rim = transform.Find("VisorRim");
            if (rim != null)
                Destroy(rim.gameObject);
            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.pixelPerfect = false;
                canvas.worldCamera = null;
            }
            if (transform.parent != null)
                transform.SetParent(null, false);
            var rt = (RectTransform)transform;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.enabled = true;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
            }
            visorMounted = true;
            PlaceStatGlass();
        }

        void LateUpdate()
        {
        }

        void TickMarks()
        {
            if (!visorMounted || Story || Menu)
            {
                if (markRoot != null)
                    markRoot.gameObject.SetActive(false);
                return;
            }
            var cam = Camera.main;
            if (cam == null)
                return;
            if (markRoot == null)
            {
                var go = new GameObject("Marks", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                markRoot = go.GetComponent<RectTransform>();
                Stretch(markRoot);
            }
            markRoot.gameObject.SetActive(true);
            int used = 0;
            var list = WeaponPickup.Marks;
            for (int i = 0; i < list.Count; i++)
            {
                var pick = list[i];
                if (pick == null || !pick.isActiveAndEnabled)
                    continue;
                var mark = BorrowMark(used++);
                mark.gameObject.SetActive(true);
                mark.label.text = pick.banner;
                mark.label.color = pick.markColor;
                mark.diamond.color = pick.markColor;
                Vector3 world = pick.transform.position + Vector3.up * 1.7f;
                Vector3 vp = cam.WorldToViewportPoint(world);
                bool behind = vp.z < 0.05f;
                Vector2 p = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                if (behind)
                    p = -p;
                bool edge = behind || Mathf.Abs(p.x) > 0.42f || Mathf.Abs(p.y) > 0.38f;
                if (edge)
                {
                    if (p.sqrMagnitude < 0.0001f)
                        p = Vector2.up;
                    float limit = 0.4f;
                    float scale = Mathf.Max(Mathf.Abs(p.x) / limit, Mathf.Abs(p.y) / (limit * 0.9f), 1f);
                    p /= scale;
                }
                var rt = mark.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(p.x * 1920f, p.y * 1080f);
                float dist = Vector3.Distance(cam.transform.position, pick.transform.position);
                mark.distance.text = Mathf.CeilToInt(dist) + " м";
            }
            for (int i = used; i < visorMarks.Count; i++)
                visorMarks[i].gameObject.SetActive(false);
        }

        VisorMark BorrowMark(int index)
        {
            while (visorMarks.Count <= index)
            {
                var go = new GameObject("Mark", typeof(RectTransform));
                go.transform.SetParent(markRoot, false);
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(160f, 64f);
                var diamond = MakeImage(rt, "Diamond", White, Color.white);
                var diamondRt = diamond.rectTransform;
                diamondRt.anchorMin = diamondRt.anchorMax = new Vector2(0.5f, 1f);
                diamondRt.sizeDelta = new Vector2(16f, 16f);
                diamondRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var caption = MakeText(rt, "Name", "", 18, Color.white, TextAnchor.MiddleCenter);
                var captionRt = caption.rectTransform;
                captionRt.anchorMin = captionRt.anchorMax = new Vector2(0.5f, 0.5f);
                captionRt.anchoredPosition = new Vector2(0f, -6f);
                captionRt.sizeDelta = new Vector2(180f, 28f);
                var distance = MakeText(rt, "Distance", "", 14, new Color(0.9f, 0.86f, 0.75f, 0.9f), TextAnchor.MiddleCenter);
                var distanceRt = distance.rectTransform;
                distanceRt.anchorMin = distanceRt.anchorMax = new Vector2(0.5f, 0f);
                distanceRt.anchoredPosition = new Vector2(0f, 4f);
                distanceRt.sizeDelta = new Vector2(120f, 22f);
                var mark = go.AddComponent<VisorMark>();
                mark.label = caption;
                mark.distance = distance;
                mark.diamond = diamond;
                visorMarks.Add(mark);
            }
            return visorMarks[index];
        }

        public void ShowBanner(string message)
        {
            EnsureBanner();
            bannerText.text = message;
            bannerText.gameObject.SetActive(true);
            bannerTimer = 1.6f;
        }

        void ApplyChrome()
        {
            bool hide = Memory || Menu || Story;
            SetWidget(healthBar, !hide);
            SetWidget(waterBar, !hide);
            SetWidget(electricityBar, !hide);
            SetWidget(dash, !hide);
            SetWidget(slide, !hide);
            SetWidget(charge, !hide);
            SetWidget(wallRun, !hide);
            SetWidget(weapons, !hide);
            if (taskPlate != null)
                taskPlate.gameObject.SetActive(!hide);
            SetWidget(chips, !hide);
            SetWidget(rage, !hide);
            SetWidget(points, !hide);
            if (ammoText != null)
                ammoText.gameObject.SetActive(!hide);
            if (titleText != null)
                titleText.gameObject.SetActive(false);
            if (weaponTitle != null)
                weaponTitle.gameObject.SetActive(!hide && weaponTitle.text.Length > 0);
            if (fpsText != null)
                fpsText.gameObject.SetActive(!hide);
            var cross = transform.Find("Crosshair");
            if (cross != null)
                cross.gameObject.SetActive(!Menu);
        }

        void RefreshPrompt()
        {
            var focus = Interactable.Focus;
            bool show = focus != null && !Menu && !Memory;
            if (promptText == null)
            {
                promptText = MakeText(transform, "InteractPrompt", "E — взаимодействовать", 22, new Color(1f, 0.92f, 0.7f, 1f), TextAnchor.MiddleCenter);
                var rt = promptText.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.18f);
                rt.sizeDelta = new Vector2(640f, 36f);
                promptText.gameObject.SetActive(false);
            }
            if (promptText.gameObject.activeSelf != show)
                promptText.gameObject.SetActive(show);
            if (show)
                promptText.text = focus.Prompt;
        }

        void EnsureBanner()
        {
            if (bannerText != null)
                return;
            bannerText = MakeText(transform, "Banner", "ЧЕКПОИНТ", 28, new Color(1f, 0.86f, 0.45f, 1f), TextAnchor.MiddleCenter);
            var rt = bannerText.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.72f);
            rt.sizeDelta = new Vector2(520f, 48f);
            bannerText.gameObject.SetActive(false);
        }

        public void SetRewind(bool on)
        {
            Rewind = on;
            EnsureStreaks();
            if (streaks == null)
                return;
            for (int i = 0; i < streaks.Length; i++)
                streaks[i].gameObject.SetActive(on);
            var cross = transform.Find("Crosshair");
            if (cross != null)
                cross.SetAsLastSibling();
        }

        void EnsureStreaks()
        {
            if (streaks != null)
                return;
            streaks = new Image[6];
            for (int i = 0; i < streaks.Length; i++)
            {
                var image = MakeImage(transform, "RewindStreak", White, new Color(1f, 0.96f, 0.86f, 0.5f));
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(28f, 1700f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -16f);
                image.gameObject.SetActive(false);
                streaks[i] = image;
            }
        }

        void PulseMemory()
        {
            if (memoryOverlay != null)
            {
                memoryOverlay.gameObject.SetActive(Memory);
                if (Memory)
                {
                    float grade = FlashbackManager.Instance != null ? FlashbackManager.Instance.Grade : 1f;
                    float alpha = (0.32f + Mathf.Sin(Time.unscaledTime * 17f) * 0.08f) * grade;
                    memoryOverlay.color = new Color(0.02f, 0.12f, 0.05f, alpha);
                }
            }
            if (Rewind && streaks != null)
            {
                float slide = Mathf.Repeat(Time.unscaledTime * 920f, 280f);
                for (int i = 0; i < streaks.Length; i++)
                {
                    var rt = streaks[i].rectTransform;
                    rt.anchoredPosition = new Vector2(-980f + i * 280f + slide, 0f);
                }
            }
            if (rageOverlay != null)
            {
                float blend = RageSystem.Instance != null ? RageSystem.Instance.Blend : 0f;
                rageOverlay.gameObject.SetActive(blend > 0.02f);
                rageOverlay.color = new Color(0.55f, 0.02f, 0.02f, 0.42f * blend);
                var cross = transform.Find("Crosshair");
                if (cross != null)
                    cross.SetAsLastSibling();
            }
        }

        Image MakeOverlay(string name, Color color)
        {
            var image = MakeImage((RectTransform)transform, name, White, color);
            Stretch(image.rectTransform);
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            var cross = transform.Find("Crosshair");
            if (cross != null)
                cross.SetAsLastSibling();
            return image;
        }

        static void SetWidget(MonoBehaviour widget, bool on)
        {
            if (widget != null)
                widget.gameObject.SetActive(on);
        }

        public void SetTint(Color color, float alpha)
        {
            if (tint == null)
                return;
            color.a = Mathf.Clamp01(alpha);
            tint.color = color;
        }

        void Bind()
        {
            Unbind();
            resources = FindAnyObjectByType<PlayerResources>();
            motor = FindAnyObjectByType<PlayerMotor>();
            if (resources == null)
                return;
            resources.OnHealthChanged += OnHealth;
            resources.OnWaterChanged += OnWater;
            resources.OnElectricityChanged += OnElectricity;
            resources.OnDashChargeChanged += OnDash;
        }

        void Unbind()
        {
            if (resources == null)
                return;
            resources.OnHealthChanged -= OnHealth;
            resources.OnWaterChanged -= OnWater;
            resources.OnElectricityChanged -= OnElectricity;
            resources.OnDashChargeChanged -= OnDash;
        }

        void PushAll()
        {
            if (resources == null)
                return;
            float maxH = resources.MaxHealth;
            float maxW = resources.MaxWater;
            float maxE = resources.MaxElectricity;
            OnHealth(resources.Health, maxH);
            OnWater(resources.Water, maxW);
            OnElectricity(resources.Electricity, maxE);
            int maxDash = resources.settings != null ? resources.settings.maxDashCharges : 2;
            OnDash(resources.DashCharges, maxDash, resources.DashRecharge01);
        }

        void OnHealth(float current, float max) => healthBar?.SetValue(current, max);
        void OnWater(float current, float max) => waterBar?.SetValue(current, max);
        void OnElectricity(float current, float max) => electricityBar?.SetValue(current, max);
        void OnDash(int charges, int max, float recharge01) => dash?.Set(charges, max, recharge01);

        public void BuildChildren()
        {
            var root = transform as RectTransform;
            if (root == null)
                return;

            tint = MakeImage(root, "FinisherTint", White, new Color(0f, 0f, 0f, 0f));
            Stretch(tint.rectTransform);

            healthBar = MakeBar(root, "HealthBar", "HP", new Vector2(28f, -28f),
                new Color(0.82f, 0.16f, 0.18f, 1f), new Color(0.55f, 0.38f, 0.18f, 1f));
            waterBar = MakeBar(root, "WaterBar", "WATER", new Vector2(28f, -70f),
                new Color(0.2f, 0.78f, 0.9f, 1f), new Color(0.55f, 0.4f, 0.2f, 1f));
            electricityBar = MakeBar(root, "ElectricityBar", "ELEC", new Vector2(28f, -112f),
                new Color(0.95f, 0.2f, 0.72f, 1f), new Color(0.55f, 0.4f, 0.2f, 1f));

            dash = MakeDash(root);
            slide = MakeSlide(root);
            wallRun = MakeWallRun(root);
            charge = MakeCharge(root);
            MakeCrosshair(root);

            ammoText = MakeText(root, "Ammo", "PISTOL  12/24", 28, new Color(0.95f, 0.86f, 0.62f, 1f), TextAnchor.LowerRight);
            var ammoRt = ammoText.rectTransform;
            ammoRt.anchorMin = ammoRt.anchorMax = new Vector2(1f, 0f);
            ammoRt.pivot = new Vector2(1f, 0f);
            ammoRt.anchoredPosition = new Vector2(-28f, 28f);
            ammoRt.sizeDelta = new Vector2(360f, 40f);

            titleText = MakeText(root, "Title", "STEAMBLOOD — PROTOTYPE", 22, new Color(0.93f, 0.78f, 0.45f, 1f), TextAnchor.UpperRight);
            var titleRt = titleText.rectTransform;
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(1f, 1f);
            titleRt.anchoredPosition = new Vector2(-28f, -18f);
            titleRt.sizeDelta = new Vector2(520f, 32f);

            fpsText = MakeText(root, "Fps", "60 FPS", 18, new Color(0.75f, 0.8f, 0.78f, 0.9f), TextAnchor.UpperRight);
            var fpsRt = fpsText.rectTransform;
            fpsRt.anchorMin = fpsRt.anchorMax = new Vector2(1f, 1f);
            fpsRt.pivot = new Vector2(1f, 1f);
            fpsRt.anchoredPosition = new Vector2(-28f, -50f);
            fpsRt.sizeDelta = new Vector2(160f, 28f);
        }

        static ResourceBar MakeBar(RectTransform parent, string name, string caption, Vector2 pos, Color fillColor, Color frameColor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(320f, 34f);

            var bar = go.AddComponent<ResourceBar>();
            bar.frame = MakeImage(rt, "Frame", White, frameColor);
            Stretch(bar.frame.rectTransform);
            bar.fill = MakeImage(rt, "Fill", White, fillColor);
            Stretch(bar.fill.rectTransform, 0f, 0f, 0f, 0f);
            bar.number = MakeText(rt, "Value", caption, 16, new Color(0.96f, 0.94f, 0.88f, 1f), TextAnchor.MiddleLeft);
            var textRt = bar.number.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(10f, 0f);
            textRt.offsetMax = new Vector2(-8f, 0f);
            bar.Configure(caption, fillColor, frameColor);
            return bar;
        }

        static DashIndicator MakeDash(RectTransform parent)
        {
            var go = new GameObject("DashIndicator", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(-36f, 32f);
            rt.sizeDelta = new Vector2(84f, 40f);

            var indicator = go.AddComponent<DashIndicator>();
            indicator.fills = new Image[2];
            indicator.fills[0] = MakeDashPip(rt, "Charge0", new Vector2(-20f, 16f));
            indicator.fills[1] = MakeDashPip(rt, "Charge1", new Vector2(20f, 16f));
            var caption = MakeText(rt, "Label", "DASH", 12, new Color(0.7f, 0.85f, 0.9f, 0.9f), TextAnchor.LowerCenter);
            var captionRt = caption.rectTransform;
            captionRt.anchorMin = captionRt.anchorMax = new Vector2(0.5f, 0f);
            captionRt.pivot = new Vector2(0.5f, 0f);
            captionRt.anchoredPosition = new Vector2(0f, 0f);
            captionRt.sizeDelta = new Vector2(80f, 16f);
            return indicator;
        }

        static Image MakeDashPip(RectTransform parent, string name, Vector2 pos)
        {
            var back = MakeImage(parent, name, Circle, new Color(0.12f, 0.14f, 0.16f, 0.95f));
            var rt = back.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(28f, 28f);
            var fill = MakeImage(rt, "Fill", Circle, new Color(0.35f, 0.85f, 1f, 1f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.fillAmount = 1f;
            Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);
            return fill;
        }

        static SlideIndicator MakeSlide(RectTransform parent)
        {
            var go = new GameObject("SlideIndicator", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(28f, 32f);
            rt.sizeDelta = new Vector2(92f, 40f);

            var indicator = go.AddComponent<SlideIndicator>();
            var back = MakeImage(rt, "Back", White, new Color(0.12f, 0.1f, 0.12f, 0.95f));
            var backRt = back.rectTransform;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0.5f, 0.55f);
            backRt.sizeDelta = new Vector2(84f, 12f);
            indicator.fill = MakeImage(backRt, "Fill", White, new Color(0.95f, 0.35f, 0.75f, 1f));
            indicator.fill.type = Image.Type.Filled;
            indicator.fill.fillMethod = Image.FillMethod.Horizontal;
            indicator.fill.fillAmount = 1f;
            Stretch(indicator.fill.rectTransform, 0f, 0f, 0f, 0f);
            indicator.label = MakeText(rt, "Label", "SLIDE", 12, new Color(0.95f, 0.45f, 0.75f, 1f), TextAnchor.LowerCenter);
            var labelRt = indicator.label.rectTransform;
            labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0f);
            labelRt.pivot = new Vector2(0.5f, 0f);
            labelRt.anchoredPosition = Vector2.zero;
            labelRt.sizeDelta = new Vector2(84f, 16f);
            return indicator;
        }

        static WallRunIndicator MakeWallRun(RectTransform parent)
        {
            var go = new GameObject("WallRunIndicator", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 84f);
            rt.sizeDelta = new Vector2(110f, 28f);

            var indicator = go.AddComponent<WallRunIndicator>();
            indicator.root = go;
            var back = MakeImage(rt, "Back", White, new Color(0.1f, 0.09f, 0.07f, 0.9f));
            var backRt = back.rectTransform;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0.5f, 0.55f);
            backRt.sizeDelta = new Vector2(100f, 8f);
            indicator.fill = MakeImage(backRt, "Fill", White, new Color(0.9f, 0.62f, 0.22f, 1f));
            indicator.fill.type = Image.Type.Filled;
            indicator.fill.fillMethod = Image.FillMethod.Horizontal;
            indicator.fill.fillAmount = 1f;
            Stretch(indicator.fill.rectTransform, 0f, 0f, 0f, 0f);
            var label = MakeText(rt, "Label", "WALL", 11, new Color(0.9f, 0.72f, 0.4f, 1f), TextAnchor.LowerCenter);
            var labelRt = label.rectTransform;
            labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0f);
            labelRt.pivot = new Vector2(0.5f, 0f);
            labelRt.anchoredPosition = Vector2.zero;
            labelRt.sizeDelta = new Vector2(100f, 14f);
            go.SetActive(false);
            return indicator;
        }

        static ChargeBar MakeCharge(RectTransform parent)
        {
            var go = new GameObject("ChargeBar", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -46f);
            rt.sizeDelta = new Vector2(170f, 12f);
            var bar = go.AddComponent<ChargeBar>();
            bar.root = go;
            var back = MakeImage(rt, "Back", White, new Color(0.08f, 0.07f, 0.06f, 0.85f));
            Stretch(back.rectTransform);
            bar.fill = MakeImage(rt, "Fill", White, new Color(0.95f, 0.72f, 0.28f, 1f));
            Stretch(bar.fill.rectTransform, 0f, 0f, 0f, 0f);
            go.SetActive(false);
            return bar;
        }

        static void MakeCrosshair(RectTransform parent)
        {
            var go = new GameObject("Crosshair", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Crosshair>();
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(28f, 28f);
            Color color = new Color(0.25f, 0.95f, 1f, 0.95f);
            MakeHair(rt, new Vector2(0f, 8f), new Vector2(2f, 8f), color);
            MakeHair(rt, new Vector2(0f, -8f), new Vector2(2f, 8f), color);
            MakeHair(rt, new Vector2(8f, 0f), new Vector2(8f, 2f), color);
            MakeHair(rt, new Vector2(-8f, 0f), new Vector2(8f, 2f), color);
            MakeHair(rt, Vector2.zero, new Vector2(2f, 2f), color);
        }

        static void MakeHair(RectTransform parent, Vector2 pos, Vector2 size, Color color)
        {
            var image = MakeImage(parent, "Hair", White, color);
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Image MakeImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text MakeText(Transform parent, string name, string value, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = PrototypeAssets.Font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            return text;
        }

        static void Stretch(RectTransform rt)
        {
            Stretch(rt, 0f, 0f, 0f, 0f);
        }

        static void Stretch(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }

    public class VisorMark : MonoBehaviour
    {
        public Text label;
        public Text distance;
        public Image diamond;
    }
}
