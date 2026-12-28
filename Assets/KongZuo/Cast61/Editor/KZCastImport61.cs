using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo.Cast61Editor
{
    public sealed class KZCastImport61 : AssetPostprocessor
    {
        const string Base = "Assets/KongZuo/Cast61/Resources/KZCast61/";
        const string Solo = Base + "Solo.fbx", Pair = Base + "Pair.fbx";
        const string ScenePath = "Assets/KongZuo/Scenes/01_Prologue.unity";
        const string Menu = "KongZuo/Characters/";
        void OnPreprocessModel()
        {
            if (assetPath != Solo && assetPath != Pair && assetPath != Base + "EastShenYun.fbx") return;
            var m = (ModelImporter)assetImporter;
            m.animationType = ModelImporterAnimationType.Generic;
            m.importAnimation = true;
            m.importBlendShapes = true;
            m.importBlendShapeNormals = ModelImporterNormals.Calculate;
            m.importNormals = ModelImporterNormals.Import;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.animationCompression = ModelImporterAnimationCompression.Off;
            m.useFileScale = true;
            m.globalScale = 1f;
            m.preserveHierarchy = true;
            m.optimizeGameObjects = false;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            m.importCameras = m.importLights = false;
            m.motionNodeName = "";
        }

        // The merged prologue supplied with this patch has the same component twice.
        // Only offer removal of the second copy when both documents are equivalent.
        static Match[] Copies(string text)
        {
            return Regex.Matches(text, @"(?ms)^--- !u!114 &671912500132218000[ \t]*\r?\n.*?(?=^--- |\z)")
                .Cast<Match>().ToArray();
        }
        static string TrimLines(string v) => Regex.Replace(v.Replace("\r",""),@"(?m)[ \t]+$","").TrimEnd();
        public static void RepairDuplicate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
                throw new InvalidOperationException("请停止播放，先切到其他场景再检查序章。");
            var enc = new UTF8Encoding(false,true);
            var bytes = File.ReadAllBytes(ScenePath);
            string text = enc.GetString(bytes);
            var matches = Copies(text);
            if (matches.Length < 2) { Debug.Log("[空座] 无需处理序章绑定。"); return; }
            string first = matches[0].Value;
            if (matches.Length != 2 || TrimLines(first)!=TrimLines(matches[1].Value) ||
                !first.Contains("::KongZuo.KZShenYun") || !first.Contains("m_GameObject: {fileID: 208687641}") ||
                !first.Contains("guid: bbdbb88f07d3f1dce142d793694935d2") ||
                Regex.Matches(text,@"component: \{fileID: 671912500132218000\}").Count!=1)
                throw new InvalidOperationException("两段绑定与已核对版本不符，保留原场景。");
            if (!EditorUtility.DisplayDialog("序章人物绑定","仅移除一条重复的沈芸组件记录。原文件会备份至工程根目录的 Cast61Backup。","备份并清理","取消")) return;
            Directory.CreateDirectory("Cast61Backup");
            string backup = "Cast61Backup/01_Prologue-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity.bak";
            File.Copy(ScenePath,backup,false);
            var corrected=text.Remove(matches[1].Index,matches[1].Length);
            if (Copies(corrected).Length!=1 || !File.ReadAllBytes(ScenePath).SequenceEqual(bytes))
                throw new IOException("文件已发生变化，未写入。");
            try { File.WriteAllBytes(ScenePath,enc.GetBytes(corrected)); }
            catch { File.Copy(backup,ScenePath,true); throw; }
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            Debug.Log("[空座] 已移除重复绑定。备份文件 "+backup);
        }

        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException("[空座 V6.1] "+detail);
        }
        static void CheckFile(string path, Scene preview)
        {
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(src,"找不到 "+path);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(src,preview);
            foreach(var a in go.GetComponentsInChildren<Animator>(true)) a.enabled=false;
            var nodes=go.GetComponentsInChildren<Transform>(true);
            var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal)).ToArray();
            var skins=go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            foreach (var slot in r.sharedMaterials)
            {
                Require(slot,"空材质槽 "+r.name);
                if (path==Pair && new[]{"Canvas","Walnut","DarkWood","Cord","Belt","Stitch","Pocket","Button"}.Contains(slot.name)) continue;
                var mapped=AssetDatabase.LoadAssetAtPath<Material>(Base+"Looks/"+slot.name+".mat");
                Require(mapped && mapped.shader && mapped.shader.isSupported && mapped.shader.name!="Hidden/InternalErrorShader",
                        "请检查 URP 材质 "+slot.name);
                if (mapped && (slot.name=="QipaoPrint" || slot.name=="Xu_Skin" || slot.name=="Std_Skin_Head" ||
                    slot.name=="Hair_Transparency" || slot.name=="Xu_WornCotton"))
                    Require(mapped.GetTexture("_BaseMap"),"底色图缺失 "+slot.name);
            }
            bool Shape(string suffix) => skins.Any(r=>r.sharedMesh && Enumerable.Range(0,r.sharedMesh.blendShapeCount)
                .Any(i=>r.sharedMesh.GetBlendShapeName(i).EndsWith(suffix,StringComparison.Ordinal)));
            if(path==Solo)
            {
                foreach(string name in new[]{"Idle","Walk","Seat07","EastKnock"})
                    Require(clips.Any(c=>c.name.EndsWith(name,StringComparison.Ordinal)),"单人动作 "+name);
                foreach(string name in new[]{"FeetOrigin","FacingReference","LeftUpLeg","LeftLeg","LeftFoot","RightUpLeg","RightLeg","RightFoot","RightHandMiddle3","LeftHand"})
                    Require(nodes.Any(n=>n.name.EndsWith(name,StringComparison.Ordinal)),"单人骨点 "+name);
                Require(Shape("SeatDrape"),"缺少坐姿裙摆形态");
                var sit=clips.First(c=>c.name.EndsWith("Seat07",StringComparison.Ordinal));
                var hip=nodes.First(n=>n.name.EndsWith("Hips",StringComparison.Ordinal));
                sit.SampleAnimation(go,0f);
                Vector3 stand=hip.position;
                sit.SampleAnimation(go,157f/60);
                Require(stand.y-hip.position.y>.18f && stand.y-hip.position.y<.36f,"落座姿势或导入单位异常");
            }
            else
            {
                var take=clips.FirstOrDefault(c=>Mathf.Abs(c.length-575f/24f)<.04f);
                Require(take && Mathf.Abs(take.frameRate-24f)<.01f,"双人动画时长或帧率");
                Require(nodes.Any(n=>n.name.StartsWith("XuChengshan_V4_Stage",StringComparison.Ordinal)),"缺少许承山外层节点");
                Require(nodes.Any(n=>n.name=="ShenYun_ContinuousQipao") && nodes.Any(n=>n.name=="ShenYun_Hands"),"连袖旗袍或连续掌腕模型缺失");
                Require(Shape("肩袖随动 01") && Shape("握腕 · 袖口内收"),"肩袖和腕部修正缺失");
                Transform Hand(string rig,string bone) => nodes.First(n=>n.name.StartsWith(rig,StringComparison.Ordinal))
                    .GetComponentsInChildren<Transform>(true).First(n=>n.name.EndsWith(bone,StringComparison.Ordinal));
                var left=Hand("ShenYun_Rig","LeftHand"); var right=Hand("XuChengshan_Rig","RightHand");
                float Span(float t) { take.SampleAnimation(go,t); return Vector3.Distance(left.position,right.position); }
                float start=Span(0), close=Span(409f/24f), end=Span(470f/24f);
                Require(start>.28f && close>.025f && close<.13f && end>.42f,"两人手腕轨迹异常，请检查动画导入");
            }
        }
        public static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先停止播放。");
            foreach (var path in new[]{Solo,Pair})
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            var preview=EditorSceneManager.NewPreviewScene();
            try { CheckFile(Solo,preview); CheckFile(Pair,preview); }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            if (File.Exists(ScenePath) && Copies(File.ReadAllText(ScenePath)).Length>1)
            {
                Debug.LogWarning("[空座] 模型检查通过。序章存在重复的沈芸记录，请关闭序章并执行 KongZuo > Characters > Repair Duplicate Prologue Binding。");
                return;
            }
            Debug.Log("[空座] CAST61_OK 单人四段动作、落座、双人抓腕轨迹、材质和裙摆形态检查通过。请在正式场景复核遮挡。");
        }
    }
}
