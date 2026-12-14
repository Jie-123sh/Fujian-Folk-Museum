using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using ShanhaiBamin.Interaction;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 把 30 张卡的中英文案一次性写进 Resources/Exhibits 下的 ScriptableObject。
    ///
    /// 为什么要有这一步：文案不是代码，改一句话不该动 C#。数据源是
    /// Assets/Editor/Data/exhibit_copy.json（源头在 01_Docs/卡片文案_双语稿_v1.md），
    /// 这里只做"读表 → 按资产名写字段"，重跑安全。
    ///
    /// 同时改回了一条老规矩：场景构建只负责几何与接线，不再覆盖已有文案。
    /// HallArtifacts.MakeInfo / IntroBuilder.MakeWelcomeInfo 现在只在资产为空时兜底，
    /// 否则重建一次场景就把这里写进去的中英文推回旧稿——那条路走不通，才需要这个导入器。
    /// </summary>
    public static class ExhibitCopyImport
    {
        const string InfoDir = "Assets/_Project/Resources/Exhibits";
        const string DataPath = "Assets/Editor/Data/exhibit_copy.json";

        [Serializable]
        class Row
        {
            public string asset;
            public string name;
            public string nameEn;
            public string period;
            public string periodEn;
            public string region;
            public string regionEn;
            public string material;
            public string materialEn;
            public string craft;
            public string craftEn;
            public string description;
            public string descriptionEn;
            public bool replica;
        }

        [Serializable]
        class Table
        {
            public Row[] items;
        }

        [MenuItem("Shanhai Bamin/1. 导入卡片文案（中英）", false, 10)]
        public static void Run()
        {
            string report = Import();
            EditorUtility.DisplayDialog("卡片文案", report, "好");
        }

        /// <summary>批处理入口。</summary>
        public static void ImportBatch()
        {
            string r = Import();
            Debug.Log("[ExhibitCopy] " + r);
        }

        static string Import()
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            if (text == null)
            {
                Debug.LogError($"[ExhibitCopy] 找不到 {DataPath}");
                return "找不到文案表";
            }

            Table table;
            try
            {
                table = JsonUtility.FromJson<Table>(text.text);
            }
            catch (Exception e)
            {
                Debug.LogError("[ExhibitCopy] JSON 解析失败：" + e.Message);
                return "JSON 解析失败";
            }

            if (table == null || table.items == null || table.items.Length == 0)
            {
                Debug.LogError("[ExhibitCopy] 文案表是空的");
                return "文案表是空的";
            }

            int written = 0;
            var missing = new List<string>();

            foreach (var row in table.items)
            {
                if (row == null || string.IsNullOrEmpty(row.asset))
                {
                    continue;
                }

                string path = $"{InfoDir}/{row.asset}.asset";
                var info = AssetDatabase.LoadAssetAtPath<InspectableInfo>(path);
                if (info == null)
                {
                    // 表里多出场景已废弃的旧资产不算错，但资产名拼错了要能一眼看出来
                    Debug.LogWarning($"[ExhibitCopy] 表里的 {row.asset} 在 Resources 下没有对应资产，跳过");
                    continue;
                }

                info.displayName = row.name;
                info.displayNameEn = row.nameEn;
                info.period = row.period;
                info.periodEn = row.periodEn;
                info.region = row.region;
                info.regionEn = row.regionEn;
                info.material = row.material;
                info.materialEn = row.materialEn;
                info.craft = row.craft;
                info.craftEn = row.craftEn;
                info.description = row.description;
                info.descriptionEn = row.descriptionEn;
                info.isReplica = row.replica;

                EditorUtility.SetDirty(info);
                written++;
            }

            AssetDatabase.SaveAssets();

            // 全目录体检：漏了英文的卡在英文态会整张退回中文，必须能提前发现
            var sb = new StringBuilder();
            int total = 0, noEn = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:InspectableInfo", new[] { InfoDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var info = AssetDatabase.LoadAssetAtPath<InspectableInfo>(p);
                if (info == null)
                {
                    continue;
                }
                total++;
                if (!info.HasEnglish)
                {
                    noEn++;
                    missing.Add(Path.GetFileNameWithoutExtension(p));
                }
            }

            sb.Append($"写入 {written} 张卡；资产 {total} 份");
            if (noEn > 0)
            {
                sb.Append($"，其中 {noEn} 份没有英文：{string.Join("、", missing)}");
            }
            else
            {
                sb.Append("，英文齐全");
            }

            Debug.Log("[ExhibitCopy] " + sb);
            return sb.ToString();
        }
    }
}
