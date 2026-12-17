using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A tiny, self-contained tower-defense prototype. It builds its board at runtime,
/// so no scene or imported art assets are needed.
/// </summary>
public class TowerDefenseGame : MonoBehaviour
{
    private static TowerDefenseGame instance;

    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<Tower> towers = new List<Tower>();
    private readonly List<Projectile> projectiles = new List<Projectile>();
    private readonly List<BuildPad> pads = new List<BuildPad>();

    private int coins = 150;
    private int lives = 10;
    private int wave;
    private int enemiesToSpawn;
    private int enemiesSpawned;
    private int enemiesAlive;
    private float spawnTimer;
    private bool waveActive;
    private bool gameOver;
    private bool victory;

    private const int TowerCost = 50;
    private const int MaxWaves = 5;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateGame()
    {
        if (instance != null) return;
        var gameObject = new GameObject("Tower Defense Game");
        instance = gameObject.AddComponent<TowerDefenseGame>();
        DontDestroyOnLoad(gameObject);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        BuildScene();
    }

    private void Update()
    {
        if (gameOver || victory) return;

        if (waveActive && enemiesSpawned < enemiesToSpawn)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnEnemy();
                enemiesSpawned++;
                spawnTimer = Mathf.Max(0.35f, 0.9f - wave * 0.08f);
            }
        }

        UpdateEnemies();
        UpdateTowers();
        UpdateProjectiles();
        CheckWaveComplete();
        HandleBoardClick();
    }

    private void BuildScene()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
        }
        camera.transform.position = new Vector3(0f, 15f, -10f);
        camera.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        camera.orthographic = true;
        camera.orthographicSize = 8.5f;
        camera.backgroundColor = new Color(0.10f, 0.14f, 0.18f);
        camera.clearFlags = CameraClearFlags.SolidColor;

        CreateBlock("Grass", new Vector3(0f, -0.35f, 0f), new Vector3(20f, 0.5f, 11f), new Color(0.22f, 0.43f, 0.28f));
        CreateBlock("Enemy lane", new Vector3(0f, -0.05f, 0f), new Vector3(20f, 0.15f, 1.5f), new Color(0.58f, 0.48f, 0.30f));
        CreateBlock("Start marker", new Vector3(-9.1f, 0.05f, 0f), new Vector3(0.25f, 0.2f, 1.8f), new Color(0.25f, 0.85f, 0.35f));
        CreateBlock("Exit marker", new Vector3(9.1f, 0.05f, 0f), new Vector3(0.25f, 0.2f, 1.8f), new Color(0.9f, 0.3f, 0.25f));

        for (int x = -6; x <= 6; x += 3)
        {
            AddBuildPad(x, -2.5f);
            AddBuildPad(x, 2.5f);
        }

        RenderSettings.ambientLight = new Color(0.8f, 0.8f, 0.8f);
        var lightObject = new GameObject("Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private void AddBuildPad(float x, float z)
    {
        GameObject padObject = CreateBlock("Build pad", new Vector3(x, 0.05f, z), new Vector3(1.5f, 0.2f, 1.5f), new Color(0.36f, 0.53f, 0.58f));
        pads.Add(new BuildPad { position = new Vector3(x, 0.16f, z), padObject = padObject });
    }

    private GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.position = position;
        block.transform.localScale = scale;
        SetColor(block, color);
        return block;
    }

    private void SetColor(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null) return;
        var material = new Material(Shader.Find("Standard"));
        material.color = color;
        renderer.material = material;
    }

    private void HandleBoardClick()
    {
        if (!Input.GetMouseButtonDown(0) || Camera.main == null) return;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit)) return;

        for (int i = 0; i < pads.Count; i++)
        {
            BuildPad pad = pads[i];
            if (hit.collider.gameObject != pad.padObject || pad.tower != null) continue;
            if (coins < TowerCost) return;
            coins -= TowerCost;
            Tower tower = new Tower
            {
                position = pad.position + Vector3.up * 0.45f,
                cooldown = 0f,
                pad = pad
            };
            tower.body = CreateBlock("Defense turret", tower.position, new Vector3(0.75f, 0.9f, 0.75f), new Color(0.2f, 0.75f, 0.92f));
            tower.barrel = CreateBlock("Turret barrel", tower.position + new Vector3(0f, 0.28f, 0.4f), new Vector3(0.25f, 0.25f, 0.75f), new Color(0.12f, 0.3f, 0.42f));
            pad.tower = tower;
            towers.Add(tower);
            return;
        }
    }

    private void StartWave()
    {
        if (waveActive || gameOver || victory) return;
        wave++;
        enemiesToSpawn = 4 + wave * 2;
        enemiesSpawned = 0;
        spawnTimer = 0.15f;
        waveActive = true;
    }

    private void SpawnEnemy()
    {
        GameObject body = CreateBlock("Enemy", new Vector3(-9f, 0.45f, 0f), new Vector3(0.65f, 0.8f, 0.65f), new Color(0.85f, 0.28f, 0.22f));
        int health = 2 + wave;
        enemies.Add(new Enemy
        {
            body = body,
            health = health,
            maxHealth = health,
            speed = 1.15f + wave * 0.1f,
            progress = 0f
        });
        enemiesAlive++;
    }

    private void UpdateEnemies()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = enemies[i];
            enemy.progress += enemy.speed * Time.deltaTime;
            if (enemy.progress >= 18f)
            {
                Destroy(enemy.body);
                enemies.RemoveAt(i);
                enemiesAlive--;
                lives--;
                if (lives <= 0) gameOver = true;
                continue;
            }
            enemy.body.transform.position = new Vector3(-9f + enemy.progress, 0.45f, 0f);
            float healthRatio = (float)enemy.health / enemy.maxHealth;
            SetColor(enemy.body, Color.Lerp(new Color(0.35f, 0.12f, 0.12f), new Color(0.9f, 0.25f, 0.18f), healthRatio));
        }
    }

    private void UpdateTowers()
    {
        foreach (Tower tower in towers)
        {
            tower.cooldown -= Time.deltaTime;
            Enemy target = null;
            float nearest = 4.6f;
            foreach (Enemy enemy in enemies)
            {
                float distance = Vector3.Distance(tower.position, enemy.body.transform.position);
                if (distance < nearest)
                {
                    nearest = distance;
                    target = enemy;
                }
            }
            if (target == null) continue;
            tower.barrel.transform.rotation = Quaternion.LookRotation(target.body.transform.position - tower.barrel.transform.position, Vector3.up);
            if (tower.cooldown > 0f) continue;
            tower.cooldown = 0.65f;
            GameObject shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shot.name = "Turret shot";
            shot.transform.position = tower.position + new Vector3(0f, 0.25f, 0f);
            shot.transform.localScale = Vector3.one * 0.22f;
            SetColor(shot, new Color(1f, 0.88f, 0.22f));
            Destroy(shot.GetComponent<Collider>());
            projectiles.Add(new Projectile { body = shot, target = target, speed = 9f });
        }
    }

    private void UpdateProjectiles()
    {
        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            Projectile projectile = projectiles[i];
            if (projectile.target == null || projectile.target.body == null)
            {
                Destroy(projectile.body);
                projectiles.RemoveAt(i);
                continue;
            }
            Vector3 destination = projectile.target.body.transform.position + Vector3.up * 0.25f;
            projectile.body.transform.position = Vector3.MoveTowards(projectile.body.transform.position, destination, projectile.speed * Time.deltaTime);
            if (Vector3.Distance(projectile.body.transform.position, destination) > 0.25f) continue;

            projectile.target.health--;
            if (projectile.target.health <= 0)
            {
                Destroy(projectile.target.body);
                enemies.Remove(projectile.target);
                enemiesAlive--;
                coins += 10;
            }
            Destroy(projectile.body);
            projectiles.RemoveAt(i);
        }
    }

    private void CheckWaveComplete()
    {
        if (!waveActive || enemiesSpawned < enemiesToSpawn || enemiesAlive > 0) return;
        waveActive = false;
        if (wave >= MaxWaves) victory = true;
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(12, 12, 250, 112), "TOWER DEFENSE");
        GUI.Label(new Rect(25, 42, 220, 22), "Coins: " + coins + "   Lives: " + lives);
        GUI.Label(new Rect(25, 66, 220, 22), "Wave: " + wave + " / " + MaxWaves);
        GUI.Label(new Rect(25, 89, 230, 22), "Turret: " + TowerCost + " coins | Click a pad");

        if (!waveActive && !gameOver && !victory)
        {
            string label = wave == 0 ? "Start Wave" : "Start Next Wave";
            if (GUI.Button(new Rect(12, 132, 250, 42), label)) StartWave();
        }
        else if (waveActive)
        {
            GUI.Box(new Rect(12, 132, 250, 36), "Enemies: " + enemiesAlive + " on lane");
        }

        if (gameOver) GUI.Box(new Rect(Screen.width / 2 - 150, 30, 300, 65), "GAME OVER — Refresh to try again");
        if (victory) GUI.Box(new Rect(Screen.width / 2 - 150, 30, 300, 65), "VICTORY! You defended the base!");
    }

    private class BuildPad
    {
        public Vector3 position;
        public GameObject padObject;
        public Tower tower;
    }

    private class Tower
    {
        public Vector3 position;
        public float cooldown;
        public GameObject body;
        public GameObject barrel;
        public BuildPad pad;
    }

    private class Enemy
    {
        public GameObject body;
        public int health;
        public int maxHealth;
        public float speed;
        public float progress;
    }

    private class Projectile
    {
        public GameObject body;
        public Enemy target;
        public float speed;
    }
}
