using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;
using static UnityEngine.ParticleSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int enemyTapCount = 0;
    public int friendTapCount = 0;
    public int GameID = 0;
    public Slider gameSlider;

    public float maxTime = 30f;    // total duration in seconds
    public Text TimerText;         // Assign this in the Unity Inspector
    private float currentTime;     // single timer variable
    private bool isTimerRunning = false;

    public GameObject GameOverScreen, GameWinScreen, InfoScreen;
    public GameObject Information;
    public bool GameState = false;
    public BasePlayer Player;

    private ScoreObj Score;

    public GameObject[] face;
    public Transform[] spawnPoints;
    public float spawnDelay = 1f;
    private List<GameObject> spawnedFaces = new List<GameObject>();

    public ParticleSystem poff;

    public GameObject OldGame;
    public GameObject NewGame;

    public Text ScoreText;
    private int currentScore;

    public AudioSource GameOverReal;
    public AudioSource GameOverCartoon;
    public AudioSource Coin;
    public AudioSource Tap;
    public AudioSource UISound;
    public GameObject slimePrefab;
    public ParticleSystem particle;
    public ParticleSystem confetti;

    public AudioSource bgMusic;

    public ParticleSystem upPartical;
    public ParticleSystem downPartical;

    public bool useFixedParticleY = true;
    public float upParticleY = 2f;
    public float downParticleY = -2f;

    [DllImport("__Internal")]
    private static extern void SendScore(int score, int game);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Another instance of GameManager already exists. Destroying this instance.");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        InfoScreen.SetActive(true);

        // Initialize timer
        currentTime = maxTime;
        UpdateTimerUI();

        StartCoroutine(SpawnFacesCoroutine());
    }

    void Update()
    {
        // Only run timer logic while the game is active
        if (!GameState)
            return;



       

        if (isTimerRunning)
        {
            if (gameSlider.value == 0.98f)
            {
                if (confetti != null) confetti.Play();
                GameWin();
                return; // stop further processing this frame
            }

            // count down
            currentTime -= Time.deltaTime;
            currentTime = Mathf.Clamp(currentTime, 0f, maxTime);

            UpdateTimerUI();

            if (currentTime <= 0f)
            {
                // time's up
               

                // decide win/lose
                if (gameSlider.value < 0.5f)
                {
                    GameOVer();
                }
                else if (gameSlider.value >= 0.9f)
                {
                    confetti.Play();
                    GameWin();
                }
                else // tie
                {
                    GameOVer();
                }
            }
        }
    }

    IEnumerator SpawnFacesCoroutine()
    {
        while (true)
        {
            if (GameState)
            {
                if (spawnPoints.Length == 0)
                {
                    Debug.LogWarning("No spawn points assigned!");
                    yield return new WaitForSeconds(spawnDelay);
                    continue;
                }

                // Ensure we don't try to spawn more faces than spawn points
                int maxSpawnable = Mathf.Min(spawnPoints.Length, 2); // you wanted 1 or 2 faces
                int facesToSpawn = Random.Range(1, maxSpawnable + 1); // inclusive upper bound => +1

                // Create a list of available spawn indices and pick without replacement
                List<int> availableSpawnIndices = new List<int>();
                for (int s = 0; s < spawnPoints.Length; s++)
                    availableSpawnIndices.Add(s);

                // Keep track of one spawned face position in case spawnPoints < 2
                Vector3 anySpawnedPos = Vector3.zero;

                for (int i = 0; i < facesToSpawn; i++)
                {
                    int pickIndex = Random.Range(0, availableSpawnIndices.Count);
                    int spawnIndex = availableSpawnIndices[pickIndex];
                    availableSpawnIndices.RemoveAt(pickIndex); // remove so it can't be chosen again this batch

                    int randomIndex = Random.Range(0, face.Length);
                    GameObject randomFace = face[randomIndex];

                    GameObject spawnedFace = Instantiate(randomFace, spawnPoints[spawnIndex].position, Quaternion.identity);
                    spawnedFaces.Add(spawnedFace);
                    anySpawnedPos = spawnedFace.transform.position;

                    // Ensure a Face (mover) exists — either on prefab or add one:
                    Face mover = spawnedFace.GetComponent<Face>();
                    if (mover == null)
                    {
                        mover = spawnedFace.AddComponent<Face>();
                    }

                    // Set direction depending on spawn point index:
                    if (spawnIndex == 0)
                    {
                        mover.direction = Vector2.up;
                    }
                    else if (spawnIndex == 1)
                    {
                        mover.direction = Vector2.down;
                    }
                    else
                    {
                        mover.direction = Vector2.up;
                    }

                    // optional: set different speeds per spawn point
                    mover.speed = 2f; // tweak as needed
                }

                // Play both up & down particles at appropriate positions (simultaneously)
                Vector3 upPos;
                Vector3 downPos;
                if (spawnPoints.Length >= 2)
                {
                    Vector3 upBase = spawnPoints[0].position;
                    Vector3 downBase = spawnPoints[1].position;

                    upPos = new Vector3(
                        upBase.x,
                        useFixedParticleY ? upParticleY : upBase.y,
                        upBase.z
                    );

                    downPos = new Vector3(
                        downBase.x,
                        useFixedParticleY ? downParticleY : downBase.y,
                        downBase.z
                    );
                }
                else
                {
                    // only one spawn point — play both at that spawn's x/z but use chosen Y
                    Vector3 basePos = anySpawnedPos;
                    upPos = new Vector3(basePos.x, useFixedParticleY ? upParticleY : basePos.y, basePos.z);
                    downPos = new Vector3(basePos.x, useFixedParticleY ? downParticleY : basePos.y, basePos.z);
                }

                PlayUpAndDownParticlesAt(upPos, downPos);


                yield return new WaitForSeconds(spawnDelay);
            }
            else
            {
                yield return null;
            }
        }
    }


    private void PlayUpAndDownParticlesAt(Vector3 upPosition, Vector3 downPosition)
    {
        if (upPartical != null)
        {
            upPartical.transform.position = upPosition;
            upPartical.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            upPartical.Play();
        }

        if (downPartical != null)
        {
            downPartical.transform.position = downPosition;
            downPartical.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            downPartical.Play();
        }
    }


    public void SpawnSlimeAt(Vector2 position)
    {
        particle.transform.position = position;
        particle.Play();
    }

    private void DestroyAllSpawnedFaces()
    {
        foreach (GameObject faceObj in spawnedFaces)
        {
            if (faceObj != null)
            {
                Destroy(faceObj);
            }
        }
        spawnedFaces.Clear();
    }

    private void UpdateTimerUI()
    {
        if (TimerText == null)
            return;

        int minutes = Mathf.FloorToInt(currentTime / 60f);
        int seconds = Mathf.FloorToInt(currentTime % 60f);
        TimerText.text = $"{minutes:00}:{seconds:00}";
    }

    public void PlayGame()
    {
        Time.timeScale = 1;
        Information.SetActive(false);

        GameState = true;
        isTimerRunning = true;
    }

    public void PauseGame()
    {
        Information.SetActive(true);
        isTimerRunning = false;
        StartCoroutine(Pause());
    }

    public void uiSound()
    {
        UISound.Play();
    }

    IEnumerator Pause()
    {
        yield return new WaitForSeconds(0.2f);
        Time.timeScale = 0;
    }

    public void GameWin()
    {
        bgMusic.Pause();
        StartCoroutine(ResumeBgMusicAfterDelay());
        DestroyAllSpawnedFaces();
        Debug.Log(enemyTapCount);
        Debug.Log(friendTapCount);
        GameState = false;
        isTimerRunning = false;
        Invoke(nameof(DoShowGameWin), 0.5f);
        Debug.Log(currentScore);
        SendScore(currentScore, 200);
    }

    public void GameOVer()
    {
        Debug.Log(enemyTapCount);
        Debug.Log(friendTapCount);
        DestroyAllSpawnedFaces();
        bgMusic.Pause();
        StartCoroutine(ResumeBgMusicAfterDelay());
        GameState = false;
        isTimerRunning = false;
        Invoke(nameof(DoShowGameOver), 0.5f);
        Debug.Log(currentScore);
        SendScore(currentScore, 200);
    }

    private IEnumerator ResumeBgMusicAfterDelay()
    {
        // Wait in real time (ignores timeScale)
        yield return new WaitForSecondsRealtime(3);

        // Only resume if you’re still not in the middle of another GameOver

        bgMusic.UnPause();
    }


    private void DoShowGameOver()
    {
        GameOverScreen.SetActive(true);
    }
    private void DoShowGameWin()
    {
        GameWinScreen.SetActive(true);
    }

    public void GameResetScreen()
    {
        isTimerRunning = false;
        enemyTapCount = 0;
        friendTapCount = 0;
        ScoreText.text = "0";
        Score.score = 0;
        currentScore = 0;

        InfoScreen.SetActive(false);
        GameOverScreen.SetActive(false);
        GameWinScreen.SetActive(false);

        // reset timer
        currentTime = maxTime;
        UpdateTimerUI();

        GameState = true;      // allow spawning and Update loop
        isTimerRunning = true; // start countdown
        Player.Reset();
    }

    public void AddScore()
    {
        if (int.TryParse(ScoreText.text, out currentScore))
        {
            currentScore += 10;
            ScoreText.text = currentScore.ToString();
        }
        else
        {
            ScoreText.text = "0";
        }
    }

    public void AddScore(float f)
    {
        Score.score += f;
    }

    public Vector2 GetRandomPointInsideSprite(SpriteRenderer SpawnBounds)
    {
        if (SpawnBounds == null || SpawnBounds.sprite == null)
        {
            Debug.LogWarning("Invalid sprite renderer or sprite.");
            return Vector2.zero;
        }

        Bounds bounds = SpawnBounds.sprite.bounds;
        Vector2 randomPoint = new Vector2(
            Random.Range(bounds.min.x, bounds.max.x),
            Random.Range(bounds.min.y, bounds.max.y)
        );

        return SpawnBounds.transform.TransformPoint(randomPoint);
    }

    public struct ScoreObj
    {
        public float score;
    }
}
