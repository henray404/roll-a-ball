using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Modifikasi: dipasang di WinText, jadi hanya aktif setelah menang atau kalah.
public class RestartOnR : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
