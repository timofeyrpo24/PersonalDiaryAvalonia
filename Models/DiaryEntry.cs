using System;

namespace PersonalDiaryAvalonia.Models;

public sealed class DiaryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Date { get; set; } = DateTime.Today;
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Mood { get; set; } = "Спокойное";
    public string ShortNote { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
