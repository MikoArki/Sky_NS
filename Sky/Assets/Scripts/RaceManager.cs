using UnityEngine;
using TMPro;

public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("UI Text References")]
    [SerializeField] private TMP_Text currentTimeText;
    [SerializeField] private TMP_Text bestTimeText;

    [Header("Race Config")]
    [SerializeField] private float penaltyTimeSeconds = 5.0f;

    private float _timer = 0.0f;
    private bool _isRacing = false;
    private bool _isFinished = false;
    private float _bestTime = float.MaxValue;

    private const string BestTimeKey = "RaceBestTime";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        LoadBestTime();
        UpdateCurrentTimeUI();
    }

    private void Update()
    {
        if (_isRacing && !_isFinished)
        {
            _timer += Time.deltaTime;
            UpdateCurrentTimeUI();
        }
    }

    public void StartRace()
    {
        if (_isRacing) return;

        _timer = 0.0f;
        _isRacing = true;
        _isFinished = false;
        UpdateCurrentTimeUI();
        Debug.Log("Race started!");
    }

    public void AddPenalty()
    {
        if (!_isRacing || _isFinished) return;

        _timer += penaltyTimeSeconds;
        UpdateCurrentTimeUI();
        Debug.Log($"Penalty added! +{penaltyTimeSeconds} seconds.");
    }

    public void FinishRace()
    {
        if (!_isRacing || _isFinished) return;

        _isFinished = true;
        _isRacing = false;
        Debug.Log($"Race finished! Final Time: {FormatTime(_timer)}");

        CheckAndSaveBestTime();
    }

    private void CheckAndSaveBestTime()
    {
        if (_timer < _bestTime)
        {
            _bestTime = _timer;
            PlayerPrefs.SetFloat(BestTimeKey, _bestTime);
            PlayerPrefs.Save();
            UpdateBestTimeUI();
            Debug.Log($"New Highscore saved! Best Time: {FormatTime(_bestTime)}");
        }
    }

    private void LoadBestTime()
    {
        if (PlayerPrefs.HasKey(BestTimeKey))
        {
            _bestTime = PlayerPrefs.GetFloat(BestTimeKey);
            UpdateBestTimeUI();
        }
        else
        {
            _bestTime = float.MaxValue;
            if (bestTimeText != null)
            {
                bestTimeText.text = "Best: --:--.--";
            }
        }
    }

    private void UpdateCurrentTimeUI()
    {
        if (currentTimeText != null)
        {
            currentTimeText.text = "Time: " + FormatTime(_timer);
        }
    }

    private void UpdateBestTimeUI()
    {
        if (bestTimeText != null)
        {
            bestTimeText.text = "Best: " + FormatTime(_bestTime);
        }
    }

    private string FormatTime(float timeInSeconds)
    {
        if (timeInSeconds == float.MaxValue) return "--:--.--";
        
        int minutes = Mathf.FloorToInt(timeInSeconds / 60);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60);
        int milliseconds = Mathf.FloorToInt((timeInSeconds * 100) % 100);

        return string.Format("{0:00}:{1:00}.{2:00}", minutes, seconds, milliseconds);
    }
}
