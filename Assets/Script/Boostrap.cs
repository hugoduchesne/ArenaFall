using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private GameObject uiManagerPrefab;

    private IEnumerator Start()
    {
        Debug.Log("Bootstrap chargé");
        Instantiate(uiManagerPrefab);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
