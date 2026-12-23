using UnityEngine;
using UnityEngine.SceneManagement;

public static class ReadySignal
{
    // unity-web.mjs smoke waits for this text in the browser console.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Report() => Debug.Log($"[unity-web] ready: {SceneManager.GetActiveScene().name}");
}
