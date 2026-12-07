// Assets/Scripts/MapWaveSpawner.cs (НЕ в папку Editor - скрипт нужен и в билде).
// Вешается на корневой объект Map_* автоматически генератором карт.
// Волны врагов -> после последней открывается портал -> шаг в портал загружает следующую арену.
//
// Что исправлено по сравнению с прошлой версией:
//  1) Враги. Раньше спавнились префабы из Resources/Blockouts|Imported (FeralEnemy, HybridEnemy...) -
//     это ТОЛЬКО модели (Transform + Animator), без EnemyBase, без коллайдера и ИИ. Поэтому враги стояли
//     столбом, а пули проходили сквозь них. Теперь враги собираются в коде: AddComponent<SteamWorker>() и т.д.
//     (Awake сам строит модель и CharacterController). Префабы из поля enemyPrefabs используются, только
//     если на них есть EnemyBase.
//  2) Агро. У врагов detectionRange 14-25 м, а арена 60-80 м: пока игрок дальше, они стоят в Idle.
//     Теперь на спавне detectionRange поднимается до aggroRange, и враги сами бегут к игроку.
//  3) Фракции. Steam/Cyber/Almight враждебны друг другу (в радиусе 10 м они дерутся между собой, а не с
//     игроком) - на арене все приводятся к одной фракции.
//  4) Оружие. На картах игрок стартовал с пустой кобурой и должен был найти пикапы. Теперь оружие
//     выдаётся на старте, при пустом магазине идёт автоперезарядка, между волнами патроны пополняются.
//  5) F3 - отладочная строка (оружие, патроны, захват мыши, MenuOpen/StoryLock). Включена в Editor и Development Build.
using System.Collections;
using System.Collections.Generic;
using Steamblood;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MapWaveSpawner : MonoBehaviour
{
    public enum Kind { SteamWorker, GearHound, NeonSoldier, SparkDrone, Discharger, HybridEnemy }

    [Header("Враги")]
    [Tooltip("Используются только префабы с EnemyBase. Модели-префабы без скриптов игнорируются.")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints;
    [Tooltip("Пусто = набор по умолчанию: новые типы врагов открываются по мере роста номера волны.")]
    public Kind[] roster;
    [Tooltip("До какой дистанции враги видят игрока. Арены большие, штатные 14-25 м не хватает.")]
    public float aggroRange = 200f;
    [Tooltip("Прибавка здоровья врагов за каждую следующую волну (0.1 = +10%).")]
    public float healthGrowthPerWave = 0.1f;
    [Tooltip("Не спавнить врагов ближе этой дистанции к игроку (если есть точки подальше).")]
    public float minSpawnDistance = 18f;

    [Header("Волны")]
    public int waves = 3;
    public int baseEnemies = 4;      // врагов в первой волне
    public int enemyGrowth = 3;      // на сколько больше в каждой следующей
    public int maxAlive = 20;        // одновременно живых
    public float startDelay = 3f;
    public float timeBetweenWaves = 4f;
    public float spawnInterval = 0.4f;
    public float maxWaveTime = 120f; // если врагов не добить за это время, идём дальше

    [Header("Оружие")]
    [Tooltip("Выдать оружие на старте карты (иначе надо подбирать пикапы).")]
    public bool grantWeapons = true;
    [Tooltip("Слоты WeaponManager: 0 пистолет, 1 винтовка, 2 дробовик, 4 ракетница.")]
    public int[] weaponSlots = { 0, 1, 4 };
    public bool refillAmmoEachWave = true;
    [Tooltip("Если магазин пуст и есть запас - перезаряжаться автоматически.")]
    public bool autoReload = true;

    [Header("Переход")]
    public GameObject portal;        // выключенный объект, включится после последней волны
    public float portalRadius = 3f;
    public string nextSceneName;     // сцена должна быть в Build Settings

    static readonly Kind[] Progression =
    {
        Kind.SteamWorker, Kind.GearHound, Kind.NeonSoldier, Kind.SparkDrone, Kind.Discharger, Kind.HybridEnemy
    };

    readonly List<EnemyBase> alive = new List<EnemyBase>();
    readonly List<GameObject> realPrefabs = new List<GameObject>();
    Transform container;
    int currentWave;
    bool portalOpen;
    bool loading;
    bool loadStarted;
    bool showDebug;
    Transform player;
    WeaponManager guns;
    Texture2D black;

    // 1 = чёрный экран. static, чтобы новая сцена начиналась с затемнения и плавно проявлялась
    static float fade = 1f;
    float fadeTarget;

    IEnumerator Start()
    {
        fadeTarget = 0f;
        black = Texture2D.whiteTexture;
        showDebug = Debug.isDebugBuild;
        if (portal != null) portal.SetActive(false);

        container = new GameObject("WaveEnemies").transform;
        PrepareEnemySources();
        if (grantWeapons) GrantWeapons();

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("[MapWaveSpawner] Нет точек спавна - волны отключены, портал открыт сразу.");
            OpenPortal();
            yield break;
        }

        yield return new WaitForSeconds(startDelay);

        for (currentWave = 1; currentWave <= waves; currentWave++)
        {
            if (refillAmmoEachWave) RefillAmmo();

            int count = baseEnemies + (currentWave - 1) * enemyGrowth;
            float t0 = Time.time;

            for (int i = 0; i < count; i++)
            {
                while (AliveCount() >= maxAlive) yield return null;
                SpawnOne(currentWave);
                yield return new WaitForSeconds(spawnInterval);
            }

            while (AliveCount() > 0 && Time.time - t0 < maxWaveTime) yield return null;

            if (currentWave < waves)
                yield return new WaitForSeconds(timeBetweenWaves);
        }

        OpenPortal();
    }

    // ------------------------------------------------------------------ враги
    void PrepareEnemySources()
    {
        realPrefabs.Clear();
        int total = 0;
        if (enemyPrefabs != null)
        {
            for (int i = 0; i < enemyPrefabs.Length; i++)
            {
                var p = enemyPrefabs[i];
                if (p == null) continue;
                total++;
                if (p.GetComponent<EnemyBase>() != null) realPrefabs.Add(p);
            }
        }
        int skipped = total - realPrefabs.Count;
        if (skipped > 0)
            Debug.LogWarning("[MapWaveSpawner] Пропущено префабов без EnemyBase: " + skipped +
                             " (это модели без ИИ). Враги создаются из кода: " + string.Join(", ", Progression));
    }

    int AliveCount()
    {
        alive.RemoveAll(e => e == null || !e.IsAlive);
        return alive.Count;
    }

    static System.Type TypeOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.GearHound: return typeof(GearHound);
            case Kind.NeonSoldier: return typeof(NeonSoldier);
            case Kind.SparkDrone: return typeof(SparkDrone);
            case Kind.Discharger: return typeof(Discharger);
            case Kind.HybridEnemy: return typeof(HybridEnemy);
            default: return typeof(SteamWorker);
        }
    }

    Kind PickKind(int wave)
    {
        if (roster != null && roster.Length > 0)
            return roster[Random.Range(0, roster.Length)];
        // 1-я волна: SteamWorker/GearHound, 2-я +NeonSoldier, 3-я +SparkDrone, 4-я +Discharger, 5-я +HybridEnemy
        int unlocked = Mathf.Clamp(1 + wave, 2, Progression.Length);
        return Progression[Random.Range(0, unlocked)];
    }

    void EnsurePlayer()
    {
        if (player != null) return;
        var motor = FindAnyObjectByType<PlayerMotor>();
        if (motor != null) { player = motor.transform; return; }
        var go = GameObject.Find("Player");
        if (go != null) player = go.transform;
    }

    Transform PickSpawnPoint()
    {
        EnsurePlayer();
        var far = new List<Transform>();
        float minSqr = minSpawnDistance * minSpawnDistance;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            var sp = spawnPoints[i];
            if (sp == null) continue;
            if (player == null || (sp.position - player.position).sqrMagnitude >= minSqr) far.Add(sp);
        }
        if (far.Count > 0) return far[Random.Range(0, far.Count)];
        return spawnPoints[Random.Range(0, spawnPoints.Length)];
    }

    void SpawnOne(int wave)
    {
        var sp = PickSpawnPoint();
        if (sp == null) return;

        Vector3 pos = sp.position + new Vector3(Random.Range(-1.5f, 1.5f), 0.1f, Random.Range(-1.5f, 1.5f));
        EnemyBase enemy;

        if (realPrefabs.Count > 0)
        {
            var go = Instantiate(realPrefabs[Random.Range(0, realPrefabs.Count)], pos, sp.rotation, container);
            go.SetActive(true);
            enemy = go.GetComponent<EnemyBase>();
        }
        else
        {
            Kind kind = PickKind(wave);
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(container, false);
            go.transform.SetPositionAndRotation(pos, sp.rotation);
            // Awake врага сам строит модель и CharacterController (BuildVisuals)
            enemy = (EnemyBase)go.AddComponent(TypeOf(kind));
        }
        if (enemy == null) return;

        enemy.detectionRange = Mathf.Max(enemy.detectionRange, aggroRange);
        enemy.faction = Faction.Steam; // все против игрока, а не друг против друга
        float mul = 1f + healthGrowthPerWave * (wave - 1);
        enemy.maxHealth *= mul;        // Start() врага ещё не вызван; на Map_* он умножает на 1 и выставляет currentHealth = maxHealth
        enemy.currentHealth = enemy.maxHealth;
        alive.Add(enemy);
    }

    // ------------------------------------------------------------------ оружие
    void GrantWeapons()
    {
        EnsurePlayer();
        if (player == null)
        {
            Debug.LogWarning("[MapWaveSpawner] Игрок не найден - оружие не выдано.");
            return;
        }
        guns = player.GetComponent<WeaponManager>();
        if (guns == null)
        {
            Debug.LogWarning("[MapWaveSpawner] На игроке нет WeaponManager - оружие не выдано.");
            return;
        }

        var given = new HashSet<int>();
        if (weaponSlots != null)
        {
            for (int i = 0; i < weaponSlots.Length; i++)
            {
                int slot = weaponSlots[i];
                if (guns.Grant(slot) || guns.Owns(slot)) given.Add(slot);
            }
        }
        guns.Equip(0);
        RefillAmmo();

        // пикапы на карте больше не нужны (иначе шаг на пикап переключит оружие)
        var pickups = FindObjectsByType<WeaponPickup>(FindObjectsInactive.Exclude);
        for (int i = 0; i < pickups.Length; i++)
            if (pickups[i] != null && given.Contains(pickups[i].slot))
                pickups[i].gameObject.SetActive(false);

        FindAnyObjectByType<HUDController>()?.ShowBanner("ОРУЖИЕ ВЫДАНО");
    }

    void RefillAmmo()
    {
        if (guns == null || guns.slots == null) return;
        for (int i = 0; i < guns.slots.Length; i++)
        {
            var w = guns.slots[i];
            if (w == null || w.data == null || w is EmptyHolster) continue;
            w.SetAmmo(w.data.ammoMax, w.data.ammoReserve);
            var rifle = w as SteamRifle;
            if (rifle != null) rifle.SetBalloons(10);
        }
    }

    void AutoReload()
    {
        if (guns == null)
        {
            EnsurePlayer();
            if (player != null) guns = player.GetComponent<WeaponManager>();
        }
        if (guns == null) return;
        var gun = guns.Current;
        // Reload() сам ничего не делает, если запаса нет или это пустая кобура
        if (gun != null && !gun.IsReloading && gun.Ammo <= 0) gun.Reload();
    }

    // ------------------------------------------------------------------ портал
    void OpenPortal()
    {
        portalOpen = true;
        if (portal != null) portal.SetActive(true);
    }

    void Update()
    {
        fade = Mathf.MoveTowards(fade, fadeTarget, Time.unscaledDeltaTime * 2f);

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) showDebug = !showDebug;

        if (autoReload) AutoReload();

        if (loading && !loadStarted && fade >= 1f)
        {
            loadStarted = true;
            if (string.IsNullOrEmpty(nextSceneName) || !Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                Debug.LogError("[MapWaveSpawner] Сцена '" + nextSceneName + "' не найдена в Build Settings.");
                loading = false; loadStarted = false; fadeTarget = 0f;
                return;
            }
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        if (!portalOpen || loading || portal == null) return;

        EnsurePlayer();
        if (player == null) return;

        Vector3 d = player.position - portal.transform.position;
        d.y = 0f;
        if (d.magnitude < portalRadius)
        {
            loading = true;
            fadeTarget = 1f;
        }
    }

    void OnGUI()
    {
        int fs = Mathf.Max(14, Screen.height / 36);
        var style = new GUIStyle(GUI.skin.label) { fontSize = fs, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
        style.normal.textColor = Color.white;

        string text;
        if (portalOpen) text = "Арена зачищена! Иди к порталу";
        else if (currentWave == 0) text = "Приготовься...";
        else text = "Волна " + currentWave + "/" + waves + "   Врагов: " + AliveCount();

        GUI.Label(new Rect(0, Screen.height * 0.04f, Screen.width, fs * 2f), text, style);

        if (showDebug) DrawDebug();

        if (fade > 0.001f)
        {
            GUI.depth = -100;
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), black);
            GUI.color = old;
        }
    }

    void DrawDebug()
    {
        var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 55), alignment = TextAnchor.LowerLeft };
        s.normal.textColor = new Color(1f, 1f, 1f, 0.85f);

        string gunLine = "Оружие: нет";
        if (guns != null && guns.Current != null)
        {
            var g = guns.Current;
            gunLine = g is EmptyHolster
                ? "Оружие: в руках пусто (кобура)"
                : "Оружие: " + g.WeaponName + "   " + g.Ammo + "/" + g.Reserve + (g.IsReloading ? "   (перезарядка)" : "");
        }
        string cursorLine = "Мышь: " + Cursor.lockState + "   MenuOpen=" + PlayerInputHandler.MenuOpen + "   StoryLock=" + PlayerInputHandler.StoryLock;
        if (Cursor.lockState != CursorLockMode.Locked)
            cursorLine += "   <- мышь не захвачена, кликни по окну игры (стрельба не работает)";

        GUI.Label(new Rect(12, 0, Screen.width - 24, Screen.height - 12),
                  gunLine + "\n" + cursorLine + "\nF3 - скрыть/показать", s);
    }
}
