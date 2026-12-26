// SPDX-License-Identifier: LicenseRef-MITNC-1.0
// Editor-only. Build in an isolated prefab stage, then export only its dependency closure.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using Menu = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu;
using Object = UnityEngine.Object;

namespace ABT.V3.Editor
{
    [Flags]
    public enum Part
    {
        Pose=1, Vision=2, Map=4, Portal=8, Seat=16, Light=32, Flight=64, Pen=128, Trail=256, Pin=512,
        All=1023
    }

    public sealed class ABTModuleBuilder : EditorWindow
    {
        public const string Root = "Assets/ABT v3.0/";
        const string Quick = Root + "00 快速安装/";
        const string Output = "Assets/ABT 组合";
        const Part Movable = Part.Portal | Part.Seat | Part.Pen | Part.Trail | Part.Pin;
        static readonly string[] Titles = { "姿势", "透视", "小地图", "传送门", "座位", "光源", "飞行", "画笔", "轨迹", "标记和标记传送" };
        [SerializeField] Part selected = Part.All;
        [SerializeField] int hand;
        Vector2 scroll;
        [MenuItem("Tools/ABT v3.0/功能拆分")]
        public static void Open()
        {
            var window = GetWindow<ABTModuleBuilder>("Avatar Basic Tool Plus v3.0");
            window.minSize = new Vector2(350,420);
        }

        static string Full(bool left) => Quick + "全包/" + (left ? "左手" : "右手") + "/ABT.prefab";
        static bool HasFull(bool left) => File.Exists(Full(left));
        static bool Has(Part value, Part mask) => (value & mask) != 0;

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("选择要装到同一个 Avatar 上的功能", EditorStyles.boldLabel);
            hand = GUILayout.Toolbar(hand, new[] { "右手", "左手" });
            bool full = HasFull(hand==1);
            Part available = full ? Part.All : Part.All & ~Part.Pose;
            selected &= available;
            EditorGUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("全选")) selected=available;
                if (GUILayout.Button("清空")) selected=0;
            }
            for (int i=0;i<Titles.Length;i++)
            {
                var part=(Part)(1<<i);
                using (new EditorGUI.DisabledScope(!Has(available, part)))
                {
                    bool on = EditorGUILayout.ToggleLeft(Titles[i],Has(selected,part));
                    selected = on ? selected | part : selected & ~part;
                }
            }
            if (!full) EditorGUILayout.HelpBox("工具包可独立使用。要在本窗口组合姿势，请导入全包。",MessageType.Info);
            EditorGUILayout.HelpBox("每次生成到 Assets/ABT 组合 下的新文件夹。只需将一份 ABT 拖到模型根节点下，保留名称。原预制体和场景不会被修改。",MessageType.None);
            using (new EditorGUI.DisabledScope(selected==0 || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
            {
                if (GUILayout.Button("生成组合预制体",GUILayout.Height(28))) Generate(false);
                if (GUILayout.Button("生成并导出 Unity 包",GUILayout.Height(26))) Generate(true);
            }
            EditorGUILayout.EndScrollView();
        }

        void Generate(bool export)
        {
            string file=export ? EditorUtility.SaveFilePanel("另存为独立包","","ABT-v3.0-Custom","unitypackage") : null;
            if (export && string.IsNullOrEmpty(file)) return;
            try
            {
                EditorUtility.DisplayProgressBar("ABT v3.0","生成菜单和动画…",.25f);
                string path=Build(selected,hand==1);
                if (export) Export(path,file);
                Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                EditorGUIUtility.PingObject(Selection.activeObject);
                Debug.Log("已生成 "+path + (export ? "\n已导出 "+file : ""));
            }
            catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("ABT 生成失败",e.Message,"关闭"); }
            finally { EditorUtility.ClearProgressBar(); }
        }

        public static void Export(string prefab, string file)
        {
            const string license = Root+"文档/MITNC-1.0.txt";
            const string guide = Root+"文档/安装与拆分.txt";
            const string apache = Root+"文档/Apache-2.0.txt";
            if (!File.Exists(license) || !File.Exists(guide) || !File.Exists(apache))
                throw new FileNotFoundException("缺少许可文件或授权范围说明，请从 v3.0 包重新导入「文档」目录后再导出。");
            if (!File.ReadAllText(license).Contains("SPDX-License-Identifier: LicenseRef-MITNC-1.0"))
                throw new InvalidDataException("许可版本不符，请从 v3.0 包重新导入「文档」目录。");
            var files = AssetDatabase.GetDependencies(prefab,true)
                .Where(s=>s.StartsWith(Root,StringComparison.Ordinal) || s.StartsWith(Output+"/",StringComparison.Ordinal))
                .Concat(new[]{prefab,license,guide,apache})
                .Where(File.Exists).Distinct().OrderBy(s=>s,StringComparer.Ordinal).ToArray();
            AssetDatabase.ExportPackage(files,file,ExportPackageOptions.Default);
        }

        public static string Build(Part parts,bool left)
        {
            if (parts==0 || (parts & ~Part.All)!=0) throw new ArgumentException("请至少选择一个功能。");
            string side=left ? "左手" : "右手";
            string src=HasFull(left) ? Full(left) : Quick+"工具包/"+side+"/ABT.prefab";
            if (!File.Exists(src) || (Has(parts,Part.Pose) && !HasFull(left)))
                throw new InvalidOperationException("请先导入对应的 v3.0 包，保留 00 快速安装 的目录结构。");
            if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets","ABT 组合");
            var label=side+" "+string.Join("·",Titles.Where((s,i)=>Has(parts,(Part)(1<<i))));
            if (label.Length>27) label=side+" 多功能";
            var folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(Output,label+" "+((int)parts).ToString("X3")));
            if (string.IsNullOrEmpty(folder)) throw new IOException("创建目录失败。");
            GameObject root=null;
            try
            {
                root=PrefabUtility.LoadPrefabContents(src);
                var ma=root.GetComponent<ModularAvatarParameters>();
                ma.parameters=ma.parameters.Where(p=>Has(parts,ParameterOwner(p.nameOrPrefix))).ToList();
                var keep=new HashSet<string>(ma.parameters.Select(p=>p.nameOrPrefix));
                var installer=root.GetComponent<ModularAvatarMenuInstaller>();
                installer.menuToAppend=Menus(installer.menuToAppend,folder,parts,keep);
                TrimObjects(root.transform,parts);
                foreach (var merge in root.GetComponents<ModularAvatarMergeAnimator>())
                {
                    string id=Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(merge.animator));
                    switch(id)
                    {
                        case "Base": case "FX_Tracking":
                            if (!Has(parts,Part.Pose)) Object.DestroyImmediate(merge);
                            break;
                        case "Gesture":
                            if (!Has(parts,Part.Pen)) Object.DestroyImmediate(merge);
                            break;
                        case "FX":
                            if (parts==Part.Pose) Object.DestroyImmediate(merge);
                            else merge.animator=Controller(AssetDatabase.GetAssetPath(merge.animator),folder,parts,root.transform);
                            break;
                        default: throw new InvalidDataException("无法识别控制器 "+id);
                    }
                }
                string path=folder+"/ABT.prefab";
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if (!saved) throw new IOException("无法写入预制体 "+path);
                return path;
            }
            finally { if (root!=null) PrefabUtility.UnloadPrefabContents(root); }
        }

        static Part ParameterOwner(string n)
        {
            if (n.StartsWith("CC2/") || n=="ABT/HandLock") return Part.Pose;
            if (n.StartsWith("ABT/Cl/")) return Part.Vision;
            if (n.StartsWith("ABT/Atlas/")) return Part.Map;
            if (n.StartsWith("ABT/Station/")) return Part.Seat;
            if (n.StartsWith("ABT/Map/") || n.StartsWith("ABT/Teleport/Teleport_") || n=="ABT/Marker/View") return Part.Pin;
            if (n.StartsWith("ABT/Teleport/")) return Part.Portal;
            if (n.StartsWith("ABT/Light/")) return Part.Light;
            if (n.StartsWith("ABT/Colider/")) return Part.Flight;
            if (n.StartsWith("ABT/Pen/")) return Part.Pen;
            if (n.StartsWith("ABT/Marker/Trail")) return Part.Trail;
            if (n=="ABT/Process/AntiCulling") return Movable;
            throw new InvalidDataException("参数尚未分组 "+n);
        }

        static Menu Menus(Menu original,string folder,Part parts,HashSet<string> keep)
        {
            var groups=new Dictionary<string,Part> {
                {"Locomotion",Part.Pose},{"Clairvoyance",Part.Vision},{"MapSystem",Part.Map},
                {"Station",Part.Portal|Part.Seat},{"Light",Part.Light},{"Colider",Part.Flight},
                {"Marker",Part.Pen|Part.Trail},{"Pin",Part.Pin}
            };
            var menu=Object.Instantiate(original);
            var list=Object.Instantiate(menu.controls.Single().subMenu);
            list.controls.RemoveAll(c=>!Has(parts,groups[c.subMenu.name]));
            foreach (var c in list.controls)
            {
                var sub=c.subMenu;
                if (sub.name!="Marker" && sub.name!="Station") continue;
                var copy=Object.Instantiate(sub);
                copy.controls.RemoveAll(action=>!keep.Contains(action.parameter?.name ?? "") &&
                    !(action.subParameters?.Any(a=>keep.Contains(a.name)) ?? false));
                if (copy.controls.Count==0) throw new InvalidDataException("空菜单 "+sub.name);
                var mask=groups[sub.name]&parts;
                if (mask==Part.Portal || mask==Part.Seat || mask==Part.Pen || mask==Part.Trail)
                    c.name=Titles[Enumerable.Range(0,Titles.Length).Single(i=>(Part)(1<<i)==mask)];
                AssetDatabase.CreateAsset(copy,folder+"/"+sub.name+".asset");
                c.subMenu=copy;
            }
            menu.controls[0].name="ABT 菜单";
            AssetDatabase.CreateAsset(list,folder+"/MenuList.asset");
            menu.controls[0].subMenu=list;
            AssetDatabase.CreateAsset(menu,folder+"/Menu.asset");
            return menu;
        }

        static void TrimObjects(Transform root,Part parts)
        {
            void Drop(string path) {var t=root.Find(path); if (t!=null) Object.DestroyImmediate(t.gameObject);}
            void Only(Part mask,params string[] paths) { if (!Has(parts,mask)) foreach (var p in paths) Drop(p); }
            if (parts==Part.Pose)
            {
                while(root.childCount>0) Object.DestroyImmediate(root.GetChild(0).gameObject);
                return;
            }
            Only(Part.Light,"HeadParts/Light");
            if (!Has(parts,Part.Vision))
            {
                Drop("ProbeDisplay");
                var parent=root.Find("HeadParts");
                foreach (var child in parent.Cast<Transform>().Where(t=>t.name!="Light").ToArray()) Object.DestroyImmediate(child.gameObject);
            }
            Only(Part.Map,"MiniMap","MapHUD","DesktopMonitor","AtlasViewpoint");
            Only(Part.Flight,"FlightHUD","ColliderFry");
            Only(Part.Pen,"Pen_Setting","Finger_Setting","AvatarPen","PenUI","UI");
            Only(Part.Trail,"MarkTrail");
            Only(Part.Portal,"AimingGimmick","WorldFixed/SitGimmick");
            Only(Part.Seat,"WorldFixed/SitPointStandard");
            Only(Part.Pin,"WorldFixed/PinTeleport","WorldFixed/PointRed_Constraint","WorldFixed/PointBlue_Constraint",
                 "WorldFixed/PointYellow_Constraint","HeadHeightPosition/HereMarker");
            Only(Part.Seat|Part.Pin,"HeadHeightPosition/SitPointLink");
            Only(Part.Portal|Part.Seat|Part.Pin,"WorldFixed");
            Only(Movable,"AntiCulling");
            Only(Part.Seat|Part.Pin,"HeadHeightPosition");
            Only(Part.Vision|Part.Light|Part.Seat|Part.Pin,"HeadParts");
            Only(Part.Pin|Part.Flight,"PlayerPosition");
            Only(Part.Vision|Part.Light|Part.Seat|Part.Pin|Part.Portal|Part.Flight,"BoneProxy");
            foreach (var t in root.Cast<Transform>().Where(t=>string.IsNullOrWhiteSpace(t.name)||t.name.StartsWith("---")).ToArray())
                if (t.childCount==0 && t.GetComponents<Component>().Length==1) Object.DestroyImmediate(t.gameObject);
        }

        static bool KeepLayer(string n,Part parts)
        {
            if (n=="Startup,Clairvoyance") return true;
            if (n=="Constraint") return Has(parts,Movable|Part.Light|Part.Vision|Part.Map);
            if (n=="MapPin,TeleporterTarget" || n=="ABT HereMarker") return Has(parts,Part.Pin);
            if (n=="Station,PinTeleporter") return Has(parts,Part.Seat|Part.Pin);
            if (n=="Teleport") return Has(parts,Part.Portal);
            if (n=="ABT Light") return Has(parts,Part.Light);
            if (n=="Collider" || n.StartsWith("ABT Flight ")) return Has(parts,Part.Flight);
            if (n=="Trail") return Has(parts,Part.Trail);
            if (n=="AvatarPen") return Has(parts,Part.Pen);
            if (n=="ABT Split Counter" || n.StartsWith("ABT Main ")) return Has(parts,Part.Vision);
            if (n.StartsWith("ABT Atlas ")) return Has(parts,Part.Map);
            throw new InvalidDataException("未分组的动画图层 "+n);
        }

        // Copy the retained local objects, including behaviours and nested blend trees.
        // Assigning AnimatorController.layers alone would keep unreachable sub-assets in the exported package.
        static AnimatorController Controller(string src,string folder,Part parts,Transform root)
        {
            var text=File.ReadAllText(src).Replace("\r\n","\n");
            if (!text.StartsWith("%YAML")) throw new InvalidDataException("FX 必须保留 Unity 文本序列化格式。请重新导入原包中的 FX.controller。");
            var entries=Regex.Split(text,@"(?m)(?=^--- !u!)");
            var docs=new Dictionary<string,string>();
            var order=new List<string>();
            foreach (string doc in entries.Skip(1))
            {
                string id=Regex.Match(doc,@"^--- !u!\d+ &(-?\d+)").Groups[1].Value;
                docs.Add(id,doc);
                order.Add(id);
            }
            const string main="9100000", key="  m_AnimatorLayers:\n";
            var header=docs[main];
            int pos=header.IndexOf(key,StringComparison.Ordinal);
            if (pos<0) throw new InvalidDataException("未找到 FX 图层");
            pos+=key.Length;
            var layers=Regex.Split(header.Substring(pos),@"(?m)(?=^  - serializedVersion: )")
                .Where(s=>s.Length!=0 && KeepLayer(Regex.Match(s,@"(?m)^    m_Name: (.*)$").Groups[1].Value.Trim('"'),parts)).ToArray();
            docs[main]=header.Substring(0,pos)+string.Concat(layers);
            var live=new HashSet<string>();
            var todo=new Stack<string>();
            todo.Push(main);
            while (todo.Count>0)
            {
                string id=todo.Pop();
                if (!live.Add(id)) continue;
                foreach (Match m in Regex.Matches(docs[id],@"\{fileID: (-?\d+)\}"))
                {
                    var other=m.Groups[1].Value;
                    if (docs.ContainsKey(other) && !live.Contains(other)) todo.Push(other);
                }
            }
            string graph=string.Concat(order.Where(id=>live.Contains(id) && id!=main).Select(id=>docs[id]));
            var words=new HashSet<string>(Regex.Matches(graph,@"[\w/.-]+").Cast<Match>().Select(m=>m.Value));
            var param=Regex.Split(header.Substring(0,pos),@"(?m)(?=^  - m_Name: )");
            if (param.Length>1)
            {
                var paramsOnly=param.Skip(1).Select(block=>block.Replace(key,""))
                    .Where(block=>words.Contains(Regex.Match(block,@"^  - m_Name: (.+)").Groups[1].Value.Trim('"')));
                docs[main]=param[0]+string.Concat(paramsOnly)+key+string.Concat(layers);
            }
            text=entries[0]+string.Concat(order.Where(live.Contains).Select(id=>docs[id]));
            var clips=new Dictionary<string,string>();
            text=Regex.Replace(text,@"(?<=guid: )[0-9a-f]{32}",m=>{
                if (!clips.TryGetValue(m.Value,out var target))
                    clips[m.Value]=target=Clip(m.Value,folder,root);
                return target;
            });
            string path=folder+"/FX.controller";
            File.WriteAllText(path,text,new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var fx=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (fx==null || fx.layers.Length!=layers.Length) throw new InvalidDataException("生成的 FX 图层与所选功能不一致。");
            return fx;
        }

        static string Clip(string guid,string folder,Transform root)
        {
            string src=AssetDatabase.GUIDToAssetPath(guid);
            if (!src.EndsWith(".anim",StringComparison.OrdinalIgnoreCase)) return guid;
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(src);
            if (clip==null) throw new InvalidDataException("找不到动画 "+src);
            bool Removed(EditorCurveBinding b) => b.path.StartsWith("ABT/",StringComparison.Ordinal) &&
                root.Find(b.path.Substring(4))==null;
            var numbers=AnimationUtility.GetCurveBindings(clip).Where(Removed).ToArray();
            var objects=AnimationUtility.GetObjectReferenceCurveBindings(clip).Where(Removed).ToArray();
            if (numbers.Length+objects.Length==0) return guid;
            var trimmed=Object.Instantiate(clip);
            foreach (var binding in numbers) AnimationUtility.SetEditorCurve(trimmed,binding,null);
            foreach (var binding in objects) AnimationUtility.SetObjectReferenceCurve(trimmed,binding,null);
            if (!AssetDatabase.IsValidFolder(folder+"/动画")) AssetDatabase.CreateFolder(folder,"动画");
            string path=AssetDatabase.GenerateUniqueAssetPath(folder+"/动画/"+Path.GetFileName(src));
            AssetDatabase.CreateAsset(trimmed,path);
            return AssetDatabase.AssetPathToGUID(path);
        }
    }
}
#endif
