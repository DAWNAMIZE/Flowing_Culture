using UnityEngine;

public enum GameState
{
    Home,
    Playing,
    Paused,
    Dead
}

/// <summary>
/// Owns the game flow: home screen, start/continue, pause, save, death and respawn.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; }
    public bool IsPlaying { get { return State == GameState.Playing; } }

    [Header("Fallback spawn (used only if the player cannot be found)")]
    [SerializeField] private Vector3 fallbackSpawnPosition = new Vector3(-6.7f, 6.4f, -3.3f);
    [SerializeField] private float fallbackSpawnYaw = 147f;

    private GameUI ui;
    private PlayerHealth health;
    private PlayerMovement playerMovement;
    private CharacterController playerController;
    private Transform player;
    private BoatController boat;

    private Vector3 spawnPosition;
    private float spawnYaw;
    private Vector3 initialBoatPosition;
    private float initialBoatYaw;

    private void Awake()
    {
        Instance = this;

        Application.targetFrameRate = 60;
        Application.runInBackground = true;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

#if UNITY_ANDROID && !UNITY_EDITOR
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
#endif

        ui = GetComponent<GameUI>();
        if (ui == null) ui = gameObject.AddComponent<GameUI>();

        health = Object.FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            player = health.transform;
            playerMovement = health.GetComponent<PlayerMovement>();
            playerController = health.GetComponent<CharacterController>();
        }
        else
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        boat = Object.FindFirstObjectByType<BoatController>();

        if (player != null)
        {
            spawnPosition = player.position;
            spawnYaw = player.eulerAngles.y;
        }
        else
        {
            spawnPosition = fallbackSpawnPosition;
            spawnYaw = fallbackSpawnYaw;
        }

        if (boat != null)
        {
            initialBoatPosition = boat.transform.position;
            initialBoatYaw = boat.transform.eulerAngles.y;
        }
    }

    private void Start()
    {
        if (health != null)
        {
            health.OnHealthChanged += OnHealthChanged;
            health.OnDied += OnPlayerDied;
        }

        State = GameState.Home;
        Time.timeScale = 0f;
        if (ui != null)
        {
            ui.ShowHome(SaveSystem.HasSave);
            ui.ShowHUD(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (State == GameState.Playing) PauseGame();
            else if (State == GameState.Paused) ResumeGame();
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnHealthChanged -= OnHealthChanged;
            health.OnDied -= OnPlayerDied;
        }

        if (Instance == this) Instance = null;
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        if (State != GameState.Playing) return;

        SaveGame(false);

        State = GameState.Paused;
        Time.timeScale = 0f;
        if (ui != null)
        {
            ui.ShowPause(true);
            ui.ResetControls();
        }
    }

    private void OnApplicationQuit()
    {
        if (State == GameState.Playing && health != null && health.Current > 0f) SaveGame(false);
    }

    // --------------------------------------------------------------- GAME FLOW

    public void StartNewGame()
    {
        if (boat != null && BoatController.IsControlling) boat.ExitControl();

        if (health != null) health.ResetHealth();

        if (boat != null) boat.ApplyPose(initialBoatPosition, initialBoatYaw);
        TeleportPlayer(spawnPosition, spawnYaw);

        State = GameState.Playing;
        Time.timeScale = 1f;

        if (ui != null)
        {
            ui.HideHome();
            ui.ShowPause(false);
            ui.ShowDeath(false);
            ui.ShowHUD(true);
            ui.ShowToast("Welcome aboard. Take the helm to sail the river.");
        }

        Debug.Log("[GameManager] New game started.");
    }

    public void ContinueGame()
    {
        SaveData data = SaveSystem.Load();
        if (data == null)
        {
            StartNewGame();
            return;
        }

        if (boat != null && BoatController.IsControlling) boat.ExitControl();

        if (boat != null) boat.ApplyPose(new Vector3(data.boatX, data.boatY, data.boatZ), data.boatYaw);
        TeleportPlayer(new Vector3(data.playerX, data.playerY, data.playerZ), data.playerYaw);

        if (health != null) health.SetHealth(data.health);

        State = GameState.Playing;
        Time.timeScale = 1f;

        if (ui != null)
        {
            ui.HideHome();
            ui.ShowPause(false);
            ui.ShowDeath(false);
            ui.ShowHUD(true);
        }

        if (data.inBoat && boat != null) boat.EnterControl(null);

        if (ui != null) ui.ShowToast("Voyage restored.");
        Debug.Log("[GameManager] Game continued from save.");
    }

    public void PauseGame()
    {
        if (State != GameState.Playing) return;

        SaveGame(false);

        State = GameState.Paused;
        Time.timeScale = 0f;

        if (ui != null)
        {
            ui.ShowPause(true);
            ui.ResetControls();
        }
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused) return;

        State = GameState.Playing;
        Time.timeScale = 1f;

        if (ui != null) ui.ShowPause(false);
    }

    public void ReturnToHome()
    {
        if (health != null && health.Current > 0f) SaveGame(false);
        if (boat != null && BoatController.IsControlling) boat.ExitControl();

        State = GameState.Home;
        Time.timeScale = 0f;

        if (ui != null)
        {
            ui.ShowHUD(false);
            ui.ShowPause(false);
            ui.ShowDeath(false);
            ui.ShowHome(SaveSystem.HasSave);
            ui.ResetControls();
        }
    }

    public bool SaveGame(bool showToast)
    {
        if (health != null && health.Current <= 0f)
        {
            if (showToast && ui != null) ui.ShowToast("You cannot save while unconscious.");
            return false;
        }

        SaveData data = CaptureSaveData();
        bool saved = SaveSystem.Save(data);

        if (ui != null && showToast)
        {
            ui.ShowToast(saved ? "Game saved." : "Could not save the game.");
        }

        return saved;
    }

    private SaveData CaptureSaveData()
    {
        SaveData data = new SaveData();

        if (player != null)
        {
            data.playerX = player.position.x;
            data.playerY = player.position.y;
            data.playerZ = player.position.z;
            data.playerYaw = player.eulerAngles.y;
        }

        if (health != null) data.health = health.Current;

        if (boat != null)
        {
            data.boatX = boat.transform.position.x;
            data.boatY = boat.transform.position.y;
            data.boatZ = boat.transform.position.z;
            data.boatYaw = boat.transform.eulerAngles.y;
        }

        data.inBoat = BoatController.IsControlling;
        return data;
    }

    public void OnPlayerDied()
    {
        if (State != GameState.Playing) return;

        if (boat != null && BoatController.IsControlling) boat.ExitControl();

        State = GameState.Dead;
        Time.timeScale = 0f;

        if (ui != null)
        {
            ui.ShowDeath(true);
            ui.ResetControls();
        }

        Debug.Log("[GameManager] Player died.");
    }

    public void Respawn()
    {
        if (health != null) health.ResetHealth();
        if (boat != null) boat.ApplyPose(initialBoatPosition, initialBoatYaw);
        TeleportPlayer(spawnPosition, spawnYaw);

        State = GameState.Playing;
        Time.timeScale = 1f;

        if (ui != null)
        {
            ui.ShowDeath(false);
            ui.ShowHUD(true);
            ui.ShowToast("You climb back aboard.");
        }
    }

    private void TeleportPlayer(Vector3 position, float yaw)
    {
        if (player == null) return;

        if (playerController != null) playerController.enabled = false;

        player.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        if (playerController != null) playerController.enabled = true;
        if (playerMovement != null) playerMovement.ResetVerticalVelocity();
    }

    private void OnHealthChanged(float current, float max)
    {
        if (ui != null) ui.SetHealth(current, max);
    }
}
