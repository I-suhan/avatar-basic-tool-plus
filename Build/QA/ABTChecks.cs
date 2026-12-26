// SPDX-License-Identifier: LicenseRef-MITNC-1.0
// Put in Assets/Editor in a clean verification project. Does not save or modify assets.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using Menu = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu;

public static class ABTChecks
{
    const string Folder = "Assets/ABT v3.0/00 快速安装/";
    const string Pose = "CC2/Locomotion/Pose";
    const string Pen = "ABT/Pen/Pen_Active";
    static readonly string[] Modules = {
        Pose, "ABT/Cl/Player", "ABT/Atlas/Active", "ABT/Station/Active",
        "ABT/Light/Point", "ABT/Colider/Active", Pen, "ABT/Map/MapPin_R"
    };

    public static void Run()
    {
        int checkedCount = 0;
        foreach (var pack in new[] { "全包", "工具包", "姿势包" })
        {
            string dir = Folder + pack;
            if (!AssetDatabase.IsValidFolder(dir)) continue;
            if (pack == "姿势包")
            {
                new Audit(dir + "/ABT_Pose.prefab").Check(pack, null);
                checkedCount++;
            }
            else foreach (var hand in new[] { "左手", "右手" })
            {
                new Audit(dir + "/" + hand + "/ABT.prefab").Check(pack, hand == "左手");
                checkedCount++;
            }
        }
        if (checkedCount == 0) throw new InvalidOperationException("[ABT QA] 未找到快速安装包 " + Folder);
        Debug.Log("[ABT QA] PASS prefabs=" + checkedCount);
    }

    public static void CheckCustom(string path)
    {
        new Audit(path.Replace('\\', '/')).Check("自选", null);
    }

    sealed class Audit
    {
        readonly string path;
        readonly HashSet<string> parameters = new HashSet<string>();
        readonly HashSet<string> used = new HashSet<string>();
        readonly HashSet<Menu> menus = new HashSet<Menu>();
        readonly HashSet<Menu> visiting = new HashSet<Menu>();
        readonly HashSet<Texture2D> icons = new HashSet<Texture2D>();
        readonly HashSet<AnimatorStateMachine> machines = new HashSet<AnimatorStateMachine>();
        readonly HashSet<AnimationClip> clips = new HashSet<AnimationClip>();
        readonly List<string> gestures = new List<string>();
        int controls, layers, states, bits;
        public Audit(string path) { this.path = path; }

        void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[ABT QA] " + path + " | " + message);
        }

        void Bind(string name, string control)
        {
            Require(!string.IsNullOrWhiteSpace(name) && parameters.Contains(name),
                    "菜单参数缺失 " + control + " -> " + name);
            used.Add(name);
        }

        void Visit(Menu menu)
        {
            Require(menu != null, "菜单资源丢失");
            Require(!visiting.Contains(menu), "菜单循环 " + menu.name);
            if (!menus.Add(menu)) return;
            visiting.Add(menu);
            Require(menu.controls != null && menu.controls.Count >= 1 && menu.controls.Count <= 8,
                    "菜单项数异常 " + menu.name);
            foreach (var c in menu.controls)
            {
                Require(c != null && !string.IsNullOrWhiteSpace(c.name), "空菜单项 " + menu.name);
                string label = menu.name + "/" + c.name;
                Require(!c.name.Any(ch => ch >= '\u3040' && ch <= '\u30ff'), "菜单仍含日文假名 " + label);
                Require(c.icon != null && c.icon.width > 0 && c.icon.height > 0, "图标丢失 " + label);
                icons.Add(c.icon);
                controls++;
                string type = c.type.ToString();
                if (type == "Button" || type == "Toggle" || !string.IsNullOrEmpty(c.parameter?.name))
                    Bind(c.parameter?.name, label);
                if (type == "SubMenu")
                {
                    Require(c.subMenu != null, "子菜单丢失 " + label);
                    Visit(c.subMenu);
                }
                int expected = type == "RadialPuppet" ? 1 : type == "TwoAxisPuppet" ? 2 :
                               type == "FourAxisPuppet" ? 4 : 0;
                if (expected > 0)
                {
                    Require(c.subParameters != null && c.subParameters.Length >= expected, "轮盘参数不足 " + label);
                    for (int i = 0; i < expected; ++i) Bind(c.subParameters[i]?.name, label);
                }
            }
            visiting.Remove(menu);
        }

        void Inspect(AnimatorStateMachine sm, HashSet<string> names)
        {
            Require(sm != null, "状态机丢失");
            if (!machines.Add(sm)) return;
            Require(sm.defaultState != null, "缺省状态丢失 " + sm.name);
            var transitions = new List<AnimatorStateTransition>(sm.anyStateTransitions);
            foreach (var child in sm.states)
            {
                var state = child.state;
                Require(state != null && state.behaviours.All(b => b != null), "状态或行为脚本丢失 " + sm.name);
                states++;
                transitions.AddRange(state.transitions);
            }
            foreach (var t in transitions)
            {
                Require(t != null && (t.isExit || t.destinationState != null || t.destinationStateMachine != null),
                        "过渡目标丢失 " + sm.name);
                foreach (var cond in t.conditions)
                {
                    Require(names.Contains(cond.parameter), "过渡参数未声明 " + sm.name + "/" + cond.parameter);
                    if (cond.parameter == "GestureRight" || cond.parameter == "GestureLeft")
                        if (t.conditions.Any(c => c.parameter == Pen)) gestures.Add(cond.parameter);
                }
            }
            foreach (var child in sm.stateMachines) Inspect(child.stateMachine, names);
        }

        void CheckHand(GameObject root, AnimatorController gesture, bool? expected)
        {
            var bones = root.GetComponentsInChildren<ModularAvatarBoneProxy>(true);
            var wrist = bones.SingleOrDefault(b => b.name == "Pen_Setting");
            var index = bones.SingleOrDefault(b => b.name == "Finger_Setting");
            Require(wrist != null && index != null, "画笔骨骼代理缺失");
            bool left = expected ?? (wrist.boneReference == HumanBodyBones.LeftHand);
            Require(wrist.boneReference == (left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand) &&
                    index.boneReference == (left ? HumanBodyBones.LeftIndexDistal : HumanBodyBones.RightIndexDistal),
                    "画笔骨骼左右手不符");
            var mask = gesture.layers[0].avatarMask;
            Require(mask != null && mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers) == left &&
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers) != left, "手指遮罩左右不符");
            Require(gestures.Count(g => g == "GestureLeft") == 7 &&
                    gestures.Count(g => g == "GestureRight") == (left ? 0 : 7), "画笔手势转换异常");
            int contacts = 0;
            var panel = root.transform.Find("UI");
            Require(panel != null, "画笔面板丢失");
            foreach (var script in panel.GetComponentsInChildren<MonoBehaviour>(true))
            {
                using (var serialized = new SerializedObject(script))
                {
                    var tags = serialized.FindProperty("collisionTags");
                    if (tags == null || !tags.isArray) continue;
                    for (int i = 0; i < tags.arraySize; ++i)
                    {
                        var tag = tags.GetArrayElementAtIndex(i).stringValue;
                        if (tag != "FingerIndexL" && tag != "FingerIndexR") continue;
                        Require(tag == (left ? "FingerIndexR" : "FingerIndexL"), "调色板接触手不符");
                        contacts++;
                    }
                }
            }
            Require(contacts == 2, "调色板接触器缺失");
        }

        public void Check(string pack, bool? left)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(root != null && PrefabUtility.IsPartOfPrefabAsset(root), "预制件缺失或无法导入");
            if (pack != "姿势包") Require(root.name == "ABT", "根节点名称须为 ABT");
            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0,
                        "脚本丢失 " + AnimationUtility.CalculateTransformPath(t, root.transform));

            foreach (var group in root.GetComponentsInChildren<ModularAvatarParameters>(true))
            foreach (var p in group.parameters)
            {
                Require(!string.IsNullOrWhiteSpace(p.nameOrPrefix) && parameters.Add(p.nameOrPrefix),
                        "MA 参数空白或重复 " + p.nameOrPrefix);
                if (!p.localOnly && !p.isPrefix && p.syncType != ParameterSyncType.NotSynced)
                    bits += p.syncType == ParameterSyncType.Bool ? 1 : 8;
            }
            Require(parameters.Count > 0 && bits <= 256, "MA 参数缺失或同步预算超限 " + bits);
            var installers = root.GetComponentsInChildren<ModularAvatarMenuInstaller>(true);
            Require(installers.Length > 0, "MA Menu Installer 缺失");
            foreach (var installer in installers) Visit(installer.menuToAppend);
            Require(Modules.Any(used.Contains) || used.Contains("ABT/Teleport/Active") ||
                    used.Contains("ABT/Marker/Trail_Active"), "没有可用模块");
            if (pack != "自选")
            {
                foreach (var key in Modules)
                    Require(used.Contains(key) == (key == Pose ? pack != "工具包" : pack != "姿势包"),
                            "模块清单不符 " + key);
                int expected = pack == "全包" ? 102 : pack == "工具包" ? 77 : 25;
                Require(controls == expected && parameters.Count == (pack == "全包" ? 67 : pack == "工具包" ? 61 : 6),
                        $"安装包菜单项或参数数量异常 controls={controls} parameters={parameters.Count}");
                foreach (string dep in AssetDatabase.GetDependencies(path, true))
                    Require(!dep.StartsWith("Assets/", StringComparison.Ordinal) ||
                            dep.StartsWith("Assets/ABT v3.0/", StringComparison.Ordinal), "依赖原工程资源 " + dep);
            }

            var merges = root.GetComponentsInChildren<ModularAvatarMergeAnimator>(true);
            var slots = new List<string>();
            AnimatorController gesture = null;
            foreach (var merge in merges)
            {
                var controller = merge.animator as AnimatorController;
                Require(controller != null && controller.layers.Length > 0, "MA Merge Animator 控制器缺失");
                string slot = merge.layerType.ToString();
                slots.Add(slot);
                if (slot == "Gesture") gesture = controller;
                var names = new HashSet<string>(controller.parameters.Select(p => p.name));
                foreach (var layer in controller.layers)
                {
                    layers++;
                    Inspect(layer.stateMachine, names);
                }
                foreach (var clip in controller.animationClips)
                {
                    Require(clip != null, "动画引用丢失 " + controller.name);
                    clips.Add(clip);
                }
            }
            Require(slots.Contains("FX") && states > 0 && clips.Count > 0, "FX 或动画缺失");
            if (pack != "自选")
                Require(layers == (pack == "全包" ? 52 : pack == "工具包" ? 48 : 4),
                        "动画图层总数异常 " + layers);
            Require(slots.Contains("Base") == used.Contains(Pose), "姿势与 Base 控制器不一致");
            Require((gesture != null) == used.Contains(Pen), "画笔与 Gesture 控制器不一致");
            if (gesture != null) CheckHand(root, gesture, left);
            if (used.Contains("ABT/Light/Point"))
            {
                var lights = root.GetComponentsInChildren<Light>(true);
                Require(lights.Any(l => l.type == LightType.Point) && lights.Any(l => l.type == LightType.Spot),
                        "光源缺失");
            }
            if (used.Contains("ABT/Atlas/Active"))
            {
                var terrain = root.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.name == "Terrain");
                Require(terrain != null && terrain.orthographic && terrain.targetTexture != null, "小地图相机异常");
            }
            Debug.Log($"[ABT QA] OK {path} objects={transforms.Length} modules={Modules.Count(used.Contains)} " +
                      $"menus={menus.Count} controls={controls} icons={icons.Count} parameters={parameters.Count} " +
                      $"syncBits={bits} controllers={slots.Count} layers={layers} states={states} clips={clips.Count}");
        }
    }
}
