using System;
using System.Collections.ObjectModel;
using System.Linq;
using PersonalDiaryAvalonia.Models;
using PersonalDiaryAvalonia.Services;

namespace PersonalDiaryAvalonia.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly DiaryStorage _storage = new();
    private DiaryEntry? _selectedEntry;
    private DateTimeOffset _editorDate = DateTimeOffset.Now;
    private string _editorTitle = string.Empty;
    private string _editorText = string.Empty;
    private string _editorMood = "Спокойное";
    private string _editorShortNote = string.Empty;
    private string _searchTitle = string.Empty;
    private string _selectedMoodFilter = "Все";
    private DateTimeOffset? _selectedDateFilter;
    private bool _isEditing;
    private string _statusMessage = "Готово";
    private int _selectedTabIndex;

    public MainWindowViewModel()
    {
        Moods = new ObservableCollection<string>
        {
            "Радостное",
            "Спокойное",
            "Грустное",
            "Злое",
            "Уставшее",
            "Вдохновленное"
        };

        MoodFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Moods));
        Entries = new ObservableCollection<DiaryEntry>(_storage.Load().OrderByDescending(entry => entry.Date));
        FilteredEntries = new ObservableCollection<DiaryEntry>();
        MoodCounts = new ObservableCollection<MoodCount>();

        NewEntryCommand = new RelayCommand(_ => BeginNewEntry());
        SaveEntryCommand = new RelayCommand(_ => SaveEntry(), _ => CanSaveEntry);
        EditEntryCommand = new RelayCommand(_ => BeginEditSelectedEntry(), _ => SelectedEntry is not null);
        DeleteEntryCommand = new RelayCommand(_ => DeleteSelectedEntry(), _ => SelectedEntry is not null);
        ViewEntryCommand = new RelayCommand(_ => ViewSelectedEntry(), _ => SelectedEntry is not null);
        ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
        SortByDateCommand = new RelayCommand(_ => SortByDateDescending());

        RefreshAll();

        if (Entries.Count == 0)
        {
            BeginNewEntry();
        }
        else
        {
            SelectedEntry = Entries.First();
        }
    }

    public ObservableCollection<DiaryEntry> Entries { get; }
    public ObservableCollection<DiaryEntry> FilteredEntries { get; }
    public ObservableCollection<string> Moods { get; }
    public ObservableCollection<string> MoodFilters { get; }
    public ObservableCollection<MoodCount> MoodCounts { get; }

    public RelayCommand NewEntryCommand { get; }
    public RelayCommand SaveEntryCommand { get; }
    public RelayCommand EditEntryCommand { get; }
    public RelayCommand DeleteEntryCommand { get; }
    public RelayCommand ViewEntryCommand { get; }
    public RelayCommand ClearFiltersCommand { get; }
    public RelayCommand SortByDateCommand { get; }

    public DiaryEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (SetProperty(ref _selectedEntry, value))
            {
                EditEntryCommand.RaiseCanExecuteChanged();
                DeleteEntryCommand.RaiseCanExecuteChanged();
                ViewEntryCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(SelectedEntryDateText));
                OnPropertyChanged(nameof(SelectedEntryTitle));
                OnPropertyChanged(nameof(SelectedEntryText));
                OnPropertyChanged(nameof(SelectedEntryMood));
                OnPropertyChanged(nameof(SelectedEntryShortNote));
            }
        }
    }

    public DateTimeOffset EditorDate
    {
        get => _editorDate;
        set => SetProperty(ref _editorDate, value);
    }

    public string EditorTitle
    {
        get => _editorTitle;
        set
        {
            if (SetProperty(ref _editorTitle, value))
            {
                OnPropertyChanged(nameof(CanSaveEntry));
                SaveEntryCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string EditorText
    {
        get => _editorText;
        set
        {
            if (SetProperty(ref _editorText, value))
            {
                OnPropertyChanged(nameof(CanSaveEntry));
                SaveEntryCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string EditorMood
    {
        get => _editorMood;
        set => SetProperty(ref _editorMood, value);
    }

    public string EditorShortNote
    {
        get => _editorShortNote;
        set => SetProperty(ref _editorShortNote, value);
    }

    public string SearchTitle
    {
        get => _searchTitle;
        set
        {
            if (SetProperty(ref _searchTitle, value))
            {
                RefreshFilteredEntries();
            }
        }
    }

    public string SelectedMoodFilter
    {
        get => _selectedMoodFilter;
        set
        {
            if (SetProperty(ref _selectedMoodFilter, value))
            {
                RefreshFilteredEntries();
            }
        }
    }

    public DateTimeOffset? SelectedDateFilter
    {
        get => _selectedDateFilter;
        set
        {
            if (SetProperty(ref _selectedDateFilter, value))
            {
                RefreshFilteredEntries();
            }
        }
    }

    public bool IsEditing
    {
        get => _isEditing;
        set => SetProperty(ref _isEditing, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set => SetProperty(ref _selectedTabIndex, value);
    }

    public int TotalEntries => Entries.Count;
    public string LastCreatedEntryText => Entries.OrderByDescending(entry => entry.CreatedAt).FirstOrDefault()?.Title ?? "Записей пока нет";
    public bool CanSaveEntry => !string.IsNullOrWhiteSpace(EditorTitle) && !string.IsNullOrWhiteSpace(EditorText);
    public string SelectedEntryDateText => SelectedEntry?.Date.ToString("dd.MM.yyyy") ?? string.Empty;
    public string SelectedEntryTitle => SelectedEntry?.Title ?? "Выберите запись";
    public string SelectedEntryText => SelectedEntry?.Text ?? string.Empty;
    public string SelectedEntryMood => SelectedEntry?.Mood ?? string.Empty;
    public string SelectedEntryShortNote => SelectedEntry?.ShortNote ?? string.Empty;

    private void BeginNewEntry()
    {
        IsEditing = false;
        EditorDate = DateTimeOffset.Now;
        EditorTitle = string.Empty;
        EditorText = string.Empty;
        EditorMood = Moods.Contains("Спокойное") ? "Спокойное" : Moods.First();
        EditorShortNote = string.Empty;
        StatusMessage = "Новая запись";
        SelectedTabIndex = 1;
        SaveEntryCommand.RaiseCanExecuteChanged();
    }

    private void BeginEditSelectedEntry()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        IsEditing = true;
        EditorDate = new DateTimeOffset(SelectedEntry.Date);
        EditorTitle = SelectedEntry.Title;
        EditorText = SelectedEntry.Text;
        EditorMood = SelectedEntry.Mood;
        EditorShortNote = SelectedEntry.ShortNote;
        StatusMessage = "Редактирование записи";
        SelectedTabIndex = 1;
        SaveEntryCommand.RaiseCanExecuteChanged();
    }

    private void SaveEntry()
    {
        if (!CanSaveEntry)
        {
            StatusMessage = "Заполните заголовок и текст записи";
            return;
        }

        if (IsEditing && SelectedEntry is not null)
        {
            SelectedEntry.Date = EditorDate.DateTime.Date;
            SelectedEntry.Title = EditorTitle.Trim();
            SelectedEntry.Text = EditorText.Trim();
            SelectedEntry.Mood = EditorMood;
            SelectedEntry.ShortNote = EditorShortNote.Trim();
            NotifySelectedEntryProperties();
            StatusMessage = "Запись обновлена";
        }
        else
        {
            var entry = new DiaryEntry
            {
                Date = EditorDate.DateTime.Date,
                Title = EditorTitle.Trim(),
                Text = EditorText.Trim(),
                Mood = EditorMood,
                ShortNote = EditorShortNote.Trim(),
                CreatedAt = DateTime.Now
            };

            Entries.Add(entry);
            SelectedEntry = entry;
            StatusMessage = "Запись добавлена";
        }

        SaveAndRefresh();
        SortByDateDescending();
        SelectedTabIndex = 0;
    }

    private void DeleteSelectedEntry()
    {
        if (SelectedEntry is null)
        {
            return;
        }

        var removedTitle = SelectedEntry.Title;
        Entries.Remove(SelectedEntry);
        SelectedEntry = Entries.FirstOrDefault();
        StatusMessage = $"Удалена запись: {removedTitle}";
        SaveAndRefresh();
    }

    private void ViewSelectedEntry()
    {
        if (SelectedEntry is not null)
        {
            SelectedTabIndex = 2;
        }
    }

    private void ClearFilters()
    {
        SearchTitle = string.Empty;
        SelectedMoodFilter = "Все";
        SelectedDateFilter = null;
        RefreshFilteredEntries();
    }

    private void SortByDateDescending()
    {
        var ordered = Entries.OrderByDescending(entry => entry.Date).ThenByDescending(entry => entry.CreatedAt).ToList();
        Entries.Clear();

        foreach (var entry in ordered)
        {
            Entries.Add(entry);
        }

        RefreshFilteredEntries();
    }

    private void SaveAndRefresh()
    {
        _storage.Save(Entries.OrderByDescending(entry => entry.Date));
        RefreshAll();
    }

    private void RefreshAll()
    {
        RefreshFilteredEntries();
        RefreshMoodCounts();
        OnPropertyChanged(nameof(TotalEntries));
        OnPropertyChanged(nameof(LastCreatedEntryText));
        NotifySelectedEntryProperties();
    }

    private void NotifySelectedEntryProperties()
    {
        OnPropertyChanged(nameof(SelectedEntryDateText));
        OnPropertyChanged(nameof(SelectedEntryTitle));
        OnPropertyChanged(nameof(SelectedEntryText));
        OnPropertyChanged(nameof(SelectedEntryMood));
        OnPropertyChanged(nameof(SelectedEntryShortNote));
    }

    private void RefreshFilteredEntries()
    {
        var filtered = Entries.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(SearchTitle))
        {
            filtered = filtered.Where(entry => entry.Title.Contains(SearchTitle, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(SelectedMoodFilter) && SelectedMoodFilter != "Все")
        {
            filtered = filtered.Where(entry => entry.Mood == SelectedMoodFilter);
        }

        if (SelectedDateFilter is not null)
        {
            var selectedDate = SelectedDateFilter.Value.Date;
            filtered = filtered.Where(entry => entry.Date.Date == selectedDate);
        }

        FilteredEntries.Clear();
        foreach (var entry in filtered.OrderByDescending(entry => entry.Date).ThenByDescending(entry => entry.CreatedAt))
        {
            FilteredEntries.Add(entry);
        }
    }

    private void RefreshMoodCounts()
    {
        MoodCounts.Clear();

        foreach (var mood in Moods)
        {
            MoodCounts.Add(new MoodCount
            {
                Mood = mood,
                Count = Entries.Count(entry => entry.Mood == mood)
            });
        }
    }
}
