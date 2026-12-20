using UnityEngine;

/// Arranca todo solo al darle Play, en cualquier escena (incluso vacia). No hay que armar nada a mano.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (GameObject.Find("Ben10Game") != null) return;
        GameObject g = new GameObject("Ben10Game");
        g.AddComponent<GameRoot>();
    }
}
