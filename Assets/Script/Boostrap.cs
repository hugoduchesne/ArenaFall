using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    private IEnumerator Start()
    {
        Debug.Log("Bootstrap loaded.");
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
