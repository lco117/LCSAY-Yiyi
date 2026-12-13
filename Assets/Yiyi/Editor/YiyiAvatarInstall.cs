using System.IO;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Constraint.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace Lcsay.Yiyi.EditorTools
{
    /// <summary>
    /// 把译译装到场景里的模型上：飘在身旁、延迟跟随、浮动、头顶气泡、摸头反应、菜单。
    /// 可重跑：模型下原有的 Yiyi 节点会被替换。
    /// </summary>
    public static class YiyiAvatarInstall
    {
        const string Root = "Assets/Yiyi";
        const string Out = Root + "/VRC";
        const string PetPath = "World/Follow/Float/Pet";
        const float Scale = 0.55f;
        const float FollowWeight = 0.04f;
        static readonly Vector3 AnchorPos = new Vector3(0.45f, 0.78f, 0.05f);

        // LCSAY_State 1..6 → 译译的动作（Mood 名）；顺序同气泡图集的行
        static readonly string[] StateMoods = { "Listening", "Translating", "Translated", "Talk", "Wink", "Again" };
        // LCSAY「译译」页里手点的动作：100 + 序号。顺序和 LCSAY 的 avatar_state.ACTS 一致，只能往后加
        const int ActBase = 100;
        static readonly string[] Acts = { "Idle", "Hi", "Ok", "Huh", "Translating", "Again", "Love", "Cry", "Angry", "Shock",
            "Awesome", "Sleep", "Wink", "Recording", "Talk", "Peek", "Wave", "Cheer", "Clap", "Dance",
            "Spin", "Dizzy", "Shy", "Sad", "Smug", "Listening", "Loading", "Jump", "LookAround", "Translated" };

        [MenuItem("Yiyi/装到选中的模型 (Install on selected avatar)")]
        public static void InstallSelected()
        {
            var avatars = Selection.gameObjects
                .Select(g => g.GetComponentInParent<VRCAvatarDescriptor>(true))
                .Where(d => d != null).Select(d => d.gameObject).Distinct().ToArray();
            // 没选中：场景里只有一个启用着的模型就装它
            if (avatars.Length == 0)
            {
                var all = Object.FindObjectsOfType<VRCAvatarDescriptor>();
                if (all.Length == 1) avatars = new[] { all[0].gameObject };
            }
            if (avatars.Length == 0)
            {
                EditorUtility.DisplayDialog("Yiyi",
                    "先在层级窗口里选中要装的模型。\nSelect your avatar in the Hierarchy first.", "OK");
                return;
            }
            Directory.CreateDirectory(Out);
            AssetDatabase.Refresh();

            var mood = BuildMoodController();
            var system = BuildSystemController();
            var bubble = BuildBubbleAssets(out var quad);
            foreach (var avatar in avatars)
            {
                Install(avatar.transform, mood, system, bubble, quad);
                EditorSceneManager.MarkSceneDirty(avatar.scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Yiyi] 装好了 {avatars.Length} 个模型，记得保存场景 / installed, remember to save the scene");
        }

        static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Install(Transform avatar, AnimatorController mood, AnimatorController system, Material bubbleMat, Mesh quad)
        {
            var old = avatar.Find("Yiyi");
            if (old) Object.DestroyImmediate(old.gameObject);

            var root = Child(avatar, "Yiyi");
            var anchor = Child(root.transform, "Anchor").transform;
            anchor.localPosition = AnchorPos;
            anchor.localRotation = Quaternion.Euler(0, -12, 0);

            var world = Child(root.transform, "World");
            world.AddComponent<ModularAvatarWorldFixedObject>();
            var follow = Child(world.transform, "Follow").transform;
            follow.SetPositionAndRotation(anchor.position, anchor.rotation);
            var floating = Child(follow, "Float").transform;

            // 自己和锚点两个来源按权重混合，每帧只往锚点挪一小步，就有了延迟跟随
            var constraint = follow.gameObject.AddComponent<VRCParentConstraint>();
            constraint.Sources.Add(new VRCConstraintSource(follow, 1f));
            constraint.Sources.Add(new VRCConstraintSource(anchor, FollowWeight));
            constraint.IsActive = true;
            constraint.Locked = true;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Yiyi.prefab");
            var pet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, floating);
            pet.name = "Pet";
            pet.transform.localPosition = Vector3.zero;
            pet.transform.localScale = Vector3.one * Scale;
            // 这些脚本和 Animator 进不了 VRChat，动画改由模型的 FX 层驱动
            foreach (var script in pet.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(script);
            Object.DestroyImmediate(pet.GetComponent<Animator>());

            var antenna = pet.GetComponentsInChildren<Transform>(true).First(t => t.name == "Antenna1");
            var bone = antenna.gameObject.AddComponent<VRCPhysBone>();
            bone.pull = 0.2f;
            bone.spring = 0.45f;
            bone.immobile = 0f;
            bone.isAnimated = true;
            bone.allowGrabbing = VRCPhysBoneBase.AdvancedBool.False;

            var pat = Child(pet.transform, "PatZone");
            pat.transform.localPosition = new Vector3(0, 0.36f, 0);
            var contact = pat.AddComponent<VRCContactReceiver>();
            contact.shapeType = ContactBase.ShapeType.Sphere;
            contact.radius = 0.2f;
            contact.collisionTags.AddRange(new[] { "Hand", "Finger" });
            contact.allowSelf = true;
            contact.allowOthers = true;
            contact.localOnly = false;
            contact.receiverType = ContactReceiver.ReceiverType.Constant;
            contact.parameter = "Yiyi_Pat";

            var bubble = Child(pet.transform, "Bubble");
            bubble.transform.localPosition = new Vector3(0, 0.75f, 0);
            bubble.transform.localScale = new Vector3(0.64f, 0.16f, 1f);
            bubble.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = bubble.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = bubbleMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            bubble.SetActive(false);

            // 默认隐藏：别人关掉动画时看到的就是默认状态
            pet.SetActive(false);

            Merge(root, system, 0);
            Merge(pet, mood, 1);

            var parameters = root.AddComponent<ModularAvatarParameters>();
            parameters.parameters.Add(Param("Yiyi_Show", ParameterSyncType.Bool, true));
            parameters.parameters.Add(Param("Yiyi_Stay", ParameterSyncType.Bool, false));
            parameters.parameters.Add(Param("LCSAY_State", ParameterSyncType.Int, false));

            var menu = Child(root.transform, "Menu");
            menu.AddComponent<ModularAvatarMenuInstaller>();
            MenuItemOf(menu, "译译", 103, "", true);
            MenuItemOf(Child(menu.transform, "Show"), "显示", 102, "Yiyi_Show", false);
            MenuItemOf(Child(menu.transform, "Stay"), "停在原地", 102, "Yiyi_Stay", false);
        }

        static void Merge(GameObject go, AnimatorController controller, int priority)
        {
            var merge = go.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Relative;
            merge.matchAvatarWriteDefaults = false;
            merge.deleteAttachedAnimator = true;
            merge.layerPriority = priority;
        }

        static ParameterConfig Param(string name, ParameterSyncType type, bool saved) => new ParameterConfig
        {
            nameOrPrefix = name,
            remapTo = "",
            syncType = type,
            saved = saved,
            defaultValue = 0,
            hasExplicitDefaultValue = true
        };

        static void MenuItemOf(GameObject go, string label, int type, string parameter, bool fromChildren)
        {
            var item = go.AddComponent<ModularAvatarMenuItem>();
            var so = new SerializedObject(item);
            so.FindProperty("Control.name").stringValue = label;
            so.FindProperty("Control.type").intValue = type;
            so.FindProperty("Control.parameter.name").stringValue = parameter;
            so.FindProperty("Control.value").floatValue = 1;
            so.FindProperty("MenuSource").intValue = fromChildren ? 1 : 0;
            so.FindProperty("label").stringValue = label;
            var synced = so.FindProperty("isSynced");
            if (synced != null) synced.boolValue = true;
            var saved = so.FindProperty("isSaved");
            if (saved != null) saved.boolValue = parameter == "Yiyi_Show";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- 控制器 ----------------
        static AnimatorController NewController(string name)
        {
            var path = $"{Out}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        static AnimatorStateMachine Layer(AnimatorController ac, string name)
        {
            if (ac.layers.Length == 1 && ac.layers[0].stateMachine.states.Length == 0)
            {
                var layers = ac.layers;
                layers[0].name = name;
                layers[0].defaultWeight = 1;
                ac.layers = layers;
                return ac.layers[0].stateMachine;
            }
            ac.AddLayer(name);
            var all = ac.layers;
            all[all.Length - 1].defaultWeight = 1;
            ac.layers = all;
            return ac.layers[ac.layers.Length - 1].stateMachine;
        }

        static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion)
        {
            var state = sm.AddState(name);
            state.motion = motion;
            state.writeDefaultValues = false;
            return state;
        }

        static AnimatorStateTransition Any(AnimatorStateMachine sm, AnimatorState to, float duration)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.canTransitionToSelf = false;
            return t;
        }

        static AnimationClip Clip(string name, System.Action<AnimationClip> fill, bool loop = false)
        {
            var path = $"{Out}/{name}.anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { frameRate = 60 };
            fill(clip);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static void Set(AnimationClip clip, string path, System.Type type, string prop, float value) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop),
                AnimationCurve.Constant(0, 1f / 60f, value));

        static AnimatorController BuildMoodController()
        {
            var ac = NewController("YiyiMood");
            ac.AddParameter("LCSAY_State", AnimatorControllerParameterType.Int);
            ac.AddParameter("Yiyi_Pat", AnimatorControllerParameterType.Bool);
            ac.AddParameter("NadeNade_Head", AnimatorControllerParameterType.Float);
            var sm = Layer(ac, "Yiyi Mood");
            AnimationClip Mood(string n) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Root}/Animations/Yiyi_{n}.anim");

            var idle = State(sm, "Idle", Mood("Idle"));
            sm.defaultState = idle;

            // 优先级：摸译译 > 翻译器状态 > 摸主人的头 > 待机
            var love = Any(sm, State(sm, "Petted", Mood("Love")), 0.12f);
            love.AddCondition(AnimatorConditionMode.If, 0, "Yiyi_Pat");

            for (var i = 0; i < StateMoods.Length; i++)
            {
                var t = Any(sm, State(sm, "S" + (i + 1) + " " + StateMoods[i], Mood(StateMoods[i])), 0.12f);
                t.AddCondition(AnimatorConditionMode.Equals, i + 1, "LCSAY_State");
                t.AddCondition(AnimatorConditionMode.IfNot, 0, "Yiyi_Pat");
            }

            for (var i = 0; i < Acts.Length; i++)
            {
                var t = Any(sm, State(sm, "A" + i + " " + Acts[i], Mood(Acts[i])), 0.12f);
                t.AddCondition(AnimatorConditionMode.Equals, ActBase + i, "LCSAY_State");
                t.AddCondition(AnimatorConditionMode.IfNot, 0, "Yiyi_Pat");
            }

            var happy = Any(sm, State(sm, "OwnerPetted", Mood("Awesome")), 0.12f);
            happy.AddCondition(AnimatorConditionMode.Greater, 0.1f, "NadeNade_Head");
            happy.AddCondition(AnimatorConditionMode.Equals, 0, "LCSAY_State");
            happy.AddCondition(AnimatorConditionMode.IfNot, 0, "Yiyi_Pat");

            var back = Any(sm, idle, 0.2f);
            back.AddCondition(AnimatorConditionMode.Equals, 0, "LCSAY_State");
            back.AddCondition(AnimatorConditionMode.IfNot, 0, "Yiyi_Pat");
            back.AddCondition(AnimatorConditionMode.Less, 0.1f, "NadeNade_Head");
            return ac;
        }

        static AnimatorController BuildSystemController()
        {
            var ac = NewController("YiyiSystem");
            ac.AddParameter("Yiyi_Show", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Yiyi_Stay", AnimatorControllerParameterType.Bool);
            ac.AddParameter("LCSAY_State", AnimatorControllerParameterType.Int);

            void Toggle(string layer, string param, AnimationClip off, AnimationClip on)
            {
                var sm = Layer(ac, layer);
                var a = State(sm, "Off", off);
                var b = State(sm, "On", on);
                sm.defaultState = a;
                Any(sm, a, 0).AddCondition(AnimatorConditionMode.IfNot, 0, param);
                Any(sm, b, 0).AddCondition(AnimatorConditionMode.If, 0, param);
            }

            Toggle("Yiyi Show", "Yiyi_Show",
                Clip("Hide", c => Set(c, PetPath, typeof(GameObject), "m_IsActive", 0)),
                Clip("Show", c => Set(c, PetPath, typeof(GameObject), "m_IsActive", 1)));
            Toggle("Yiyi Stay", "Yiyi_Stay",
                Clip("Follow", c => Set(c, "World/Follow", typeof(VRCParentConstraint), "Sources.source1.Weight", FollowWeight)),
                Clip("Stay", c => Set(c, "World/Follow", typeof(VRCParentConstraint), "Sources.source1.Weight", 0)));

            var floatSm = Layer(ac, "Yiyi Float");
            floatSm.defaultState = State(floatSm, "Float", Clip("Float", c =>
            {
                var curve = new AnimationCurve();
                for (var i = 0; i <= 16; i++)
                    curve.AddKey(i / 16f * 3.2f, 0.035f * Mathf.Sin(i / 16f * Mathf.PI * 2));
                for (var i = 0; i <= 16; i++) curve.SmoothTangents(i, 0);
                AnimationUtility.SetEditorCurve(c,
                    EditorCurveBinding.FloatCurve("World/Follow/Float", typeof(Transform), "m_LocalPosition.y"), curve);
            }, true));

            var bubbleSm = Layer(ac, "Yiyi Bubble");
            const string bubblePath = PetPath + "/Bubble";
            var none = State(bubbleSm, "None", Clip("Bubble0", c => Set(c, bubblePath, typeof(GameObject), "m_IsActive", 0)));
            bubbleSm.defaultState = none;
            Any(bubbleSm, none, 0).AddCondition(AnimatorConditionMode.Equals, 0, "LCSAY_State");
            Any(bubbleSm, none, 0).AddCondition(AnimatorConditionMode.Greater, StateMoods.Length, "LCSAY_State");
            for (var i = 0; i < StateMoods.Length; i++)
            {
                var row = i;
                var s = State(bubbleSm, "Bubble" + (i + 1), Clip("Bubble" + (i + 1), c =>
                {
                    Set(c, bubblePath, typeof(GameObject), "m_IsActive", 1);
                    Set(c, bubblePath, typeof(MeshRenderer), "material._Row", row);
                }));
                Any(bubbleSm, s, 0).AddCondition(AnimatorConditionMode.Equals, i + 1, "LCSAY_State");
            }
            return ac;
        }

        static Material BuildBubbleAssets(out Mesh quad)
        {
            var texPath = $"{Root}/Textures/yiyi_bubbles.png";
            AssetDatabase.ImportAsset(texPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            var matPath = $"{Out}/Yiyi_Bubble.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(Shader.Find("Yiyi/Bubble"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            EditorUtility.SetDirty(mat);

            var meshPath = $"{Out}/Yiyi_Quad.asset";
            quad = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!quad)
            {
                quad = new Mesh
                {
                    vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
                    uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                AssetDatabase.CreateAsset(quad, meshPath);
            }
            return mat;
        }
    }
}
