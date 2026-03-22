using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private GameObject uiManagerPrefab;
    [SerializeField] private GameObject inputManagerPrefab;
    [SerializeField] private GameObject gameSessionManagerPrefab;

    private IEnumerator Start()
    {
        Debug.Log("Bootstrap chargé");

        Instantiate(uiManagerPrefab);
        Instantiate(inputManagerPrefab);
        Instantiate(gameSessionManagerPrefab);

        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
