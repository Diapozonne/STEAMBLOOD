// Положи в Assets/Scripts/MapWaveSpawner.cs (НЕ в папку Editor - скрипт нужен и в билде).
// Вешается на корневой объект Map_* автоматически генератором карт.
// Волны врагов -> после последней открывается портал -> шаг в портал загружает следующую арену.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class MapWaveSpawner : MonoBehaviour
{
    [Header("Враги")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints;

    [Header("Волны")]
    public int waves = 3;
    public int baseEnemies = 4;      // врагов в первой волне
    public int enemyGrowth = 3;      // на сколько больше в каждой следующей
    public int maxAlive = 20;        // одновременно живых
    public float startDelay = 3f;
    public float timeBetweenWaves = 4f;
    public float spawnInterval = 0.4f;
    public float maxWaveTime = 120f; // если врагов не добить за это время, идём дальше

    [Header("Переход")]
    public GameObject portal;        // выключенный объект, включится после последней волны
    public float portalRadius = 3f;
    public string nextSceneName;     // сцена должна быть в Build Settings

    readonly List<GameObject> alive = new List<GameObject>();
    int currentWave;
    bool portalOpen;
    bool loading;
    bool loadStarted;
    Transform player;
    Texture2D black;

    // 1 = чёрный экран. static, чтобы новая сцена начиналась с затемнения и плавно проявлялась
    static float fade = 1f;
    float fadeTarget;

    IEnumerator Start()
    {
        fadeTarget = 0f;
        black = Texture2D.whiteTexture;
        if (portal != null) portal.SetActive(false);

        bool noEnemies = enemyPrefabs == null || enemyPrefabs.Length == 0 || spawnPoints == null || spawnPoints.Length == 0;
        if (noEnemies)
        {
            Debug.LogWarning("[MapWaveSpawner] Нет префабов врагов или точек спавна - волны отключены, портал открыт сразу.");
            OpenPortal();
            yield break;
        }

        yield return new WaitForSeconds(startDelay);

        for (currentWave = 1; currentWave <= waves; currentWave++)
        {
            int count = baseEnemies + (currentWave - 1) * enemyGrowth;
            float t0 = Time.time;

            for (int i = 0; i < count; i++)
            {
                while (AliveCount() >= maxAlive) yield return null;
                SpawnOne();
                yield return new WaitForSeconds(spawnInterval);
            }

            while (AliveCount() > 0 && Time.time - t0 < maxWaveTime) yield return null;

            if (currentWave < waves)
                yield return new WaitForSeconds(timeBetweenWaves);
        }

        OpenPortal();
    }

    int AliveCount()
    {
        alive.RemoveAll(g => g == null || !g.activeInHierarchy);
        return alive.Count;
    }

    void SpawnOne()
    {
        var prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        var sp = spawnPoints[Random.Range(0, spawnPoints.Length)];
        if (prefab == null || sp == null) return;

        Vector3 pos = sp.position;
        if (NavMesh.SamplePosition(pos, out var hit, 4f, NavMesh.AllAreas)) pos = hit.position;

        var enemy = Instantiate(prefab, pos, sp.rotation);
        enemy.SetActive(true);
        alive.Add(enemy);
    }

    void OpenPortal()
    {
        portalOpen = true;
        if (portal != null) portal.SetActive(true);
    }

    void Update()
    {
        fade = Mathf.MoveTowards(fade, fadeTarget, Time.unscaledDeltaTime * 2f);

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

        if (player == null)
        {
            var go = GameObject.Find("Player");
            if (go != null) player = go.transform;
        }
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

        if (fade > 0.001f)
        {
            GUI.depth = -100;
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), black);
            GUI.color = old;
        }
    }
}
