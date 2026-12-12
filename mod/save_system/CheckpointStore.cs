// Roleplay Save System Overhaul (Extended)
// Forked from Roleplay Save System Overhaul by zbrek (Steam: lulpes)
// Upstream GitHub: https://github.com/zbrek0000/zbrek_cavesofqud_mods
// Base commit SHA: 7161516377761e11151cc0f0e4f45a920506fb14
// Original Steam Workshop ID: 3785776106
// Added by this fork (RoleplaySaveSystemOverhaulExtended).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Qud.API;
using XRL.UI;

namespace nullstr_RoleplaySaveSystemOverhaul
{
    public sealed class CheckpointMetaEntry
    {
        [JsonProperty("starred")]
        public bool Starred { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonIgnore]
        public bool IsEmpty
        {
            get { return !Starred && string.IsNullOrWhiteSpace(Name); }
        }
    }

    internal readonly struct CheckpointJsonFile
    {
        public readonly long Turn;
        public readonly string Prefix;
        public readonly string JsonPath;

        public CheckpointJsonFile(long turn, string prefix, string jsonPath)
        {
            Turn = turn;
            Prefix = prefix;
            JsonPath = jsonPath;
        }
    }

    internal readonly struct CheckpointTarget : IEquatable<CheckpointTarget>
    {
        public readonly long Turn;
        public readonly string Prefix;

        public CheckpointTarget(long turn, string prefix)
        {
            Turn = turn;
            Prefix = prefix ?? CheckpointStore.SavePrefix;
        }

        public bool Equals(CheckpointTarget other)
        {
            return Turn == other.Turn && string.Equals(Prefix, other.Prefix, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is CheckpointTarget other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Turn.GetHashCode() * 397) ^ StringComparer.Ordinal.GetHashCode(Prefix ?? "");
            }
        }
    }

    internal static class CheckpointStore
    {
        public const string SavePrefix = "nullstr_RoleplaySaveSystemOverhaul_";
        public const string MetaFileName = "nullstr_RoleplaySaveSystemOverhaul_meta.json";

        // Upstream fork prefix retained for backward-compatible loading, listing, deleting, pruning, and metadata migration.
        public const string LegacySavePrefix = "zbrek_RoleplaySaveSystemOverhaul_";
        public const string LegacyMetaFileName = "zbrek_RoleplaySaveSystemOverhaul_meta.json";

        public const string MaxUnstarredOptionId = "Option_nullstr_RoleplaySaveSystemOverhaul_MaxUnstarredCheckpoints";
        public const int DefaultMaxUnstarredCheckpoints = 5;
        public const int MaxUnstarredLimit = 50;

        private static readonly string[] AllSavePrefixes = new string[]
        {
            SavePrefix,
            LegacySavePrefix
        };

        private static readonly string[] CheckpointExtensionsToDelete = new string[]
        {
            ".sav.gz",
            ".sav",
            ".sav.gz.bak",
            ".json"
        };

        private static readonly string[] CheckpointExtensionsToScan = new string[]
        {
            ".json",
            ".sav.gz",
            ".sav"
        };

        private static readonly object MetaLock = new object();
        private static readonly object PendingNameLock = new object();
        private static readonly object PendingLoadLock = new object();
        private static string _pendingDir;
        private static string _pendingName;
        private static SaveGameInfo _pendingLoadInfo;
        private static string _pendingLoadBasePath;

        public static int GetMaxUnstarredCheckpoints()
        {
            string raw = Options.GetOption(
                MaxUnstarredOptionId,
                DefaultMaxUnstarredCheckpoints.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                if (parsed < 0)
                {
                    return 0;
                }
                if (parsed > MaxUnstarredLimit)
                {
                    return MaxUnstarredLimit;
                }
                return parsed;
            }
            return DefaultMaxUnstarredCheckpoints;
        }

        public static void SetPendingName(string dir, string name)
        {
            string trimmed = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
            lock (PendingNameLock)
            {
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(trimmed))
                {
                    _pendingDir = null;
                    _pendingName = null;
                }
                else
                {
                    _pendingDir = NormalizeDir(dir);
                    _pendingName = trimmed;
                }
            }
        }

        public static void ClearPendingName()
        {
            lock (PendingNameLock)
            {
                _pendingDir = null;
                _pendingName = null;
            }
        }

        public static string ConsumePendingName(string dir)
        {
            string normalized = NormalizeDir(dir);
            lock (PendingNameLock)
            {
                string result = null;
                if (!string.IsNullOrEmpty(_pendingName)
                    && !string.IsNullOrEmpty(normalized)
                    && string.Equals(_pendingDir, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    result = _pendingName;
                }
                _pendingDir = null;
                _pendingName = null;
                return result;
            }
        }

        public static void SetPendingLoadTarget(SaveGameInfo info, string basePath)
        {
            lock (PendingLoadLock)
            {
                _pendingLoadInfo = info;
                _pendingLoadBasePath = basePath;
            }
        }

        public static string ConsumePendingLoadBasePath(SaveGameInfo info)
        {
            lock (PendingLoadLock)
            {
                string match = null;
                if (info != null && ReferenceEquals(info, _pendingLoadInfo))
                {
                    match = _pendingLoadBasePath;
                }
                _pendingLoadInfo = null;
                _pendingLoadBasePath = null;
                return match;
            }
        }

        public static string GetCheckpointBasePath(string dir, long turn)
        {
            return GetCheckpointBasePath(dir, turn, SavePrefix);
        }

        public static string GetCheckpointBasePath(string dir, long turn, string prefix)
        {
            string resolvedPrefix = string.IsNullOrEmpty(prefix) ? SavePrefix : prefix;
            return Path.Combine(dir, resolvedPrefix + turn.ToString(CultureInfo.InvariantCulture));
        }

        public static string ResolveExistingCheckpointBasePath(string dir, long turn)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return null;
            }
            foreach (string prefix in AllSavePrefixes)
            {
                string candidate = GetCheckpointBasePath(dir, turn, prefix);
                if (File.Exists(candidate + ".sav.gz") || File.Exists(candidate + ".sav"))
                {
                    return candidate;
                }
            }
            return GetCheckpointBasePath(dir, turn, SavePrefix);
        }

        public static string GetMetaFilePath(string dir)
        {
            return Path.Combine(dir, MetaFileName);
        }

        public static string GetLegacyMetaFilePath(string dir)
        {
            return Path.Combine(dir, LegacyMetaFileName);
        }

        public static bool CheckpointSaveFileExists(string dir, long turn, string prefix = null)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(prefix))
            {
                string basePath = GetCheckpointBasePath(dir, turn, prefix);
                return File.Exists(basePath + ".sav.gz") || File.Exists(basePath + ".sav");
            }
            foreach (string candidatePrefix in AllSavePrefixes)
            {
                string basePath = GetCheckpointBasePath(dir, turn, candidatePrefix);
                if (File.Exists(basePath + ".sav.gz") || File.Exists(basePath + ".sav"))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool TryParseTurnFromFileName(string pathOrFileName, string expectedExtension, out long turn)
        {
            return TryParseCheckpointFileName(pathOrFileName, expectedExtension, out _, out turn);
        }

        public static bool TryParseCheckpointFileName(
            string pathOrFileName,
            string expectedExtension,
            out string matchedPrefix,
            out long turn)
        {
            matchedPrefix = null;
            turn = 0;
            if (string.IsNullOrEmpty(pathOrFileName) || string.IsNullOrEmpty(expectedExtension))
            {
                return false;
            }
            string fileName = Path.GetFileName(pathOrFileName);
            if (string.IsNullOrEmpty(fileName))
            {
                return false;
            }
            if (string.Equals(fileName, MetaFileName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, LegacyMetaFileName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (!fileName.EndsWith(expectedExtension, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            foreach (string candidatePrefix in AllSavePrefixes)
            {
                if (!fileName.StartsWith(candidatePrefix, StringComparison.Ordinal))
                {
                    continue;
                }
                int turnLength = fileName.Length - candidatePrefix.Length - expectedExtension.Length;
                if (turnLength <= 0)
                {
                    continue;
                }
                string turnPart = fileName.Substring(candidatePrefix.Length, turnLength);
                if (long.TryParse(turnPart, NumberStyles.None, CultureInfo.InvariantCulture, out turn) && turn >= 0)
                {
                    matchedPrefix = candidatePrefix;
                    return true;
                }
            }
            return false;
        }

        public static List<CheckpointJsonFile> EnumerateCheckpointJsonFiles(string dir)
        {
            List<CheckpointJsonFile> results = new List<CheckpointJsonFile>();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return results;
            }
            foreach (string candidatePrefix in AllSavePrefixes)
            {
                foreach (string file in Directory.EnumerateFiles(dir, candidatePrefix + "*.json"))
                {
                    if (TryParseCheckpointFileName(file, ".json", out string matchedPrefix, out long turn))
                    {
                        results.Add(new CheckpointJsonFile(turn, matchedPrefix, file));
                    }
                }
            }
            return results;
        }

        public static bool HasCheckpoints(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return false;
            }
            foreach (string candidatePrefix in AllSavePrefixes)
            {
                foreach (string file in Directory.EnumerateFiles(dir, candidatePrefix + "*.json"))
                {
                    if (TryParseCheckpointFileName(file, ".json", out _, out _))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static HashSet<CheckpointTarget> EnumerateCheckpointTargets(string dir)
        {
            HashSet<CheckpointTarget> targets = new HashSet<CheckpointTarget>();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return targets;
            }
            foreach (string candidatePrefix in AllSavePrefixes)
            {
                foreach (string ext in CheckpointExtensionsToScan)
                {
                    foreach (string file in Directory.EnumerateFiles(dir, candidatePrefix + "*" + ext))
                    {
                        if (TryParseCheckpointFileName(file, ext, out string matchedPrefix, out long turn))
                        {
                            targets.Add(new CheckpointTarget(turn, matchedPrefix));
                        }
                    }
                }
            }
            return targets;
        }

        public static Dictionary<long, CheckpointMetaEntry> LoadMeta(string dir)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return new Dictionary<long, CheckpointMetaEntry>();
            }
            lock (MetaLock)
            {
                return LoadMetaUnsafe(dir);
            }
        }

        public static void SetStarred(string dir, long turn, bool starred)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }
            lock (MetaLock)
            {
                Dictionary<long, CheckpointMetaEntry> meta = LoadMetaUnsafe(dir);
                CheckpointMetaEntry entry;
                if (!meta.TryGetValue(turn, out entry) || entry == null)
                {
                    entry = new CheckpointMetaEntry();
                    meta[turn] = entry;
                }
                entry.Starred = starred;
                if (entry.IsEmpty)
                {
                    meta.Remove(turn);
                }
                SaveMetaUnsafe(dir, meta);
            }
        }

        public static void SetName(string dir, long turn, string name)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }
            string normalizedName = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
            lock (MetaLock)
            {
                Dictionary<long, CheckpointMetaEntry> meta = LoadMetaUnsafe(dir);
                CheckpointMetaEntry entry;
                if (!meta.TryGetValue(turn, out entry) || entry == null)
                {
                    if (normalizedName == null)
                    {
                        return;
                    }
                    entry = new CheckpointMetaEntry();
                    meta[turn] = entry;
                }
                entry.Name = normalizedName;
                if (entry.IsEmpty)
                {
                    meta.Remove(turn);
                }
                SaveMetaUnsafe(dir, meta);
            }
        }

        public static void DeleteCheckpoint(string dir, long turn, string prefix = null)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }
            lock (MetaLock)
            {
                if (!string.IsNullOrEmpty(prefix))
                {
                    DeleteCheckpointFiles(dir, turn, prefix);
                }
                else
                {
                    foreach (string candidatePrefix in AllSavePrefixes)
                    {
                        DeleteCheckpointFiles(dir, turn, candidatePrefix);
                    }
                }

                if (!CheckpointAnyFileExistsAnyPrefix(dir, turn))
                {
                    Dictionary<long, CheckpointMetaEntry> meta = LoadMetaUnsafe(dir);
                    if (meta.Remove(turn))
                    {
                        SaveMetaUnsafe(dir, meta);
                    }
                }
            }
        }

        public static int Prune(string dir, int limit, long? protectedTurn = null)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return 0;
            }
            lock (MetaLock)
            {
                HashSet<CheckpointTarget> allTargets = EnumerateCheckpointTargets(dir);
                HashSet<long> allTurns = new HashSet<long>();
                foreach (CheckpointTarget target in allTargets)
                {
                    allTurns.Add(target.Turn);
                }

                Dictionary<long, CheckpointMetaEntry> meta = LoadMetaUnsafe(dir);
                bool metaChanged = RemoveStaleMetaKeys(meta, allTurns);
                int deleted = 0;

                if (limit > 0)
                {
                    List<CheckpointTarget> unstarred = new List<CheckpointTarget>();
                    foreach (CheckpointTarget target in allTargets)
                    {
                        if (!IsStarred(meta, target.Turn))
                        {
                            unstarred.Add(target);
                        }
                    }

                    unstarred.Sort((a, b) =>
                    {
                        int cmp = b.Turn.CompareTo(a.Turn);
                        if (cmp != 0)
                        {
                            return cmp;
                        }
                        // On equal turn, keep nullstr_ entries ahead of legacy zbrek_ entries.
                        bool aIsNew = string.Equals(a.Prefix, SavePrefix, StringComparison.Ordinal);
                        bool bIsNew = string.Equals(b.Prefix, SavePrefix, StringComparison.Ordinal);
                        if (aIsNew != bIsNew)
                        {
                            return aIsNew ? -1 : 1;
                        }
                        return string.CompareOrdinal(a.Prefix, b.Prefix);
                    });

                    if (protectedTurn.HasValue)
                    {
                        int protectedIndex = unstarred.FindIndex(
                            t => t.Turn == protectedTurn.Value
                                 && string.Equals(t.Prefix, SavePrefix, StringComparison.Ordinal));
                        if (protectedIndex < 0)
                        {
                            protectedIndex = unstarred.FindIndex(t => t.Turn == protectedTurn.Value);
                        }
                        if (protectedIndex >= limit)
                        {
                            CheckpointTarget protectedTarget = unstarred[protectedIndex];
                            unstarred.RemoveAt(protectedIndex);
                            unstarred.Insert(0, protectedTarget);
                        }
                    }

                    for (int i = limit; i < unstarred.Count; i++)
                    {
                        CheckpointTarget targetToDelete = unstarred[i];
                        DeleteCheckpointFiles(dir, targetToDelete.Turn, targetToDelete.Prefix);
                        if (!CheckpointAnyFileExists(dir, targetToDelete.Turn, targetToDelete.Prefix))
                        {
                            deleted++;
                            if (!CheckpointAnyFileExistsAnyPrefix(dir, targetToDelete.Turn)
                                && meta.Remove(targetToDelete.Turn))
                            {
                                metaChanged = true;
                            }
                        }
                    }
                }

                if (metaChanged)
                {
                    SaveMetaUnsafe(dir, meta);
                }
                return deleted;
            }
        }

        private static bool IsStarred(Dictionary<long, CheckpointMetaEntry> meta, long turn)
        {
            return meta.TryGetValue(turn, out CheckpointMetaEntry entry) && entry != null && entry.Starred;
        }

        private static bool RemoveStaleMetaKeys(Dictionary<long, CheckpointMetaEntry> meta, HashSet<long> existingTurns)
        {
            List<long> stale = null;
            foreach (long key in meta.Keys)
            {
                if (!existingTurns.Contains(key))
                {
                    if (stale == null)
                    {
                        stale = new List<long>();
                    }
                    stale.Add(key);
                }
            }
            if (stale == null)
            {
                return false;
            }
            foreach (long key in stale)
            {
                meta.Remove(key);
            }
            return true;
        }

        private static Dictionary<long, CheckpointMetaEntry> LoadMetaUnsafe(string dir)
        {
            string metaPath = GetMetaFilePath(dir);
            string legacyMetaPath = GetLegacyMetaFilePath(dir);

            bool newReadSucceeded = TryReadMetaFileUnsafe(metaPath, out Dictionary<long, CheckpointMetaEntry> result);
            if (!File.Exists(legacyMetaPath))
            {
                return result;
            }

            bool legacyReadSucceeded = TryReadMetaFileUnsafe(legacyMetaPath, out Dictionary<long, CheckpointMetaEntry> legacyEntries);
            if (!legacyReadSucceeded || !newReadSucceeded)
            {
                return result;
            }

            bool mergedFromLegacy = false;
            foreach (KeyValuePair<long, CheckpointMetaEntry> kvp in legacyEntries)
            {
                if (!result.ContainsKey(kvp.Key))
                {
                    result[kvp.Key] = kvp.Value;
                    mergedFromLegacy = true;
                }
            }

            bool saveOk = true;
            if (mergedFromLegacy)
            {
                saveOk = SaveMetaUnsafe(dir, result);
            }

            if (saveOk)
            {
                try
                {
                    File.Delete(legacyMetaPath);
                    UnityEngine.Debug.Log(
                        "[nullstr_RoleplaySaveSystemOverhaul] Migrated legacy checkpoint metadata and removed "
                        + legacyMetaPath);
                }
                catch (Exception ex)
                {
                    LogError("Failed to delete legacy checkpoint metadata file " + legacyMetaPath, ex);
                }
            }

            return result;
        }

        private static bool TryReadMetaFileUnsafe(string path, out Dictionary<long, CheckpointMetaEntry> result)
        {
            result = new Dictionary<long, CheckpointMetaEntry>();
            if (!File.Exists(path))
            {
                return true;
            }
            try
            {
                string raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return true;
                }
                Dictionary<string, CheckpointMetaEntry> parsed =
                    JsonConvert.DeserializeObject<Dictionary<string, CheckpointMetaEntry>>(raw);
                if (parsed == null)
                {
                    return true;
                }
                foreach (KeyValuePair<string, CheckpointMetaEntry> kvp in parsed)
                {
                    if (kvp.Value == null || kvp.Value.IsEmpty)
                    {
                        continue;
                    }
                    if (long.TryParse(kvp.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out long turn) && turn >= 0)
                    {
                        result[turn] = new CheckpointMetaEntry
                        {
                            Starred = kvp.Value.Starred,
                            Name = string.IsNullOrWhiteSpace(kvp.Value.Name) ? null : kvp.Value.Name.Trim()
                        };
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                LogError("Failed to read checkpoint metadata file " + path, ex);
                return false;
            }
        }

        private static bool SaveMetaUnsafe(string dir, Dictionary<long, CheckpointMetaEntry> meta)
        {
            string metaPath = GetMetaFilePath(dir);
            try
            {
                SortedDictionary<long, CheckpointMetaEntry> clean = new SortedDictionary<long, CheckpointMetaEntry>();
                foreach (KeyValuePair<long, CheckpointMetaEntry> kvp in meta)
                {
                    if (kvp.Value != null && !kvp.Value.IsEmpty)
                    {
                        clean[kvp.Key] = new CheckpointMetaEntry
                        {
                            Starred = kvp.Value.Starred,
                            Name = string.IsNullOrWhiteSpace(kvp.Value.Name) ? null : kvp.Value.Name.Trim()
                        };
                    }
                }

                if (clean.Count == 0)
                {
                    if (File.Exists(metaPath))
                    {
                        File.Delete(metaPath);
                    }
                    return true;
                }

                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonConvert.SerializeObject(clean, Formatting.Indented);
                string tempPath = metaPath + ".tmp";
                File.WriteAllText(tempPath, json);
                File.Copy(tempPath, metaPath, true);
                File.Delete(tempPath);
                return true;
            }
            catch (Exception ex)
            {
                LogError("Failed to write checkpoint metadata file " + metaPath, ex);
                return false;
            }
        }

        private static void DeleteCheckpointFiles(string dir, long turn, string prefix)
        {
            string basePath = GetCheckpointBasePath(dir, turn, prefix);
            foreach (string ext in CheckpointExtensionsToDelete)
            {
                string target = basePath + ext;
                try
                {
                    if (File.Exists(target))
                    {
                        File.Delete(target);
                    }
                }
                catch (Exception ex)
                {
                    LogError("Failed to delete checkpoint file " + target, ex);
                }
            }
        }

        private static bool CheckpointAnyFileExists(string dir, long turn, string prefix)
        {
            string basePath = GetCheckpointBasePath(dir, turn, prefix);
            foreach (string ext in CheckpointExtensionsToDelete)
            {
                if (File.Exists(basePath + ext))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool CheckpointAnyFileExistsAnyPrefix(string dir, long turn)
        {
            foreach (string candidatePrefix in AllSavePrefixes)
            {
                if (CheckpointAnyFileExists(dir, turn, candidatePrefix))
                {
                    return true;
                }
            }
            return false;
        }

        private static string NormalizeDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                return null;
            }
            try
            {
                return Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
        }

        public static void LogError(string message, Exception ex)
        {
            try
            {
                MetricsManager.LogError("nullstr_RoleplaySaveSystemOverhaulExtended: " + message, ex);
            }
            catch
            {
                UnityEngine.Debug.LogError("nullstr_RoleplaySaveSystemOverhaulExtended: " + message + " :: " + ex);
            }
        }
    }
}
