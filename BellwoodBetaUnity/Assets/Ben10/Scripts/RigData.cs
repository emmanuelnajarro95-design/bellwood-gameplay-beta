using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace AlienGenesis
{
    /// <summary>Malla con huesos exportada por las herramientas (formato B10C).</summary>
    public sealed class RigMeshData
    {
        public string[] boneNames;
        public int[] parent;
        public Vector3[] bindPos;
        public Vector3[] verts, normals;
        public Vector2[] uv;
        public BoneWeight[] weights;
        public int[] subMaterial;
        public int[][] subIndices;

        static float[] ReadFloats(BinaryReader br, int n)
        {
            byte[] bytes = br.ReadBytes(n * 4);
            float[] f = new float[n];
            Buffer.BlockCopy(bytes, 0, f, 0, n * 4);
            return f;
        }

        static string ReadStr(BinaryReader br)
        {
            int len = br.ReadByte();
            return Encoding.ASCII.GetString(br.ReadBytes(len));
        }

        public static RigMeshData Parse(byte[] data)
        {
            var d = new RigMeshData();
            using (var ms = new MemoryStream(data))
            using (var br = new BinaryReader(ms))
            {
                string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (magic != "B10C") throw new InvalidDataException("Archivo de malla invalido");
                br.ReadInt32();
                int nb = br.ReadInt32();
                d.boneNames = new string[nb]; d.parent = new int[nb]; d.bindPos = new Vector3[nb];
                for (int i = 0; i < nb; i++)
                {
                    d.boneNames[i] = ReadStr(br);
                    d.parent[i] = br.ReadInt32();
                    float x = br.ReadSingle(), y = br.ReadSingle(), z = br.ReadSingle();
                    d.bindPos[i] = new Vector3(x, y, z);
                }
                int nv = br.ReadInt32();
                float[] p = ReadFloats(br, nv * 3), n = ReadFloats(br, nv * 3), u = ReadFloats(br, nv * 2);
                d.verts = new Vector3[nv]; d.normals = new Vector3[nv]; d.uv = new Vector2[nv];
                for (int i = 0; i < nv; i++)
                {
                    d.verts[i] = new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
                    d.normals[i] = new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]);
                    d.uv[i] = new Vector2(u[i * 2], u[i * 2 + 1]);
                }
                byte[] bi = br.ReadBytes(nv * 4);
                float[] w = ReadFloats(br, nv * 4);
                d.weights = new BoneWeight[nv];
                for (int i = 0; i < nv; i++)
                {
                    var bw = new BoneWeight();
                    bw.boneIndex0 = bi[i * 4]; bw.boneIndex1 = bi[i * 4 + 1]; bw.boneIndex2 = bi[i * 4 + 2]; bw.boneIndex3 = bi[i * 4 + 3];
                    bw.weight0 = w[i * 4]; bw.weight1 = w[i * 4 + 1]; bw.weight2 = w[i * 4 + 2]; bw.weight3 = w[i * 4 + 3];
                    d.weights[i] = bw;
                }
                int ns = br.ReadInt32();
                d.subMaterial = new int[ns]; d.subIndices = new int[ns][];
                for (int s = 0; s < ns; s++)
                {
                    d.subMaterial[s] = br.ReadInt32();
                    int cnt = br.ReadInt32();
                    byte[] raw = br.ReadBytes(cnt * 2);
                    ushort[] us = new ushort[cnt];
                    Buffer.BlockCopy(raw, 0, us, 0, cnt * 2);
                    int[] idx = new int[cnt];
                    for (int k = 0; k < cnt; k++) idx[k] = us[k];
                    d.subIndices[s] = idx;
                }
            }
            return d;
        }
    }

    /// <summary>Un clip de animacion: rotaciones locales por hueso (30 fps) y posicion de la raiz.</summary>
    public sealed class RigClip
    {
        public string name;
        public float fps;
        public int frames;
        public bool loop;
        public int anchor;      // 0 suelo, 1 pelvis, 2 fijo
        public float speed;     // velocidad nominal (m/s) para sincronizar
        public int[] trackBone;
        public Quaternion[][] rot;
        public int[] rootBone;
        public Vector3[][] rootPos;

        public float Duration { get { return loop ? frames / fps : Mathf.Max(1, frames - 1) / fps; } }
    }

    public sealed class RigClipSet
    {
        public RigClip[] clips;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();

        public bool TryGet(string name, out int i) { return index.TryGetValue(name, out i); }

        static float[] ReadFloats(BinaryReader br, int n)
        {
            byte[] bytes = br.ReadBytes(n * 4);
            float[] f = new float[n];
            Buffer.BlockCopy(bytes, 0, f, 0, n * 4);
            return f;
        }

        public static RigClipSet Parse(byte[] data)
        {
            var set = new RigClipSet();
            using (var ms = new MemoryStream(data))
            using (var br = new BinaryReader(ms))
            {
                string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (magic != "B10A") throw new InvalidDataException("Archivo de animaciones invalido");
                br.ReadInt32();
                br.ReadInt32();                 // numero de huesos
                int nc = br.ReadInt32();
                set.clips = new RigClip[nc];
                for (int c = 0; c < nc; c++)
                {
                    var clip = new RigClip();
                    int len = br.ReadByte();
                    clip.name = Encoding.ASCII.GetString(br.ReadBytes(len));
                    clip.fps = br.ReadSingle();
                    clip.frames = br.ReadInt32();
                    clip.loop = br.ReadByte() != 0;
                    clip.anchor = br.ReadByte();
                    clip.speed = br.ReadSingle();
                    int nt = br.ReadInt32();
                    clip.trackBone = new int[nt]; clip.rot = new Quaternion[nt][];
                    for (int t = 0; t < nt; t++)
                    {
                        clip.trackBone[t] = br.ReadInt32();
                        float[] f = ReadFloats(br, clip.frames * 4);
                        var q = new Quaternion[clip.frames];
                        for (int k = 0; k < clip.frames; k++) q[k] = new Quaternion(f[k * 4], f[k * 4 + 1], f[k * 4 + 2], f[k * 4 + 3]);
                        clip.rot[t] = q;
                    }
                    int nr = br.ReadInt32();
                    clip.rootBone = new int[nr]; clip.rootPos = new Vector3[nr][];
                    for (int t = 0; t < nr; t++)
                    {
                        clip.rootBone[t] = br.ReadInt32();
                        float[] f = ReadFloats(br, clip.frames * 3);
                        var v = new Vector3[clip.frames];
                        for (int k = 0; k < clip.frames; k++) v[k] = new Vector3(f[k * 3], f[k * 3 + 1], f[k * 3 + 2]);
                        clip.rootPos[t] = v;
                    }
                    set.clips[c] = clip;
                    set.index[clip.name] = c;
                }
            }
            return set;
        }
    }
}
