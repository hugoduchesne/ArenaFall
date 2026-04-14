using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstrap : MonoBehaviour
{
    [SerializeField] private GameObject uiManagerPrefab;
    [SerializeField] private GameObject inputManagerPrefab;
    [SerializeField] private GameObject gameSessionManagerPrefab;
    [SerializeField] private GameObject audioManagerPrefab;

    private IEnumerator Start()
    {
        Instantiate(audioManagerPrefab);
        Instantiate(uiManagerPrefab);
        Instantiate(inputManagerPrefab);
        Instantiate(gameSessionManagerPrefab);

        yield break;
    }
}
