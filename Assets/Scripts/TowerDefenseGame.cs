using System.Collections.Generic;
using UnityEngine;

/// Self-contained Unity tower-defense prototype. All visuals are generated at runtime.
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
    private Tower selectedTower;

    private const int TowerCost = 50;
    private const int MaxWaves = 7;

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
        if (gameOver || victory)
        {
            HandleRestartClick();
            return;
        }

        if (waveActive && enemiesSpawned < enemiesToSpawn)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnEnemy();
                enemiesSpawned++;
                spawnTimer = Mathf.Max(0.28f, 0.82f - wave * 0.065f);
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

        var lightObject = new GameObject("Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.8f, 0.8f, 0.8f);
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
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            selectedTower = null;
            return;
        }

        foreach (Tower tower in towers)
        {
            if (hit.collider.gameObject == tower.body || hit.collider.gameObject == tower.barrel)
            {
                selectedTower = tower;
                return;
            }
        }

        foreach (BuildPad pad in pads)
        {
            if (hit.collider.gameObject != pad.padObject || pad.tower != null) continue;
            if (coins < TowerCost) return;

            coins -= TowerCost;
            Tower tower = new Tower
            {
                position = pad.position + Vector3.up * 0.45f,
                cooldown = 0f,
                level = 1,
                damage = 1,
                range = 4.6f,
                pad = pad
            };
            tower.body = CreateBlock("Defense turret", tower.position, new Vector3(0.75f, 0.9f, 0.75f), new Color(0.2f, 0.75f, 0.92f));
            tower.barrel = CreateBlock("Turret barrel", tower.position + new Vector3(0f, 0.28f, 0.4f), new Vector3(0.25f, 0.25f, 0.75f), new Color(0.12f, 0.3f, 0.42f));
            pad.tower = tower;
            towers.Add(tower);
            selectedTower = tower;
            return;
        }

        selectedTower = null;
    }

    private void StartWave()
    {
        if (waveActive || gameOver || victory) return;
        wave++;
        enemiesToSpawn = 5 + wave * 3;
        enemiesSpawned = 0;
        spawnTimer = 0.15f;
        waveActive = true;
    }

    private void SpawnEnemy()
    {
        EnemyType type;
        if (wave >= 5 && enemiesSpawned % 5 == 4) type = EnemyType.Armored;
        else if (wave >= 3 && enemiesSpawned % 4 == 3) type = EnemyType.Runner;
        else type = EnemyType.Normal;

        Color color;
        float speed;
        int health;
        switch (type)
        {
            case EnemyType.Runner:
                color = new Color(1f, 0.55f, 0.12f);
                speed = 1.85f + wave * 0.12f;
                health = 3 + wave;
                break;
            case EnemyType.Armored:
                color = new Color(0.28f, 0.48f, 0.95f);
                speed = 0.78f + wave * 0.06f;
                health = 8 + wave * 2;
                break;
            default:
                color = new Color(0.85f, 0.28f, 0.22f);
                speed = 1.15f + wave * 0.1f;
                health = 4 + wave;
                break;
        }

        GameObject body = CreateBlock(type + " Enemy", new Vector3(-9f, 0.45f, 0f), new Vector3(0.65f, 0.8f, 0.65f), color);
        GameObject healthBackground = CreateBlock("Health background", new Vector3(-9f, 1.15f, 0f), new Vector3(1f, 0.08f, 0.08f), Color.black);
        GameObject healthFill = CreateBlock("Health fill", new Vector3(-9f, 1.17f, -0.01f), new Vector3(0.96f, 0.09f, 0.09f), new Color(0.2f, 0.9f, 0.25f));

        Enemy enemy = new Enemy
        {
            body = body,
            healthBackground = healthBackground,
            healthFill = healthFill,
            health = health,
            maxHealth = health,
            speed = speed,
            progress = 0f,
            reward = type == EnemyType.Armored ? 18 : type == EnemyType.Runner ? 12 : 10
        };
        enemies.Add(enemy);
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
                DestroyEnemyObjects(enemy);
                enemies.RemoveAt(i);
                enemiesAlive--;
                lives--;
                if (lives <= 0) gameOver = true;
                continue;
            }

            Vector3 position = new Vector3(-9f + enemy.progress, 0.45f, 0f);
            enemy.body.transform.position = position;
            enemy.healthBackground.transform.position = position + Vector3.up * 0.85f;
            enemy.healthFill.transform.position = position + Vector3.up * 0.87f;

            float healthRatio = Mathf.Clamp01((float)enemy.health / enemy.maxHealth);
            enemy.healthFill.transform.localScale = new Vector3(Mathf.Max(0.01f, 0.96f * healthRatio), 0.09f, 0.09f);
            enemy.healthFill.transform.position += Vector3.left * 0.48f * (1f - healthRatio);
        }
    }

    private void UpdateTowers()
    {
        foreach (Tower tower in towers)
        {
            tower.cooldown -= Time.deltaTime;
            Enemy target = null;
            float nearest = tower.range;

            foreach (Enemy enemy in enemies)
            {
                if (enemy.body == null) continue;
                float distance = Vector3.Distance(tower.position, enemy.body.transform.position);
                if (distance < nearest)
                {
                    nearest = distance;
                    target = enemy;
                }
            }

            if (target == null) continue;
            Vector3 aim = target.body.transform.position - tower.barrel.transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f)
                tower.barrel.transform.rotation = Quaternion.LookRotation(aim, Vector3.up);

            if (tower.cooldown > 0f) continue;
            tower.cooldown = Mathf.Max(0.22f, 0.65f - tower.level * 0.08f);

            GameObject shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shot.name = "Turret shot";
            shot.transform.position = tower.position + Vector3.up * 0.25f;
            shot.transform.localScale = Vector3.one * (0.22f + tower.level * 0.025f);
            SetColor(shot, new Color(1f, 0.88f, 0.22f));
            Destroy(shot.GetComponent<Collider>());
            projectiles.Add(new Projectile { body = shot, target = target, speed = 9f + tower.level, damage = tower.damage });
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

            projectile.target.health -= projectile.damage;
            if (projectile.target.health <= 0)
            {
                coins += projectile.target.reward;
                enemies.Remove(projectile.target);
                DestroyEnemyObjects(projectile.target);
                enemiesAlive--;
            }

            Destroy(projectile.body);
            projectiles.RemoveAt(i);
        }
    }

    private void DestroyEnemyObjects(Enemy enemy)
    {
        if (enemy.body != null) Destroy(enemy.body);
        if (enemy.healthBackground != null) Destroy(enemy.healthBackground);
        if (enemy.healthFill != null) Destroy(enemy.healthFill);
    }

    private void CheckWaveComplete()
    {
        if (!waveActive || enemiesSpawned < enemiesToSpawn || enemiesAlive > 0) return;
        waveActive = false;
        coins += 25;
        if (wave >= MaxWaves) victory = true;
    }

    private void UpgradeSelectedTower()
    {
        if (selectedTower == null || selectedTower.level >= 3) return;
        int cost = 75 * selectedTower.level;
        if (coins < cost) return;

        coins -= cost;
        selectedTower.level++;
        selectedTower.damage++;
        selectedTower.range += 0.7f;
        selectedTower.body.transform.localScale *= 1.08f;
        SetColor(selectedTower.body, new Color(0.15f, 0.55f + selectedTower.level * 0.12f, 0.95f));
    }

    private void SellSelectedTower()
    {
        if (selectedTower == null) return;
        coins += 25 * selectedTower.level;
        selectedTower.pad.tower = null;
        Destroy(selectedTower.body);
        Destroy(selectedTower.barrel);
        towers.Remove(selectedTower);
        selectedTower = null;
    }

    private void HandleRestartClick()
    {
        if (Input.GetKeyDown(KeyCode.R)) UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(12, 12, 280, 112), "TOWER DEFENSE");
        GUI.Label(new Rect(25, 42, 250, 22), "Coins: " + coins + "   Lives: " + lives);
        GUI.Label(new Rect(25, 66, 250, 22), "Wave: " + wave + " / " + MaxWaves);
        GUI.Label(new Rect(25, 89, 260, 22), "Turret: " + TowerCost + " coins | Runner & Armored enemies");

        if (!waveActive && !gameOver && !victory)
        {
            if (GUI.Button(new Rect(12, 132, 280, 42), wave == 0 ? "Start Wave" : "Start Next Wave")) StartWave();
        }
        else if (waveActive)
        {
            GUI.Box(new Rect(12, 132, 280, 36), "Enemies: " + enemiesAlive + " on lane");
        }

        if (selectedTower != null && !gameOver && !victory)
        {
            GUI.Box(new Rect(12, 176, 280, 96), "Selected turret");
            GUI.Label(new Rect(25, 202, 250, 22), "Level " + selectedTower.level + "  | Damage " + selectedTower.damage);
            if (selectedTower.level < 3)
            {
                int cost = 75 * selectedTower.level;
                if (GUI.Button(new Rect(25, 229, 125, 32), "Upgrade (" + cost + ")")) UpgradeSelectedTower();
            }
            if (GUI.Button(new Rect(155, 229, 125, 32), "Sell (+" + (25 * selectedTower.level) + ")")) SellSelectedTower();
        }

        if (gameOver)
        {
            GUI.Box(new Rect(Screen.width / 2 - 150, 30, 300, 65), "GAME OVER — Press R to restart");
        }
        if (victory)
        {
            GUI.Box(new Rect(Screen.width / 2 - 150, 30, 300, 65), "VICTORY! You defended the base!");
        }
    }

    private enum EnemyType
    {
        Normal,
        Runner,
        Armored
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
        public float range;
        public int level;
        public int damage;
        public GameObject body;
        public GameObject barrel;
        public BuildPad pad;
    }

    private class Enemy
    {
        public GameObject body;
        public GameObject healthBackground;
        public GameObject healthFill;
        public int health;
        public int maxHealth;
        public int reward;
        public float speed;
        public float progress;
    }

    private class Projectile
    {
        public GameObject body;
        public Enemy target;
        public int damage;
        public float speed;
    }
}
