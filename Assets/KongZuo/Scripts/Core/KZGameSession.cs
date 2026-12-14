using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    /// <summary>跨场景保留的最小剧情状态容器。正式存档系统由后续版本接入。</summary>
    [DisallowMultipleComponent]
    public sealed class KZGameSession : MonoBehaviour
    {
        private const string SaveKey = "KongZuo.P0.Progress.v1";
        [Serializable]
        internal sealed class ReadFile
        {
            public string title;
            public string body;
        }

        [Serializable]
        private sealed class SaveData
        {
            public string[] flags;
            public List<ReadFile> files;
            public List<KZInventoryRecord> inventory;
        }

        private readonly List<ReadFile> files = new List<ReadFile>();
        private readonly List<KZInventoryRecord> inventory = new List<KZInventoryRecord>();
        public System.Collections.Generic.IReadOnlyList<KZInventoryRecord> Inventory => inventory;
        public event Action InventoryChanged;
        public KZInventoryRecord FindItem(string id) => inventory.Find(x=>x.id==id);
        public bool AddItem(KZInventoryRecord item)
        {
            if(item==null||string.IsNullOrWhiteSpace(item.id)||FindItem(item.id)!=null)return false;
            inventory.Add(item);SaveProgress();InventoryChanged?.Invoke();return true;
        }
        internal IReadOnlyList<ReadFile> ReadFiles => files;

        internal void RecordReadFile(string title, string body)
        {
            ReadFile file = files.Find(item => item.title == title);
            if (file != null && file.body == body) return;
            if (file == null)
                files.Add(new ReadFile { title = title, body = body });
            else
                file.body = body;
            SaveProgress();
        }
        public static KZGameSession Instance { get; private set; }

        private readonly HashSet<string> flags = new HashSet<string>(StringComparer.Ordinal);
        private bool hasTransitionPose;
        private Vector3 transitionPosition;
        private Quaternion transitionRotation;
        public event Action<string> FlagAdded;
        public string CurrentSceneName { get; private set; }

        public static KZGameSession EnsureExists()
        {
            if (Instance != null) return Instance;

            KZGameSession existing = FindFirstObjectByType<KZGameSession>();
            if (existing != null) return existing;

            return new GameObject("KZ_GameSession").AddComponent<KZGameSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadProgress();
            CurrentSceneName = SceneManager.GetActiveScene().name;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CurrentSceneName = scene.name;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        public bool HasFlag(string flag)
        {
            return !string.IsNullOrWhiteSpace(flag) && flags.Contains(flag);
        }

        public bool TryAddFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag)) return false;
            if (!flags.Add(flag)) return false;
            SaveProgress();
            FlagAdded?.Invoke(flag);
            return true;
        }


        // 用于恢复中断的演出，不清除其他已经收集的线索。
        public bool RemoveFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag) || !flags.Remove(flag)) return false;
            SaveProgress();
            return true;
        }

        public string[] GetFlagsSorted()
        {
            string[] result = new string[flags.Count];
            flags.CopyTo(result);
            Array.Sort(result, StringComparer.Ordinal);
            return result;
        }

        public void ResetSession()
        {
            flags.Clear();
            files.Clear();
            inventory.Clear();
            hasTransitionPose = false;
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        public void SetTransitionPose(Vector3 position, Quaternion rotation)
        {
            transitionPosition = position;
            transitionRotation = rotation;
            hasTransitionPose = true;
        }

        public bool TryConsumeTransitionPose(out Vector3 position, out Quaternion rotation)
        {
            position = transitionPosition;
            rotation = transitionRotation;
            if (!hasTransitionPose) return false;
            hasTransitionPose = false;
            return true;
        }

        private void LoadProgress()
        {
            string json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return;
                if(data.inventory!=null)
                    foreach(var item in data.inventory)
                        if(item!=null&&!string.IsNullOrWhiteSpace(item.id)&&FindItem(item.id)==null)inventory.Add(item);
                if (data.files != null)
                    foreach (ReadFile file in data.files)
                    {
                        if (file == null || string.IsNullOrWhiteSpace(file.title)) continue;
                        if (file.title == "第一章结束 · 座" && file.body != null)
                            file.body = file.body.Replace("【第四周原型到此结束】第二章由后续团队任务接入。",
                                KZStoryDirector.ChapterOneExitHint);
                        files.Add(file);
                    }
                if (data.flags == null) return;
                foreach (string flag in data.flags)
                    if (!string.IsNullOrWhiteSpace(flag)) flags.Add(flag);
            }
            catch (Exception error) { Debug.LogWarning("[空座] 进度读取失败：" + error.Message); }
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { flags = GetFlagsSorted(), files = files, inventory = inventory }));
            PlayerPrefs.Save();
        }
    }
}
