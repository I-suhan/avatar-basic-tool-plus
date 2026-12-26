// SPDX-License-Identifier: LicenseRef-MITNC-1.0
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class ABTReimport
{
    public static void Run()
    {
        string[] prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/ABT 组合"})
            .Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith("/ABT.prefab")).ToArray();
        if (prefabs.Length==0) throw new Exception("No exported prefab");
        foreach(string path in prefabs)
        {
            ABTChecks.CheckCustom(path);
            ABTBuildSmoke.CheckCustom(path);
        }
        Debug.Log("[ABT TEST] PASS independent reimport "+prefabs.Length);
    }
}
