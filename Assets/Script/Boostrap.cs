using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private GameObject uiManagerPrefab;
    [SerializeField] private GameObject inputManagerPrefab;

    private IEnumerator Start()
    {
        Debug.Log("Bootstrap chargé");

        Instantiate(uiManagerPrefab);
        Instantiate(inputManagerPrefab);

        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
