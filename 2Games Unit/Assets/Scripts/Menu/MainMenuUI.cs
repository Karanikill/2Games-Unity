using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles Main Menu navigation buttons for launching CameraGame (Warehouse) and BeerCollecter (Collector).
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private UnityEngine.UI.Button _cameraGameButton;
    [SerializeField] private UnityEngine.UI.Button _beerCollectorButton;

    [Header("Target Scenes")]
    [SerializeField] private string _cameraGameSceneName = "Warehouse";
    [SerializeField] private string _beerCollectorSceneName = "Collector";

    private void OnEnable()
    {
        if (_cameraGameButton != null)
        {
            _cameraGameButton.onClick.AddListener(LoadCameraGame);
        }

        if (_beerCollectorButton != null)
        {
            _beerCollectorButton.onClick.AddListener(LoadBeerCollector);
        }
    }

    private void OnDisable()
    {
        if (_cameraGameButton != null)
        {
            _cameraGameButton.onClick.RemoveListener(LoadCameraGame);
        }

        if (_beerCollectorButton != null)
        {
            _beerCollectorButton.onClick.RemoveListener(LoadBeerCollector);
        }
    }

    private void Start()
    {
        if (_cameraGameButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_cameraGameButton.gameObject);
        }
    }

    public void LoadCameraGame()
    {
        if (!string.IsNullOrEmpty(_cameraGameSceneName))
        {
            SceneManager.LoadScene(_cameraGameSceneName);
        }
    }

    public void LoadBeerCollector()
    {
        if (!string.IsNullOrEmpty(_beerCollectorSceneName))
        {
            SceneManager.LoadScene(_beerCollectorSceneName);
        }
    }
}
