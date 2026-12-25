using System;
using UnityEngine;

namespace AlienGenesis
{
    [Serializable] public class V3J { public float x, y, z; public Vector3 ToVector() { return new Vector3(x, y, z); } }
    [Serializable] public class BoundsJ { public float minX, maxX, minZ, maxZ; }

    /// <summary>Contenido de map_meta.json (espacio de Unity).</summary>
    [Serializable]
    public class MapMetaData
    {
        public float sea = -9f;
        public float cell = 128f;
        public V3J spawn;
        public V3J[] cores;
        public V3J[] waterCores;
        public BoundsJ bounds;
    }

    /// <summary>Referencias a los assets pesados del juego. Lo crea el menu Ben10 > Construir TODO y vive en Resources.</summary>
    public sealed class GameAssets : ScriptableObject
    {
        public TextAsset mapChunks;
        public TextAsset mapMeta;
        public Material[] mapMaterials;
        public Material waterMaterial;     // sistema de agua (LazySakana)
        public Material waterFallback;     // agua simple para calidad baja
        public Material additive;          // brillos aditivos (glow)
        public Material coreSolid;         // nucleos Omnitrix
        public Texture2D glowTex;
        public Texture2D ringTex;

        public const string ResourcePath = "Ben10/GameAssets";
        public static GameAssets Load() { return Resources.Load<GameAssets>(ResourcePath); }

        public MapMetaData ParseMeta()
        {
            if (mapMeta == null) return null;
            return JsonUtility.FromJson<MapMetaData>(mapMeta.text);
        }
    }
}
