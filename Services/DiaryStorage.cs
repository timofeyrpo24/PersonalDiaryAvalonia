using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using PersonalDiaryAvalonia.Models;

namespace PersonalDiaryAvalonia.Services;

public sealed class DiaryStorage
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public DiaryStorage()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appFolder = Path.Combine(appData, "PersonalDiaryAvalonia");
        Directory.CreateDirectory(appFolder);
        _filePath = Path.Combine(appFolder, "diary-entries.json");
    }

    public List<DiaryEntry> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<DiaryEntry>>(json, _jsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Save(IEnumerable<DiaryEntry> entries)
    {
        var json = JsonSerializer.Serialize(entries, _jsonOptions);
        File.WriteAllText(_filePath, json);
    }
}
