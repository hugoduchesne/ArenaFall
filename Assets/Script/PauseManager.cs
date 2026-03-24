using UnityEngine;

public class PauseManager : MonoBehaviour
{
    private void Start()
    {
        GameSessionManager.Instance.StartGame();
    }

    private void Update()
    {
        // Écouter l'input Pause de n'importe quel PlayerInputController
        var controllers = FindObjectsByType<PlayerInputController>(FindObjectsSortMode.None);
        foreach (var controller in controllers)
        {
            if (controller.IsDown(EAction.Pause))
            {
                TogglePause();
                break;
            }
        }
    }

    private void TogglePause()
    {
        var gsm = GameSessionManager.Instance;

        if (gsm.State == GameState.Playing)
        {
            gsm.PauseGame();
            UIManager.Instance.ShowPanel("pause");
        }
        else if (gsm.State == GameState.Paused)
        {
            gsm.ResumeGame();
            UIManager.Instance.HidePanel("pause"); // ← nouveau
        }
    }
}
