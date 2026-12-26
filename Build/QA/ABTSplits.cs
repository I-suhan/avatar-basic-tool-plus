// SPDX-License-Identifier: LicenseRef-MITNC-1.0
using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using ABT.V3.Editor;
using nadena.dev.modular_avatar.core;

public static class ABTSplits
{
    public static void Run()
    {
        ABTChecks.Run();
        ABTBuildSmoke.Run();
        string root=ABTModuleBuilder.Root;
        foreach (var extension in new[] { ".cs", ".cs.meta" })
        {
            string script = root + "Editor/ABTModuleBuilder" + extension;
            var stamp = File.GetLastWriteTimeUtc(script);
            if (!File.Exists(script) || stamp.Year < 2000)
                throw new InvalidDataException("脚本或元数据时间异常 " + script + " " + stamp.ToString("o"));
            Debug.Log("[ABT TIME] " + script + " UTC " + stamp.ToString("o"));
        }
        bool full=AssetDatabase.IsValidFolder(root+"00 快速安装/全包");
        var features=full ? new[]{Part.Pose,Part.Vision,Part.Map,Part.Portal,Part.Seat,Part.Light,
              Part.Flight,Part.Pen,Part.Trail,Part.Pin,Part.Map|Part.Flight|Part.Pin|Part.Trail|Part.Pose,Part.All}
              : new[]{Part.Light, Part.Pen|Part.Seat|Part.Map|Part.Flight};
        foreach(var item in features)
        {
            Debug.Log("[ABT SPLIT] BEGIN "+item);
            var path=ABTModuleBuilder.Build(item,item==Part.Pen || item==Part.All || !full);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ABTChecks.CheckCustom(path);
            ABTBuildSmoke.CheckCustom(path);
            string[] deps=AssetDatabase.GetDependencies(path,true);
            string[] groups=deps.Where(d=>d.StartsWith(root)).Select(d=>d.Substring(root.Length).Split('/')[0]).Distinct().OrderBy(x=>x).ToArray();
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach(var merge in go.GetComponents<ModularAvatarMergeAnimator>())
            {
                if(merge.animator.name!="FX") continue;
                foreach(var clip in merge.animator.animationClips)
                foreach(var binding in AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip)))
                    if(binding.path.StartsWith("ABT/") && go.transform.Find(binding.path.Substring(4))==null)
                        throw new Exception("Unbound "+binding.path+" "+clip.name);
            }
            if(item==Part.Light || item==Part.Map || item==Part.Pin || item==Part.Pen || item==Part.Seat)
            {
                string package=Path.GetFullPath("./"+(full?"full":"tools")+"-"+item+".unitypackage");
                ABTModuleBuilder.Export(path,package);
                if(!File.Exists(package)) throw new Exception("Export missing");
            }
            Debug.Log("[ABT SPLIT] OK "+item+" groups="+string.Join(",",groups)+" deps="+deps.Length);
        }
        Debug.Log("[ABT SPLIT] PASS "+features.Length);
    }
}
