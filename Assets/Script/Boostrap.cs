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

        Instantiate(uiManagerPrefab);
        Instantiate(inputManagerPrefab);
        Instantiate(gameSessionManagerPrefab);

        yield break;
    }
}
