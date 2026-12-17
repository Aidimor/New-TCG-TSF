using UnityEngine;
using UnityEngine.SceneManagement;

public class ShopMainController : MonoBehaviour
{
    [System.Serializable]
    public enum TargetScene
    {
        Shop,
        Fight
    }

    [Header("Target Scene")]
    public TargetScene _scene;

    [Header("Scene Names (Build Settings)")]
    public string shopSceneName = "Shop";
    public string fightSceneName = "Fight";

    void Start()
    {
        string nextSceneName = _scene == TargetScene.Shop ? shopSceneName : fightSceneName;

        if (!string.IsNullOrEmpty(nextSceneName) &&
            SceneManager.GetActiveScene().name != nextSceneName)
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    void Update()
    {

    }
}