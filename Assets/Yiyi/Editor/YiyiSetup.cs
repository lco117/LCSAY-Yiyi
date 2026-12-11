using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lcsay.Yiyi.EditorTools
{
    /// <summary>从 FBX 生成材质、动画、Animator、Prefab 和演示场景。菜单 Yiyi/Rebuild 可重跑。</summary>
    public static class YiyiSetup
    {
        const string Root = "Assets/Yiyi";

        static readonly string[] Props =
        {
            "Prop_Hearts", "Prop_Sparkles", "Prop_Question", "Prop_Zzz", "Prop_Bangs", "Prop_Moon", "Prop_Anger",
            "Prop_Tears", "Prop_Sweat", "Prop_Check", "Prop_Hi", "Prop_RecDot", "Prop_NoSignal", "Prop_InputBox"
        };

        // ---------------- 材质 ----------------
        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        static Material Mat(string name, Shader shader, Action<Material> setup)
        {
            var path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            setup(m);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Toon(string name, string color, string shade, string gloss, float outline)
        {
            return Mat(name, Shader.Find("Yiyi/Toon"), m =>
            {
                m.SetColor("_Color", Hex(color));
                m.SetColor("_ShadeColor", Hex(shade));
                m.SetColor("_GlossColor", Hex(gloss));
                m.SetFloat("_OutlineWidth", outline);
                m.SetShaderPassEnabled("Always", outline > 0);
            });
        }

        static Dictionary<string, Material> BuildMaterials()
        {
            var tex = (TextureImporter)AssetImporter.GetAtPath($"{Root}/Textures/yiyi_eyes.png");
            tex.alphaIsTransparency = true;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.mipmapEnabled = true;
            tex.anisoLevel = 4;
            tex.maxTextureSize = 2048;
            tex.npotScale = TextureImporterNPOTScale.None;
            tex.textureCompression = TextureImporterCompression.CompressedHQ;
            tex.SaveAndReimport();
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/yiyi_eyes.png");

            var d = new Dictionary<string, Material>
            {
                ["Yiyi_Blue"] = Toon("Yiyi_Blue", "#4da3ff", "#387bda", "#6eb3ff", 0.007f),
                ["Yiyi_Dark"] = Toon("Yiyi_Dark", "#17212b", "#101923", "#17212b", 0f),
                ["Yiyi_White"] = Toon("Yiyi_White", "#f3f7fb", "#c4ccea", "#f3f7fb", 0.0052f),
                ["Yiyi_Blush"] = Toon("Yiyi_Blush", "#ff9db5", "#ff9db5", "#ff9db5", 0f),
                ["Yiyi_PropPink"] = Toon("Yiyi_PropPink", "#ff9db5", "#e87f9f", "#ffb6c9", 0.006f),
                ["Yiyi_Red"] = Toon("Yiyi_Red", "#ff5a5f", "#da4552", "#ff7d81", 0.006f),
                ["Yiyi_Yellow"] = Toon("Yiyi_Yellow", "#ffcc4d", "#e8a93c", "#ffcc4d", 0.006f),
                ["Yiyi_Tear"] = Toon("Yiyi_Tear", "#cfe6ff", "#b4cbf0", "#eaf4ff", 0.004f),
                ["Yiyi_Eyes"] = Mat("Yiyi_Eyes", Shader.Find("Yiyi/Eyes"), m => m.mainTexture = atlas),
            };
            // 面罩的描边在 2D 里和底色同色；腮红、Hi 字不描边
            d["Yiyi_HiText"] = Toon("Yiyi_HiText", "#4da3ff", "#387bda", "#4da3ff", 0f);
            d["Yiyi_InkText"] = Toon("Yiyi_InkText", "#17212b", "#17212b", "#17212b", 0f);
            return d;
        }

        static GameObject BuildModel(Dictionary<string, Material> mats)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/yiyi.fbx");
            var root = new GameObject("Yiyi");
            var model = UnityEngine.Object.Instantiate(fbx);
            // FBX 导进来脸朝 -Z，套一层转 180 度，让 prefab 的正面是 Unity 习惯的 +Z
            model.name = "Fbx";
            var holder = new GameObject("Model");
            holder.transform.SetParent(root.transform, false);
            model.transform.SetParent(holder.transform, false);
            model.transform.localRotation = Quaternion.Euler(0, 180, 0) * model.transform.localRotation;
            var oldAnim = model.GetComponent<Animator>();
            if (oldAnim) UnityEngine.Object.DestroyImmediate(oldAnim);

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials
                    .Select(m => r.name == "Prop_HiText" ? mats["Yiyi_HiText"]
                        : r.name == "Prop_InputText" ? mats["Yiyi_InkText"]
                        : r.name == "Prop_Check" && m.name == "Yiyi_Blue" ? mats["Yiyi_HiText"] : mats[m.name])
                    .ToArray();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer s)
                {
                    s.updateWhenOffscreen = false;
                    var b = s.localBounds;
                    b.Expand(b.size.magnitude * 0.5f); // 弹跳时不被错误剔除
                    s.localBounds = b;
                }
            }
            return root;
        }

        // ---------------- 动画 ----------------
        sealed class Mood
        {
            public string name;
            public int expr;
            public bool blush;
            public string[] props = new string[0];
            public float length = 2f;
            public Func<float, float> y = t => 0.012f * Mathf.Sin(t * Mathf.PI * 2); // 浮动
            public Func<float, float> squash = t => 0.012f * Mathf.Sin(t * Mathf.PI * 2 + 1.2f);
            public Func<float, float> tilt = t => 0f; // 绕前后轴，度
            public Func<float, float> nod = t => 0f;  // 绕左右轴，度
            public Func<float, float> turn = t => 0f; // 绕竖直轴，度
            public Func<float, float> antenna = t => 5f * Mathf.Sin(t * Mathf.PI * 2 - 0.8f);
            public Func<float, int> exprAt;
            public Func<float, float> propScale = t => 1f + 0.07f * Mathf.Sin(t * Mathf.PI * 4);
            // 眼神（米）、尾巴摆角、两只手（角色空间里的偏移和绕前后轴的角度；null = 不显示手）
            public Func<float, Vector2> look = t => Vector2.zero;
            public Func<float, float> wag = t => 0f;
            public Func<float, Vector3> handL, handR;
            public Func<float, float> rollL = t => 0f, rollR = t => 0f;
        }

        static float Sin(float t, float cycles, float amp) => amp * Mathf.Sin(t * Mathf.PI * 2 * cycles);

        static float Hop(float t, float count, float h) => h * Mathf.Abs(Mathf.Sin(t * Mathf.PI * count));

        static List<Mood> Moods()
        {
            return new List<Mood>
            {
                // Idle 里自带两次眨眼，其中一次连眨
                new Mood { name = "Idle", expr = 0, length = 4f,
                    y = t => Sin(t, 2, 0.012f), squash = t => 0.012f * Mathf.Sin(t * Mathf.PI * 4 + 1.2f),
                    antenna = t => Sin(t, 2, 5f),
                    exprAt = t => (t > 0.42f && t < 0.455f) || (t > 0.86f && t < 0.89f) || (t > 0.92f && t < 0.95f) ? 2 : 0 },
                new Mood { name = "Hi", expr = 1, blush = true, props = new[] { "Prop_Hi" }, length = 1.6f,
                    tilt = t => Sin(t, 2, 9f), y = t => Hop(t, 2, 0.025f), antenna = t => Sin(t, 3, 14f) },
                new Mood { name = "Ok", expr = 1, props = new[] { "Prop_Check" }, length = 1.2f,
                    nod = t => 11f * Mathf.Max(0, Mathf.Sin(t * Mathf.PI * 4)), antenna = t => Sin(t, 2, 12f) },
                new Mood { name = "Huh", expr = 8, props = new[] { "Prop_Question" }, length = 2.4f,
                    tilt = t => 12f + Sin(t, 1, 2.5f), antenna = t => -8f + Sin(t, 2, 4f) },
                new Mood { name = "Translating", expr = 3, length = 1.2f,
                    exprAt = t => t < 0.25f ? 13 : t < 0.5f ? 14 : 3,
                    y = t => Sin(t, 1, 0.016f), turn = t => Sin(t, 1, 8f), antenna = t => Sin(t, 2, 9f) },
                new Mood { name = "Again", expr = 4, props = new[] { "Prop_NoSignal", "Prop_Sweat" }, length = 1.6f,
                    turn = t => t < 0.6f ? 14f * Mathf.Sin(t / 0.6f * Mathf.PI * 4) : 0f },
                new Mood { name = "Love", expr = 6, blush = true, props = new[] { "Prop_Hearts" }, length = 1.6f,
                    squash = t => Hop(t, 2, 0.05f) - 0.02f, tilt = t => Sin(t, 1, 5f),
                    propScale = t => 1f + Hop(t, 2, 0.16f) },
                new Mood { name = "Cry", expr = 11, props = new[] { "Prop_Tears" }, length = 1.6f,
                    y = t => 0f, squash = t => -0.035f + Sin(t, 6, 0.012f), nod = t => 7f,
                    antenna = t => 18f + Sin(t, 6, 2f), propScale = t => 1f },
                new Mood { name = "Angry", expr = 10, props = new[] { "Prop_Anger" }, length = 1f,
                    turn = t => Sin(t, 5, 3f), squash = t => -0.025f, antenna = t => Sin(t, 8, 7f),
                    propScale = t => 1f + Hop(t, 4, 0.2f) },
                new Mood { name = "Shock", expr = 9, props = new[] { "Prop_Bangs" }, length = 1.8f,
                    y = t => t < 0.25f ? 0.07f * Mathf.Sin(t / 0.25f * Mathf.PI) : 0f,
                    squash = t => t < 0.35f ? 0.1f * Mathf.Cos(t / 0.35f * Mathf.PI * 1.5f) * (1 - t / 0.35f) : 0f,
                    antenna = t => 24f * Mathf.Exp(-t * 4) * Mathf.Sin(t * 30f) },
                new Mood { name = "Awesome", expr = 7, blush = true, props = new[] { "Prop_Sparkles" }, length = 1.4f,
                    y = t => Hop(t, 2, 0.08f), squash = t => Hop(t, 2, 0.1f) - 0.06f, antenna = t => Sin(t, 4, 12f),
                    propScale = t => 1f + Sin(t, 3, 0.18f) },
                new Mood { name = "Sleep", expr = 5, props = new[] { "Prop_Moon", "Prop_Zzz" }, length = 4f,
                    y = t => 0f, squash = t => Sin(t, 1, 0.03f), tilt = t => 7f + Sin(t, 1, 1.5f),
                    antenna = t => 22f + Sin(t, 1, 3f), propScale = t => 1f + Sin(t, 1, 0.08f) },
                new Mood { name = "Wink", expr = 12, blush = true, length = 2f,
                    tilt = t => -8f + Sin(t, 1, 2f) },
                new Mood { name = "Recording", expr = 0, props = new[] { "Prop_RecDot" }, length = 2f,
                    exprAt = t => t > 0.7f && t < 0.76f ? 2 : 0, propScale = t => 1f + Sin(t, 2, 0.15f) },
                new Mood { name = "Talk", expr = 1, length = 1.2f,
                    exprAt = t => t < 0.6f ? 0 : 1,
                    squash = t => Sin(t, 4, 0.035f) * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2)),
                    nod = t => Sin(t, 2, 4f), antenna = t => Sin(t, 4, 8f) },

                // ---- 以下是 2D 之外扩出来的动作（Peek 对应第 13 张「在吗？」）----
                new Mood { name = "Peek", expr = 0, props = new[] { "Prop_InputBox" }, length = 3f, propScale = t => 1f,
                    y = t => -0.16f + 0.15f * Mathf.SmoothStep(0, 1, Mathf.Min(t / 0.25f, (1 - t) / 0.15f)),
                    squash = t => 0f, look = t => new Vector2(t > 0.35f && t < 0.55f ? -0.012f : t > 0.6f && t < 0.8f ? 0.012f : 0, 0.004f) },
                new Mood { name = "Wave", expr = 1, blush = true, length = 1.6f,
                    tilt = t => Sin(t, 1, 5f), wag = t => Sin(t, 2, 6f),
                    handL = t => new Vector3(0, Sin(t, 2, 0.006f), 0),
                    handR = t => new Vector3(0.02f + Sin(t, 2, 0.035f), 0.2f, 0), rollR = t => Sin(t, 2, 28f) },
                new Mood { name = "Cheer", expr = 7, blush = true, props = new[] { "Prop_Sparkles" }, length = 1.2f,
                    y = t => Hop(t, 2, 0.09f), squash = t => Hop(t, 2, 0.1f) - 0.06f, antenna = t => Sin(t, 4, 14f),
                    handL = t => new Vector3(-0.02f, 0.17f + Hop(t, 2, 0.08f), 0), rollL = t => 30f,
                    handR = t => new Vector3(0.02f, 0.17f + Hop(t, 2, 0.08f), 0), rollR = t => -30f },
                new Mood { name = "Clap", expr = 1, blush = true, length = 1f,
                    squash = t => Hop(t, 4, 0.03f) - 0.015f,
                    handL = t => new Vector3(0.235f - Hop(t, 3, 0.07f), -0.03f, 0.15f), rollL = t => -20f,
                    handR = t => new Vector3(-0.235f + Hop(t, 3, 0.07f), -0.03f, 0.15f), rollR = t => 20f },
                new Mood { name = "Dance", expr = 1, blush = true, length = 2f,
                    tilt = t => Sin(t, 2, 14f), turn = t => Sin(t, 1, 22f), y = t => Hop(t, 4, 0.045f),
                    squash = t => Hop(t, 4, 0.07f) - 0.045f, antenna = t => Sin(t, 4, 18f), wag = t => Sin(t, 4, 7f),
                    handL = t => new Vector3(-0.01f, 0.06f + Sin(t, 2, 0.09f), 0),
                    handR = t => new Vector3(0.01f, 0.06f - Sin(t, 2, 0.09f), 0) },
                new Mood { name = "Spin", expr = 1, length = 1.4f,
                    turn = t => 360f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.7f)),
                    y = t => t < 0.7f ? 0.08f * Mathf.Sin(t / 0.7f * Mathf.PI) : 0f, antenna = t => Sin(t, 3, 20f) },
                new Mood { name = "Dizzy", expr = 18, length = 2f,
                    tilt = t => Sin(t, 1, 12f), nod = t => 9f * Mathf.Cos(t * Mathf.PI * 2),
                    antenna = t => Sin(t, 2, 25f), look = t => new Vector2(Sin(t, 2, 0.004f), 0) },
                new Mood { name = "Shy", expr = 20, blush = true, length = 2f,
                    nod = t => 8f, turn = t => 12f + Sin(t, 1, 5f), squash = t => -0.02f + Sin(t, 2, 0.01f),
                    handL = t => new Vector3(0.17f, -0.06f + Sin(t, 4, 0.006f), 0.12f), rollL = t => -35f,
                    handR = t => new Vector3(-0.17f, -0.06f - Sin(t, 4, 0.006f), 0.12f), rollR = t => 35f },
                new Mood { name = "Sad", expr = 16, length = 3f, y = t => 0f,
                    nod = t => 10f, squash = t => -0.03f + Sin(t, 1, 0.012f), antenna = t => 38f + Sin(t, 1, 3f),
                    look = t => new Vector2(0, -0.006f) },
                new Mood { name = "Smug", expr = 17, length = 2.4f,
                    nod = t => -7f, tilt = t => -6f, turn = t => Sin(t, 1, 10f),
                    look = t => new Vector2(0.01f, 0) },
                new Mood { name = "Listening", expr = 27, length = 0.9f,
                    exprAt = t => t < 0.333f ? 27 : t < 0.666f ? 28 : 29,
                    tilt = t => 9f, antenna = t => Sin(t, 2, 7f), squash = t => Sin(t, 1, 0.01f) },
                new Mood { name = "Loading", expr = 25, length = 0.8f,
                    exprAt = t => t < 0.5f ? 25 : 30, antenna = t => Sin(t, 1, 12f) },
                new Mood { name = "Jump", expr = 1, blush = true, length = 1.2f,
                    y = t => t > 0.2f && t < 0.75f ? 0.2f * Mathf.Sin((t - 0.2f) / 0.55f * Mathf.PI) : 0f,
                    squash = t => t < 0.2f ? -0.14f * Mathf.Sin(t / 0.2f * Mathf.PI) : t < 0.75f
                        ? 0.1f * Mathf.Sin((t - 0.2f) / 0.55f * Mathf.PI)
                        : -0.12f * Mathf.Sin((t - 0.75f) / 0.25f * Mathf.PI * 2) * (1 - (t - 0.75f) / 0.25f),
                    antenna = t => Sin(t, 2, 20f), wag = t => Sin(t, 3, 7f) },
                new Mood { name = "LookAround", expr = 0, length = 5f,
                    exprAt = t => (t > 0.46f && t < 0.49f) || (t > 0.94f && t < 0.97f) ? 2 : 0,
                    look = t => new Vector2(0.014f * Mathf.Clamp(2.2f * Mathf.Sin(t * Mathf.PI * 2), -1, 1), 0.003f),
                    turn = t => 18f * Mathf.Sin(t * Mathf.PI * 2 - 0.35f) },
                new Mood { name = "Translated", expr = 31, length = 1.6f,
                    nod = t => 7f * Mathf.Max(0, Mathf.Sin(t * Mathf.PI * 4)), antenna = t => Sin(t, 2, 10f) },
            };
        }

        static AnimationCurve Sample(float length, Func<float, float> f, bool step = false)
        {
            var n = Mathf.RoundToInt(length * 30);
            var keys = new Keyframe[n + 1];
            for (var i = 0; i <= n; i++) keys[i] = new Keyframe(i / 30f, f(i == n ? 0f : (float)i / n));
            var c = new AnimationCurve(keys);
            for (var i = 0; i <= n; i++)
            {
                var mode = step ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.ClampedAuto;
                AnimationUtility.SetKeyLeftTangentMode(c, i, mode);
                AnimationUtility.SetKeyRightTangentMode(c, i, mode);
            }
            return c;
        }

        static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

        static void Curve(AnimationClip clip, string path, Type type, string prop, AnimationCurve c) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), c);

        static void Vec(AnimationClip clip, string path, string prop, float len, Func<float, Vector3> f)
        {
            Curve(clip, path, typeof(Transform), prop + ".x", Sample(len, t => f(t).x));
            Curve(clip, path, typeof(Transform), prop + ".y", Sample(len, t => f(t).y));
            Curve(clip, path, typeof(Transform), prop + ".z", Sample(len, t => f(t).z));
        }

        /// <summary>骨骼局部轴由导出器决定，所以按“角色空间的轴”换算成局部旋转。</summary>
        static void Rotate(AnimationClip clip, Transform root, Transform bone, float len, Func<float, Quaternion> world)
        {
            var path = AnimationUtility.CalculateTransformPath(bone, root);
            var parent = Quaternion.Inverse(root.rotation) * bone.parent.rotation;
            var rest = bone.localRotation;
            Quaternion Q(float t) => Quaternion.Inverse(parent) * world(t) * parent * rest;
            Curve(clip, path, typeof(Transform), "m_LocalRotation.x", Sample(len, t => Q(t).x));
            Curve(clip, path, typeof(Transform), "m_LocalRotation.y", Sample(len, t => Q(t).y));
            Curve(clip, path, typeof(Transform), "m_LocalRotation.z", Sample(len, t => Q(t).z));
            Curve(clip, path, typeof(Transform), "m_LocalRotation.w", Sample(len, t => Q(t).w));
        }

        static AnimationClip BuildClip(Mood m, GameObject root)
        {
            var path = $"{Root}/Animations/Yiyi_{m.name}.anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { frameRate = 30 };
            var tr = root.transform;
            var len = m.length;

            // 整体：弹跳、挤压拉伸（脚尖为支点，保体积）、歪头/点头/摇头
            var model = Find(tr, "Model");
            var baseScale = model.localScale;
            var baseRot = model.localRotation;
            Vec(clip, "Model", "m_LocalPosition", len, t => new Vector3(0, m.y(t), 0));
            Vec(clip, "Model", "m_LocalScale", len, t =>
            {
                var s = m.squash(t);
                return Vector3.Scale(baseScale, new Vector3(1 - s * 0.5f, 1 + s, 1 - s * 0.5f));
            });
            var pivot = new Vector3(0, 0.22f, 0);
            Quaternion Body(float t) => Quaternion.Euler(m.nod(t), m.turn(t), m.tilt(t));
            var head = Find(tr, "Body");
            Rotate(clip, tr, head, len, Body);
            Rotate(clip, tr, Find(tr, "Antenna1"), len, t => Quaternion.Euler(0, 0, m.antenna(t) * 0.5f));
            Rotate(clip, tr, Find(tr, "Antenna2"), len, t => Quaternion.Euler(0, 0, m.antenna(t)));

            Rotate(clip, tr, Find(tr, "Tail"), len, t => Quaternion.Euler(0, 0, m.wag(t)));
            foreach (var (bone, mesh, pos, roll) in new[]
                     { ("HandL", "Hand_L", m.handL, m.rollL), ("HandR", "Hand_R", m.handR, m.rollR) })
            {
                // handL/handR 以观众看到的左右为准
                var b = Find(tr, bone);
                var rest = b.localPosition;
                Vec(clip, AnimationUtility.CalculateTransformPath(b, tr), "m_LocalPosition", len, t =>
                {
                    if (pos == null) return rest;
                    var d = pos(t); // x 向观众右、y 向上、z 向前
                    return rest + b.parent.InverseTransformVector(new Vector3(-d.x, d.y, d.z));
                });
                Rotate(clip, tr, b, len, t => Quaternion.Euler(0, 0, pos == null ? 0 : roll(t)));
                var hand = Find(tr, mesh);
                Curve(clip, AnimationUtility.CalculateTransformPath(hand, tr), typeof(GameObject), "m_IsActive",
                    Sample(len, t => pos != null ? 1 : 0, true));
            }

            // 表情和腮红
            var eyes = Find(tr, "Yiyi_Eyes");
            var eyesType = eyes.GetComponent<Renderer>().GetType();
            Curve(clip, AnimationUtility.CalculateTransformPath(eyes, tr), eyesType, "material._Expression",
                Sample(len, t => m.exprAt != null ? m.exprAt(t) : m.expr, true));
            var eyePath = AnimationUtility.CalculateTransformPath(eyes, tr);
            Curve(clip, eyePath, eyesType, "material._Look.x", Sample(len, t => m.look(t).x));
            Curve(clip, eyePath, eyesType, "material._Look.y", Sample(len, t => m.look(t).y));
            Curve(clip, eyePath, eyesType, "material._Look.z", Sample(len, t => 0f));
            Curve(clip, eyePath, eyesType, "material._Look.w", Sample(len, t => 0f));
            var blush = Find(tr, "Yiyi_Blush");
            Curve(clip, AnimationUtility.CalculateTransformPath(blush, tr), typeof(GameObject), "m_IsActive",
                Sample(len, t => m.blush ? 1 : 0, true));

            // 道具：每个状态都写全部开关，切换时才会复位
            foreach (var name in Props)
            {
                var p = Find(tr, name);
                var pp = AnimationUtility.CalculateTransformPath(p, tr);
                var on = m.props.Contains(name);
                Curve(clip, pp, typeof(GameObject), "m_IsActive", Sample(len, t => on ? 1 : 0, true));
                if (name == "Prop_Tears" || name == "Prop_NoSignal" || name == "Prop_InputBox") continue;
                var s = p.localScale;
                Vec(clip, pp, "m_LocalScale", len, t => on ? s * m.propScale(t) : s);
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            clip.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static AnimatorController BuildController(List<Mood> moods, List<AnimationClip> clips)
        {
            var path = $"{Root}/Animations/Yiyi.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Mood", AnimatorControllerParameterType.Int);
            var sm = ac.layers[0].stateMachine;
            for (var i = 0; i < moods.Count; i++)
            {
                var st = sm.AddState(moods[i].name);
                st.motion = clips[i];
                st.writeDefaultValues = true;
                if (i == 0) sm.defaultState = st;
                var tr = sm.AddAnyStateTransition(st);
                tr.AddCondition(AnimatorConditionMode.Equals, i, "Mood");
                tr.hasExitTime = false;
                tr.duration = 0.12f;
                tr.canTransitionToSelf = false;
            }
            return ac;
        }

        // ---------------- 组装 ----------------
        [MenuItem("Yiyi/Rebuild Prefab")]
        public static void Build()
        {
            foreach (var dir in new[] { "Materials", "Animations", "Prefabs", "Scenes" })
                Directory.CreateDirectory($"{Root}/{dir}");
            PlayerSettings.colorSpace = ColorSpace.Linear; // VRChat 同款；Gamma 工程颜色也正确
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset($"{Root}/Models/yiyi.fbx", ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var mats = BuildMaterials();
            var root = BuildModel(mats);
            var moods = Moods();
            var clips = moods.Select(m => BuildClip(m, root)).ToList();

            // 默认姿态 = Idle 第一帧：道具和腮红关掉
            foreach (var name in Props) Find(root.transform, name).gameObject.SetActive(false);
            Find(root.transform, "Yiyi_Blush").gameObject.SetActive(false);
            Find(root.transform, "Hand_L").gameObject.SetActive(false);
            Find(root.transform, "Hand_R").gameObject.SetActive(false);

            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = BuildController(moods, clips);
            root.AddComponent<Lcsay.Yiyi.Yiyi>();
            var gaze = root.AddComponent<Lcsay.Yiyi.YiyiGaze>();
            gaze.eyes = Find(root.transform, "Yiyi_Eyes").GetComponent<Renderer>();
            gaze.head = Find(root.transform, "Head");
            var spring = root.AddComponent<Lcsay.Yiyi.YiyiSpring>();
            spring.bone = Find(root.transform, "Antenna1");
            spring.tip = Find(root.transform, "Antenna2");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/Yiyi.prefab");
            UnityEngine.Object.DestroyImmediate(root);

            var cam = Camera.main;
            cam.transform.position = new Vector3(0, 0.3f, 1.5f);
            cam.transform.rotation = Quaternion.Euler(0, 180, 0);
            cam.fieldOfView = 30;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#e9eef3");
            var demo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            new GameObject("Demo Buttons").AddComponent<Lcsay.Yiyi.YiyiDemo>().yiyi =
                demo.GetComponent<Lcsay.Yiyi.Yiyi>();
            EditorSceneManager.SaveScene(scene, $"{Root}/Scenes/YiyiDemo.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("YIYI: build ok");
        }

        // ---------------- 命令行：验证 + 打包 ----------------
        public static void BuildAll()
        {
            Build();
            Report();
            SelfTest();
            Shots();
            Frames();
            AssetDatabase.ExportPackage(Root, "../Yiyi.unitypackage", ExportPackageOptions.Recurse);
            Debug.Log("YIYI: package ok");
        }

        static void Report()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Yiyi.prefab"));
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                Debug.Log($"YIYI node {AnimationUtility.CalculateTransformPath(t, go.transform)} pos={t.position:F3} " +
                          $"euler={t.eulerAngles:F1} scale={t.lossyScale:F3} " +
                          (t.GetComponent<Renderer>() ? $"bounds={t.GetComponent<Renderer>().bounds}" : ""));
            foreach (var s in new[] { "Yiyi/Toon", "Yiyi/Eyes" })
                Debug.Log($"YIYI shader {s} errors={ShaderUtil.ShaderHasError(Shader.Find(s))}");
            UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>曲线全部能绑上、Mood 参数确实能切到对应状态。</summary>
        static void SelfTest()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Yiyi.prefab"));
            var animator = go.GetComponent<Animator>();
            var moods = Moods();
            var missing = 0;
            var wrong = 0;
            foreach (var m in moods)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Root}/Animations/Yiyi_{m.name}.anim");
                foreach (var b in AnimationUtility.GetCurveBindings(clip))
                    if (AnimationUtility.GetAnimatedObject(go, b) == null)
                    {
                        missing++;
                        Debug.Log($"YIYI missing {m.name}: {b.path} {b.propertyName}");
                    }
            }
            animator.Rebind();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (var i = moods.Count - 1; i >= 0; i--)
            {
                animator.SetInteger("Mood", i);
                for (var k = 0; k < 5; k++) animator.Update(0.1f);
                if (!animator.GetCurrentAnimatorStateInfo(0).IsName(moods[i].name)) wrong++;
            }
            var names = Enum.GetNames(typeof(YiyiMood));
            if (!names.SequenceEqual(moods.Select(m => m.name))) Debug.Log("YIYI selftest enum mismatch");
            Debug.Log($"YIYI selftest moods={moods.Count} missingBindings={missing} wrongStates={wrong}");
            UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>几个动作逐帧渲出来（给外部拼动图用）。</summary>
        static void Frames()
        {
            const int size = 300, count = 24;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Yiyi.prefab");
            var names = new[] { "Idle", "Wave", "Dance", "Jump", "Spin", "Clap", "Love", "Peek",
                                "Listening", "Shy", "Sleep", "Cheer" };
            var cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = 0.5f;
            cam.transform.position = new Vector3(0, 0.33f, 3f);
            cam.transform.rotation = Quaternion.Euler(0, 180, 0);
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 8 };
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Directory.CreateDirectory("../frames");
            foreach (var name in names)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Root}/Animations/Yiyi_{name}.anim");
                for (var f = 0; f < count; f++)
                {
                    // 批处理里帧号不走，同一实例的蒙皮不会重算，所以每帧新建
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(go, clip, clip.length * f / count);
                    AnimationMode.EndSampling();
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    AnimationMode.StopAnimationMode();
                    File.WriteAllBytes($"../frames/{name}_{f:00}.png", tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        /// <summary>每个状态在中段采样渲一张，拼成总览，核对和 2D 是否一致。</summary>
        static void Shots()
        {
            const int size = 360, cols = 8;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Yiyi.prefab");
            var moods = Moods();
            var views = moods.Select(m => (m.name, yaw: 0f)).ToList();
            views.AddRange(new[] { ("Wave", 35f), ("Idle", 90f), ("Idle", 180f) });
            var rows = (views.Count + cols - 1) / cols;
            var sheet = new Texture2D(size * cols, size * rows, TextureFormat.RGBA32, false);
            var cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = 0.47f;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 8 };
            foreach (var old in UnityEngine.Object.FindObjectsOfType<Lcsay.Yiyi.Yiyi>())
                old.gameObject.SetActive(false);
            for (var i = 0; i < views.Count; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Root}/Animations/Yiyi_{views[i].name}.anim");
                AnimationMode.StartAnimationMode();
                AnimationMode.BeginSampling();
                var at = views[i].name == "Peek" ? 0.45f : views[i].name == "Jump" ? 0.47f : views[i].name == "Spin" ? 0.04f : 0.13f;
                AnimationMode.SampleAnimationClip(go, clip, clip.length * at);
                AnimationMode.EndSampling();
                var yaw = Quaternion.Euler(0, views[i].yaw, 0);
                cam.transform.position = yaw * new Vector3(0, 0.30f, 3f);
                cam.transform.rotation = yaw * Quaternion.Euler(0, 180, 0);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, size, size), (i % cols) * size, (rows - 1 - i / cols) * size);
                RenderTexture.active = null;
                cam.targetTexture = null;
                AnimationMode.StopAnimationMode();
                UnityEngine.Object.DestroyImmediate(go);
            }
            sheet.Apply();
            File.WriteAllBytes("../unity_check.png", sheet.EncodeToPNG());
        }
    }
}
