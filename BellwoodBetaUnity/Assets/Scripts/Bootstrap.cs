using UnityEngine;

/// Arranca todo solo al darle Play, en cualquier escena (incluso vacia). No hay que armar nada a mano.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (GameObject.Find("HomelanderGame") != null) return;
        GameObject g = new GameObject("HomelanderGame");
        g.AddComponent<GameRoot>();
    }
}
