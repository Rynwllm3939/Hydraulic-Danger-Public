using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public enum GameState
{
    Idle,
    Ready,
    GamePlay,
    Finished
}

public enum WaveReachability
{
    Unreachable,
    Stationary,
    Dynamic
}
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Score")]
    [SerializeField] private TextMeshProUGUI _scoreText;
    private int _score = 0;

    [Header("Game Components")]
    private List<PressController> _allPresses;
    private List<PressController> _pendingLandings = new();
    [SerializeField] private float _baseFallSpeed = 5f;
    [SerializeField] private float _maxFallSpeed = 8f;
    [SerializeField] private float _speedIncrement = 0.1f;
    [SerializeField] private float _smallHole = 0.65f;
    [SerializeField] private float _bigHole = 0.5f;
    [SerializeField] private float _wall = 2.0f;
    private int _pressesLandedThisWave = 0;
    private bool _isWaitingForTutorial = false;
    private List<float[]> _wavePatterns = new List<float[]>();
    private GameState _currentState = GameState.Idle;

    [Header("Other game objects")]
    private PlayerController _player;
    [SerializeField] private GameObject _gameOverScreen;
    [SerializeField] private GameObject _tutorialScreen;
    [SerializeField] private GameObject _readyScreen;
    [SerializeField] private GameObject _readyText;
    [SerializeField] private GameObject _goText;
    [SerializeField] private AudioClip _gameMusic;
    [SerializeField] private AudioClip _scoreSound;
    [SerializeField] private AudioClip _squashSound;
    [SerializeField] private AudioSource _SFXSource;

    [Header("Wave Variables")]
    private int _previousWaveIndex = -1;
    [SerializeField] private float _reactionTime = 0.3f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }
    void Start()
    {
        _currentState = GameState.Idle;

        _SFXSource.clip = _gameMusic;
        _SFXSource.loop = true;
        _SFXSource.volume = 0.1f;
        _SFXSource.Play();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("Player not found!");
            enabled = false;
            return;
        }
        _player = playerObject.GetComponent<PlayerController>();
        if (_player == null)
        {
            Debug.LogError("PlayerController not found!");
            enabled = false;
            return;
        }
        _allPresses = new List<PressController>();
        GameObject[] pressObjects = GameObject.FindGameObjectsWithTag("Press");

        foreach (GameObject obj in pressObjects)
        {
            PressController pressController = obj.GetComponent<PressController>();

            if (pressController == null)
            {
                Debug.LogError($"Missing PressController on {obj.name}.");
                enabled = false;
                return;
            }
            _allPresses.Add(pressController);
        }

        if (_allPresses.Count != 5)
        {
            Debug.LogError($"Expected 5 presses, but found {_allPresses.Count}.");
            enabled = false;
            return;
        }

        _allPresses.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        //Each pattern contains the X scales of the waves' presses from left to right
        _wavePatterns.Add(new float[] { _bigHole, _bigHole, _wall, _wall, _wall });
        _wavePatterns.Add(new float[] { _smallHole, _bigHole, _wall, _wall, _wall });
        _wavePatterns.Add(new float[] { _wall, _wall, _bigHole, _wall, _wall });
        _wavePatterns.Add(new float[] { _wall, _wall, _smallHole, _bigHole, _wall });
        _wavePatterns.Add(new float[] { _wall, _wall, _wall, _bigHole, _bigHole });
        _wavePatterns.Add(new float[] { _smallHole, _smallHole, _wall, _wall, _wall });
        _wavePatterns.Add(new float[] { _bigHole, _smallHole, _wall, _wall, _wall });
        _wavePatterns.Add(new float[] { _wall, _wall, _smallHole, _wall, _wall });
        _wavePatterns.Add(new float[] { _wall, _wall, _wall, _smallHole, _bigHole });
        _wavePatterns.Add(new float[] { _wall, _wall, _wall, _smallHole, _smallHole });

        foreach (float[] wavePattern in _wavePatterns)
        {
            if (wavePattern.Length != _allPresses.Count)
            {
                Debug.LogError($"Invalid wave pattern: expected {_allPresses.Count} values, but found {wavePattern.Length}.");
                enabled = false;
                return;
            }
        }

        if (PlayerPrefs.GetInt("isWaitingForTutorial", 0) == 0)
        {
            _isWaitingForTutorial = true;
            _tutorialScreen.SetActive(true);
            _readyScreen.SetActive(false);
        }
        else
        {
            _isWaitingForTutorial = false;
            _tutorialScreen.SetActive(false);
        }
        
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            QuitGame();
        }

        if (_currentState == GameState.Idle && Input.GetKeyDown(KeyCode.Return))
        {
            _currentState = GameState.Ready;
            if (_isWaitingForTutorial)
            {
                _isWaitingForTutorial = false;
                _tutorialScreen.SetActive(false);

                PlayerPrefs.SetInt("isWaitingForTutorial", 1);
                PlayerPrefs.Save();
            }
            StartCoroutine(ReadyCoroutine());
        }
    }

    private void FixedUpdate()
    {
        if (_currentState == GameState.GamePlay)
        {
            foreach (PressController press in _pendingLandings)
            {
                ProcessLanding(press);
            }
        }
        _pendingLandings.Clear();
    }

    private void AddScore(int amount)
    {
        _score += amount;
        _scoreText.text = "Score: " + _score;
        _SFXSource.PlayOneShot(_scoreSound, 2f);
    }

    public void GameOver()
    {
        if (_currentState == GameState.Finished) return;
        _currentState = GameState.Finished;
        _gameOverScreen.SetActive(true);
        foreach (PressController press in _allPresses)
        {
            press.StopPress();
        }
    }
    
    private void StartNewWave()
    {
        if (_currentState != GameState.GamePlay) return;
        _pressesLandedThisWave = 0;

        if (_wavePatterns.Count == 0)
        {
            GameOver();
            Debug.LogError($"Wave Pattern is empty!");
            return;
        }

        float currentFallSpeed = _baseFallSpeed + _score * _speedIncrement;
        if (currentFallSpeed >= _maxFallSpeed) currentFallSpeed = _maxFallSpeed;

        List<int> dynamicPatterns = new List<int>();
        List<int> stationaryPatterns = new List<int>();

        for (int i = 0; i < _wavePatterns.Count; i++)
        {
            WaveReachability reachability = CalculateSafeOpenings(_wavePatterns[i], currentFallSpeed);
            if (reachability == WaveReachability.Dynamic && i != _previousWaveIndex)
            {
                dynamicPatterns.Add(i);
            }
            else if (reachability == WaveReachability.Stationary && i != _previousWaveIndex)
            {
                stationaryPatterns.Add(i);
            }
        }

        List<int> eligiblePatterns = dynamicPatterns;

        // Stationary fallback
        if (eligiblePatterns.Count == 0)
        {
            eligiblePatterns = stationaryPatterns;
        }

        // Previous pattern fallback
        if (eligiblePatterns.Count == 0 &&
            _previousWaveIndex >= 0 &&
            _previousWaveIndex < _wavePatterns.Count)
        {
            WaveReachability reachability = CalculateSafeOpenings(
                _wavePatterns[_previousWaveIndex], currentFallSpeed);

            if (reachability != WaveReachability.Unreachable)
            {
                eligiblePatterns.Add(_previousWaveIndex);
            }
        }

        // Reduced-speed fallback
        if (eligiblePatterns.Count == 0)
        {
            currentFallSpeed = _baseFallSpeed;

            for (int i = 0; i < _wavePatterns.Count; i++)
            {
                WaveReachability reachability = CalculateSafeOpenings(
                    _wavePatterns[i], currentFallSpeed);

                if (reachability != WaveReachability.Unreachable)
                {
                    eligiblePatterns.Add(i);
                }
            }

            if (eligiblePatterns.Count == 0)
            {
                GameOver();
                Debug.LogError("No reachable wave patterns!");
                return;
            }
        }
        
        int randomIndex = Random.Range(0, eligiblePatterns.Count);
        int randomPatternIndex = eligiblePatterns[randomIndex];
        
        _previousWaveIndex = randomPatternIndex;

        float[] chosenPattern = _wavePatterns[randomPatternIndex];

        for (int i = 0; i < _allPresses.Count; i++)
        {
            float newXScale = chosenPattern[i];
            _allPresses[i].SetFallSpeed(currentFallSpeed);
            _allPresses[i].BeginRise(newXScale);
        }
    }

    public void PressHasLanded(PressController press)
    {
        _pendingLandings.Add(press);
    }
    private void ProcessLanding(PressController press)
    {
        if (_currentState != GameState.GamePlay) return;
        if (!press.TryLand()) return;
        _pressesLandedThisWave++;
        _SFXSource.PlayOneShot(_squashSound, 0.7f);

        if (_pressesLandedThisWave >= _allPresses.Count)
        {
            AddScore(1);
            StartNewWave();
        }
    }

    private float CalculateReachableDistance(float currentFallSpeed)
    {
        //7.1 is gotten from 13(starting Y value of press) - 5.5(half height of press) - 0.4(top y of player collider)
        float timeBeforeCollision = 7.1f / currentFallSpeed;
        float availableTime = Mathf.Max(0f, timeBeforeCollision - _reactionTime);
        float reachableDistance = _player.MoveSpeed * availableTime;

        return reachableDistance;
    }

    private WaveReachability CalculateSafeOpenings(float[] pattern, float currentFallSpeed)
    {
        bool dynamicOpeningFound = false;
        float playerX = _player.transform.position.x;
        float reachableDistance = CalculateReachableDistance(currentFallSpeed);
        for (int i = 0; i < _allPresses.Count - 1; i++)
        {
            float leftPressX = _allPresses[i].transform.position.x;
            float rightPressX = _allPresses[i + 1].transform.position.x;

            float leftPressWidth = pattern[i];
            float rightPressWidth = pattern[i + 1];

            float rightEdge = leftPressX + leftPressWidth / 2f;
            float leftEdge = rightPressX - rightPressWidth / 2f;

            float gapWidth = leftEdge - rightEdge;

            if (gapWidth > 0.4f)
            {
                //0.2f is used so that the player can fit right into the edges, 0.2 is also half the player collider size
                float safeMinX = rightEdge + 0.2f;
                float safeMaxX = leftEdge - 0.2f;

                float requiredDistance = 0f;

                if (playerX < safeMinX)
                {
                    requiredDistance = safeMinX - playerX;
                }
                else if (playerX > safeMaxX)
                {
                    requiredDistance = playerX - safeMaxX;
                }
                else
                {
                    return WaveReachability.Stationary;
                }

                if (requiredDistance <= reachableDistance)
                {
                    dynamicOpeningFound = true;
                }
            }
        }
        if (dynamicOpeningFound) return WaveReachability.Dynamic;
        else return WaveReachability.Unreachable;
    }

    private IEnumerator ReadyCoroutine()
    {
        if(_currentState == GameState.Ready)
        {
            _readyScreen.SetActive(true);
            _readyText.SetActive(true);
            yield return new WaitForSeconds(1f);

            _readyText.SetActive(false);
            _goText.SetActive(true);
            yield return new WaitForSeconds(1f);

            _goText.SetActive(false);
            _readyScreen.SetActive(false);
            _currentState = GameState.GamePlay;

            _player.isAlive = true;
            StartNewWave();
        } 
    }
    
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void QuitGame()
    {
        SceneManager.LoadScene("Main Menu");
    }
}
