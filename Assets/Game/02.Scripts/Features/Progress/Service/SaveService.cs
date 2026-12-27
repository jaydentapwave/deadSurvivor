using System;
using System.IO;
using UnityEngine;

public enum SaveResult
{
    Saved,
    SaveFailed,
    ReloadedExisting
}

public sealed class SaveService
{
    private readonly ISaveFileSystem _files;
    private readonly string _directory;
    private string FilePath => Path.Combine(_directory, "progress.json");
    public string FirstAccessDirectory { get; private set; }
    public bool CanSave { get; private set; } = true;

    public SaveService(ISaveFileSystem files, string directory)
    {
        _files = files;
        _directory = directory;
    }

    public static string DefaultDirectory()
    {
#if UNITY_EDITOR
        var path = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (path.Length > 0)
        {
            GameLogger.LogWarning($"[SaveService] save override: {path}");
            return path;
        }

#endif
        return Path.Combine(Application.persistentDataPath, "save");
    }

    public bool TryPreview(out SaveData stored)
    {
        FirstAccessDirectory ??= _directory;
        stored = null;
        try
        {
            stored = JsonUtility.FromJson<SaveData>(_files.Read(FilePath));
            return stored?.version == 1;
        }
        catch (FileNotFoundException) { return true; }
        catch (DirectoryNotFoundException) { return true; }
        catch (Exception error) when (IsFileError(error) || error is ArgumentException) { return false; }
    }

    public SaveData Load()
    {
        FirstAccessDirectory ??= _directory;
        try
        {
            if (_files.Exists(FilePath + ".tmp"))
            {
                _files.Delete(FilePath + ".tmp");
            }

            string contents = _files.Read(FilePath);
            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(contents);
            }
            catch (ArgumentException)
            {
                data = null;
            }

            if (data == null || data.version != 1)
            {
                string stem = Path.Combine(_directory, $"progress.bad-{DateTime.Now:yyyyMMdd-HHmmss}");
                string backup = stem + ".json";
                for (int index = 1; _files.Exists(backup); index++)
                {
                    backup = $"{stem}-{index}.json";
                }

                _files.Move(FilePath, backup);
                GameLogger.LogWarning($"[SaveService] 손상된 저장 파일 보관 {backup}");
                data = null;
            }

            CanSave = true;
            return data;
        }
        catch (FileNotFoundException)
        {
            CanSave = true;
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            CanSave = true;
            return null;
        }
        catch (Exception error)when (IsFileError(error))
        {
            CanSave = false;
            GameLogger.LogError($"[SaveService] 읽기 실패 {error.Message}");
            return null;
        }
    }

    public SaveResult TrySave(SaveData snapshot, out SaveData reloaded)
    {
        reloaded = null;
        if (!CanSave)
        {
            reloaded = Load();
            if (!CanSave)
            {
                return SaveResult.SaveFailed;
            }

            if (reloaded != null)
            {
                return SaveResult.ReloadedExisting;
            }
        }

        FirstAccessDirectory ??= _directory;
        string temporary = FilePath + ".tmp";
        try
        {
            _files.CreateDirectory(_directory);
            _files.Write(temporary, JsonUtility.ToJson(snapshot));
            if (_files.Exists(FilePath))
            {
                _files.Replace(temporary, FilePath);
            }
            else
            {
                _files.Move(temporary, FilePath);
            }

            return SaveResult.Saved;
        }
        catch (Exception error)when (IsFileError(error))
        {
            GameLogger.LogError($"[SaveService] 저장 실패 {error.Message}");
            try
            {
                if (_files.Exists(temporary))
                {
                    _files.Delete(temporary);
                }
            }
            catch (Exception cleanup)when (IsFileError(cleanup))
            {
                GameLogger.LogWarning($"[SaveService] 임시 파일 정리 실패 {cleanup.Message}");
            }

            return SaveResult.SaveFailed;
        }
    }

    private static bool IsFileError(Exception error) => error is IOException || error is UnauthorizedAccessException;
}
