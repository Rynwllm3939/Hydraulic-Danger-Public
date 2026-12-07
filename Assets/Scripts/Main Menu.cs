using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private AudioSource _mainMenuSource;
    [SerializeField] private AudioClip _mainMenuMusic;
    [SerializeField] private AudioClip _factorySounds;
    [SerializeField] private CanvasGroup _curtainGroup;
    [SerializeField] private GameObject _tutorialPanel;
    [SerializeField, Min(0.1f)] private float _transitionTime = 0.5f;
    private bool _isTransitioning = false;
    // Start is called before the first frame update
    void Start()
    {
        _mainMenuSource.clip = _mainMenuMusic;
        _mainMenuSource.loop = true;
        _mainMenuSource.volume = 0.15f;
        _mainMenuSource.Play();

        StartCoroutine(FactorySound());
    }

    IEnumerator TransitionScene(int sceneIndex)
    {
        _curtainGroup.blocksRaycasts = true;
        float elapsed = 0;
        while(elapsed < _transitionTime)
        {
            elapsed += Time.deltaTime;
            _curtainGroup.alpha =Mathf.Clamp01(elapsed / _transitionTime);
            yield return null;
        }
        _curtainGroup.alpha = 1f;
        SceneManager.LoadScene(sceneIndex);
    }

    private IEnumerator FactorySound(){
        while (true)
        {
            _mainMenuSource.PlayOneShot(_factorySounds, 0.3f);

            yield return new WaitForSeconds(Random.Range(20f,30f));
        }
    }

    public void StartGame()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;
        StartCoroutine(TransitionScene(1));
    }

    public void ShowTutorial()
    {
        _tutorialPanel.SetActive(true);
    }

    public void CloseTutorial()
    {
        _tutorialPanel.SetActive(false);
    }
    public void QuitGame()
    {
        Application.Quit();
    }
}
