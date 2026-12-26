// SPDX-License-Identifier: LicenseRef-MITNC-1.0
// 在独立验证工程的 Assets/Editor 下调用 -executeMethod ABTBuildSmoke.Run。
// 可选 -abtPrefab "Assets/.../ABT.prefab" 仅测试一个自选包。
// 只运行本地 NDMF 转换，不调用 SDK 的发布、上传、资源包构建或登录流程。
using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.platform;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Descriptor = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;
using Menu = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu;
using Object = UnityEngine.Object;
using Slot = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType;

public static class ABTBuildSmoke
{
    const string Robot = "Packages/com.vrchat.avatars/Samples/Dynamics/Robot Avatar/" +
                         "Tutorial_Robot_Avatar_Dynamics_Demo_v1.fbx";
    const string Root = "Assets/ABT v3.0/00 快速安装/";
    const string Prefix = "[ABT NDMF] ";

    static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(Prefix + reason);
    }

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        int option = Array.IndexOf(args, "-abtPrefab");
        var paths = new List<string>();
        if (option >= 0)
        {
            Require(option + 1 < args.Length, "-abtPrefab 需要 Unity 工程相对路径");
            paths.Add(args[option + 1].Replace('\\', '/'));
        }
        else
        {
            foreach (var pack in new[] { "全包", "工具包" })
                if (AssetDatabase.IsValidFolder(Root + pack))
                    foreach (var hand in new[] { "左手", "右手" })
                        paths.Add(Root + pack + "/" + hand + "/ABT.prefab");
            if (AssetDatabase.IsValidFolder(Root + "姿势包")) paths.Add(Root + "姿势包/ABT_Pose.prefab");
        }
        Require(paths.Count > 0, "未找到快速安装预制件");
        var failures = new List<Exception>();
        foreach (string path in paths)
        {
            try { CheckCustom(path); }
            catch (Exception ex)
            {
                Debug.LogError(Prefix + "FAIL " + path + "\n" + ex);
                failures.Add(ex);
            }
        }
        if (failures.Count > 0) throw new AggregateException(Prefix + "构建失败", failures);
        Debug.Log(Prefix + "PASS prefabs=" + paths.Count);
    }

    static Descriptor.CustomAnimLayer DefaultLayer(Slot slot)
    {
        return new Descriptor.CustomAnimLayer { type = slot, isDefault = true };
    }

    static Descriptor MakeRobot()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Robot);
        Require(source != null, "缺少 SDK 示例模型 " + Robot);
        var robot = Object.Instantiate(source);
        robot.name = "ABT_Smoke_Robot";
        robot.SetActive(true);
        var animator = robot.GetComponent<Animator>();
        Require(animator != null && animator.avatar != null && animator.avatar.isValid && animator.isHuman,
                "示例 FBX 未导入为有效 Humanoid");
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Require(head != null, "示例骨架缺少头部");
        var descriptor = robot.AddComponent<Descriptor>();
        descriptor.ViewPosition = robot.transform.InverseTransformPoint(head.position) + new Vector3(0, .08f, .07f);
        descriptor.customizeAnimationLayers = true;
        descriptor.baseAnimationLayers = new[] { Slot.Base, Slot.Additive, Slot.Gesture, Slot.Action, Slot.FX }
            .Select(DefaultLayer).ToArray();
        descriptor.specialAnimationLayers = new[] { Slot.Sitting, Slot.TPose, Slot.IKPose }
            .Select(DefaultLayer).ToArray();
        descriptor.customExpressions = false;
        return descriptor;
    }

    // 以控件的名称、类型、主参数和轮盘轴匹配，允许 MA 复制菜单资源以及 SDK 添加默认入口。
    static bool Same(Menu.Control a, Menu.Control b)
    {
        return b != null && a.name == b.name && a.type == b.type &&
               (a.parameter?.name ?? "") == (b.parameter?.name ?? "") &&
               Mathf.Approximately(a.value, b.value) &&
               (a.subParameters?.Select(x => x?.name) ?? Enumerable.Empty<string>())
               .SequenceEqual(b.subParameters?.Select(x => x?.name) ?? Enumerable.Empty<string>());
    }

    static int CheckMenu(Menu source, Menu merged, HashSet<Menu> stack)
    {
        Require(source != null && merged != null && stack.Add(source), "菜单丢失或存在循环");
        Require(merged.controls != null && merged.controls.Count > 0 && merged.controls.Count <= 8,
                "合并后的菜单项数量异常 " + merged.name);
        int count = 0;
        foreach (var c in source.controls)
        {
            var found = merged.controls.Where(x => Same(c, x)).ToArray();
            Require(found.Length == 1, "合并菜单控件缺失或重复 " + source.name + "/" + c.name);
            Require(found[0].icon != null, "合并后图标丢失 " + c.name);
            if (c.type == Menu.Control.ControlType.SubMenu)
                count += CheckMenu(c.subMenu, found[0].subMenu, stack);
            ++count;
        }
        stack.Remove(source);
        return count;
    }

    static int CheckParameters(GameObject source, Descriptor result)
    {
        var parameters = result.expressionParameters;
        Require(parameters != null && parameters.parameters != null, "未生成表情参数资产");
        int count = 0;
        foreach (var group in source.GetComponentsInChildren<ModularAvatarParameters>(true))
        foreach (var p in group.parameters)
        {
            if (p.isPrefix || p.syncType == ParameterSyncType.NotSynced) continue;
            string key = string.IsNullOrEmpty(p.remapTo) ? p.nameOrPrefix : p.remapTo;
            var matches = parameters.parameters.Where(x => x != null && x.name == key).ToArray();
            Require(matches.Length == 1, "合并后参数缺失或重复 " + key);
            var actual = matches[0];
            Require(actual.valueType.ToString() == p.syncType.ToString() && actual.saved == p.saved &&
                    actual.networkSynced == !p.localOnly && Mathf.Approximately(actual.defaultValue, p.defaultValue),
                    "合并后类型、保存、同步或默认值变化 " + key);
            ++count;
        }
        Require(count > 0 && parameters.CalcTotalCost() <= 256, "参数丢失或超出同步预算");
        return count;
    }

    static string CheckControllers(GameObject source, Descriptor result)
    {
        var summary = new List<string>();
        var merges = source.GetComponentsInChildren<ModularAvatarMergeAnimator>(true);
        Require(merges.Length > 0 && result.customizeAnimationLayers, "未生成动画层");
        foreach (var group in merges.GroupBy(m => m.layerType))
        {
            var slot = result.baseAnimationLayers.Single(x => x.type == group.Key);
            var controller = slot.animatorController as AnimatorController;
            Require(!slot.isDefault && controller != null && controller.layers.Length > 0,
                    "未合并控制器 " + group.Key);
            var names = new HashSet<string>(controller.parameters.Select(p => p.name));
            foreach (var merge in group)
            {
                var original = merge.animator as AnimatorController;
                Require(original != null, "源控制器缺失 " + group.Key);
                var abt = original.parameters.Select(x => x.name)
                    .Where(n => n.StartsWith("ABT/") || n.StartsWith("CC2/")).ToArray();
                Require(abt.Length > 0 && abt.Any(names.Contains), "未合入 ABT 参数 " + original.name);
            }
            Require(controller.layers.All(x => x.stateMachine != null) &&
                    controller.animationClips.Any(c => c != null), "状态机或动作缺失 " + group.Key);
            if (group.Key == Slot.Gesture)
            {
                bool left = source.GetComponentsInChildren<ModularAvatarBoneProxy>(true)
                    .Single(x => x.name == "Pen_Setting").boneReference == HumanBodyBones.LeftHand;
                var pen = controller.layers.Where(x => x.name.Contains("PenHand")).ToArray();
                Require(pen.Any(x => x.avatarMask != null &&
                          x.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers) == left &&
                          x.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers) != left),
                        "合并后的画笔手指遮罩不符");
            }
            summary.Add(group.Key + "=" + controller.layers.Length);
        }
        return string.Join(" ", summary);
    }

    public static void Pair()
    {
        const string quick = "Assets/ABT v3.0/00 快速安装/";
        foreach (string hand in new[] { "左手", "右手" })
            CheckCustom(quick + "工具包/" + hand + "/ABT.prefab", quick + "姿势包/ABT_Pose.prefab");
    }

    public static void CheckCustom(string path, string second = null)
    {
        Debug.Log(Prefix + "BEGIN " + path);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Require(source != null, "无法加载 " + path);
        var platform = AmbientPlatform.DefaultPlatform;
        Require(platform.AvatarRootComponentType == typeof(Descriptor), "NDMF 默认平台不是 VRChat");
        var prior = SceneManager.GetActiveScene();
        var test = Application.isBatchMode ? prior : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        GameObject robot = null;
        try
        {
            if (!Application.isBatchMode && SceneManager.GetActiveScene() != test)
                Require(SceneManager.SetActiveScene(test), "无法进入临时验证场景");
            var descriptor = MakeRobot();
            robot = descriptor.gameObject;
            var abt = Object.Instantiate(source, robot.transform, false);
            abt.name = source.name;
            GameObject extra = null;
            if (second != null)
            {
                extra = AssetDatabase.LoadAssetAtPath<GameObject>(second);
                Require(extra != null, "丢失第二个预制体");
                Object.Instantiate(extra, robot.transform, false).name = extra.name;
            }
            // NDMF 的 null 目录启用 NullAssetSaver。使用克隆而不是带 Prefab 连接的实例。
            using (new OverrideTemporaryDirectoryScope(null))
            {
                var context = AvatarProcessor.ProcessAvatar(robot, platform);
                foreach (var item in context.ErrorReport.Errors)
                    Debug.Log(Prefix + item.TheError.Severity + " " + item.TheError.ToMessage());
                Require(context.Successful, "NDMF 报告构建错误，详见上方日志");
            }
            Require(robot.GetComponentsInChildren<AvatarTagComponent>(true).Length == 0, "MA 组件未剥离");
            Require(descriptor.customExpressions && descriptor.expressionsMenu != null, "未生成主菜单");
            int controls = 0;
            foreach (var entry in source.GetComponentsInChildren<ModularAvatarMenuInstaller>(true))
                controls += CheckMenu(entry.menuToAppend, descriptor.expressionsMenu, new HashSet<Menu>());
            Require(controls > 0, "合并后没有 ABT 控件");
            int parameters = CheckParameters(source, descriptor);
            string layers = CheckControllers(source, descriptor);
            if (extra != null)
            {
                foreach (var entry in extra.GetComponentsInChildren<ModularAvatarMenuInstaller>(true))
                    controls += CheckMenu(entry.menuToAppend, descriptor.expressionsMenu, new HashSet<Menu>());
                parameters += CheckParameters(extra, descriptor);
                layers += " / " + CheckControllers(extra, descriptor);
                Require(controls == 102 && parameters == 67, "组合包控件或参数异常");
            }
            Debug.Log($"{Prefix}OK {path} controls={controls} parameters={parameters} " +
                      $"syncBits={descriptor.expressionParameters.CalcTotalCost()} {layers}");
        }
        finally
        {
            if (robot != null) Object.DestroyImmediate(robot);
            if (!Application.isBatchMode && prior.IsValid() && prior.isLoaded) SceneManager.SetActiveScene(prior);
            if (!Application.isBatchMode && test.IsValid() && test.isLoaded) EditorSceneManager.CloseScene(test, true);
        }
    }
}
