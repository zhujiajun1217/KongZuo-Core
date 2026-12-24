using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    /// <summary>跨场景保留的最小剧情状态容器。正式存档系统由后续版本接入。</summary>
    [DisallowMultipleComponent]
    public sealed class KZGameSession : MonoBehaviour
    {
        private const string SaveKey = "KongZuo.P0.Progress.v1";
        private const string SlotKeyPrefix = "KongZuo.P0.SaveSlot.";
        public const int SaveSlotCount = 3;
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
            inventory.Add(item);SaveNow();InventoryChanged?.Invoke();return true;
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
            SaveNow();
        }
        public static KZGameSession Instance { get; private set; }

        private readonly HashSet<string> flags = new HashSet<string>(StringComparer.Ordinal);
        private int selectedSlot = -1;
        private string CurrentSaveKey => selectedSlot < 0 ? SaveKey : SlotKeyPrefix + selectedSlot;
        internal string GetPhotoFileName(string fileName)
            => GetPhotoFileName(fileName, selectedSlot);

        private static string GetPhotoFileName(string fileName, int slot)
            => slot <= 0 ? fileName : $"SaveSlot{slot + 1}-{fileName}";
        private bool hasTransitionPose;
        // One-shot handoff from the menu. Never serialize this into the slot.
        internal bool OpeningPending { get; private set; }
        internal bool ConsumeOpening()
        {
            bool pending = OpeningPending;
            OpeningPending = false;
            return pending;
        }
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
            SaveNow();
            FlagAdded?.Invoke(flag);
            return true;
        }


        // 用于恢复中断的演出，不清除其他已经收集的线索。
        public bool RemoveFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag) || !flags.Remove(flag)) return false;
            SaveNow();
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
            ClearProgress();
            PlayerPrefs.DeleteKey(CurrentSaveKey);
            PlayerPrefs.Save();
        }

        private void ClearProgress()
        {
            flags.Clear();
            files.Clear();
            inventory.Clear();
            OpeningPending = false;
            hasTransitionPose = false;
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
            ClearProgress();
            ApplyProgress(ReadSave(CurrentSaveKey));
        }

        private static SaveData ReadSave(string key)
        {
            string json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning("[空座] 存档读取失败：" + error.Message);
                return null;
            }
        }

        static string CleanPhotoText(string body)
        {
            int start = body?.IndexOf("灰盒阶段用文字代表照片", StringComparison.Ordinal) ?? -1;
            return start < 0 ? body : body.Substring(0, start).TrimEnd();
        }

        private void ApplyProgress(SaveData data)
        {
                if (data == null) return;
                if(data.inventory!=null)
                    foreach(var item in data.inventory)
                        if(item!=null&&!string.IsNullOrWhiteSpace(item.id)&&FindItem(item.id)==null)
                        {
                            if (item.id == "evidence.oldphoto") item.body = CleanPhotoText(item.body);
                            inventory.Add(item);
                        }
                if (data.files != null)
                    foreach (ReadFile file in data.files)
                    {
                        if (file == null || string.IsNullOrWhiteSpace(file.title)) continue;
                        if (file.title.Contains("周明生旧合照")) file.body = CleanPhotoText(file.body);
                        if (file.title == "第一章结束 · 座" && file.body != null)
                            file.body = file.body.Replace("【第四周原型到此结束】第二章由后续团队任务接入。",
                                KZStoryDirector.ChapterOneExitHint);
                        files.Add(file);
                    }
                if (data.flags == null) return;
                foreach (string flag in data.flags)
                    if (!string.IsNullOrWhiteSpace(flag)) flags.Add(flag);
        }

        private void SaveNow() => WriteProgress(CurrentSaveKey);

        private void WriteProgress(string key)
        {
            string json = JsonUtility.ToJson(new SaveData { flags = GetFlagsSorted(), files = files, inventory = inventory });
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
        }

        internal bool SaveToSlot(int slot)
        {
            if (slot < 0 || slot >= SaveSlotCount) return false;
            try
            {
                if (slot != selectedSlot && HasFlag(KZChapter02Flags.Photo))
                {
                    var chapter = KZChapter02Director.Current;
                    string fileName = chapter != null ? chapter.photoFile : KZChapter02Director.DefaultPhotoFile;
                    string source = Path.Combine(Application.persistentDataPath, GetPhotoFileName(fileName));
                    string destination = Path.Combine(Application.persistentDataPath, GetPhotoFileName(fileName, slot));
                    if (source != destination)
                    {
                        if (File.Exists(source)) File.Copy(source, destination, true);
                        else if (!HasFlag(KZChapter02Flags.Done)) return false;
                    }
                }

                WriteProgress(SlotKeyPrefix + slot);
                selectedSlot = slot;
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is PlayerPrefsException)
            {
                Debug.LogWarning("[空座] 存档写入失败：" + error.Message);
                return false;
            }
        }

        public static bool HasSaveSlot(int slot)
        {
            if (slot < 0 || slot >= SaveSlotCount) return false;
            MigrateLegacySave();
            return ReadSave(SlotKeyPrefix + slot) != null;
        }

        internal static string GetSaveSlotScene(int slot)
        {
            if (slot < 0 || slot >= SaveSlotCount) return null;
            MigrateLegacySave();
            SaveData data = ReadSave(SlotKeyPrefix + slot);
            if (data == null) return null;
            HashSet<string> savedFlags = new(data.flags ?? Array.Empty<string>(), StringComparer.Ordinal);
            return GetResumeScene(savedFlags.Contains);
        }

        internal static string GetResumeScene(Func<string, bool> hasFlag)
        {
            bool chapterTwoStarted = hasFlag(KZChapter02Flags.Started);
            if (chapterTwoStarted && KZChapter02Progress.HasChapterOneEvidence(hasFlag))
                return KZSceneNames.ChapterTwo;
            return chapterTwoStarted || hasFlag(KZFlags.PrologueDone) ? KZSceneNames.ChapterOne : KZSceneNames.Prologue;
        }

        internal static string GetSaveSlotChapter(int slot)
        {
            return GetSaveSlotScene(slot) switch
            {
                KZSceneNames.ChapterTwo => "第二章",
                KZSceneNames.ChapterOne => "第一章",
                KZSceneNames.Prologue => "序章",
                _ => null
            };
        }

        public bool SelectSaveSlot(int slot)
        {
            if (slot < 0 || slot >= SaveSlotCount) return false;
            MigrateLegacySave();
            SaveData data = ReadSave(SlotKeyPrefix + slot);
            if (data == null) return false;
            selectedSlot = slot;
            ClearProgress();
            ApplyProgress(data);
            return true;
        }

        public bool StartNewGameInSlot(int slot)
        {
            if (slot < 0 || slot >= SaveSlotCount) return false;
            MigrateLegacySave();
            selectedSlot = slot;
            ClearProgress();
            OpeningPending = true;
            SaveNow();
            return true;
        }

        private static void MigrateLegacySave()
        {
            if (PlayerPrefs.HasKey(SlotKeyPrefix + "0") || ReadSave(SaveKey) == null) return;
            PlayerPrefs.SetString(SlotKeyPrefix + "0", PlayerPrefs.GetString(SaveKey));
            PlayerPrefs.Save();
        }
    }
}
