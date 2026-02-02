using SQLite;
using MicroTracker.Models;
using System.Text.Json;
using CommunityToolkit.Maui.Storage;  // Для Preferences
using System.Text;
using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Core.Extensions;
using Android.Content;
using Android.OS;
using Android.Provider;

namespace MicroTracker.Services;
public class DatabaseService
{
    private SQLiteAsyncConnection _db;
    private const string DbName = "microtracker_v1.db3";
    private bool _initialized;
    private const string LastResetKey = "LastResetDate";

    public DatabaseService()
    {
        var path = Path.Combine(FileSystem.AppDataDirectory, DbName);
        _db = new SQLiteAsyncConnection(path);
    }

    public async Task StoreTasksToBuffer()
    {
        try
        {
            var tasks = await GetActiveTasksAsync();

            if (!tasks.Any())
            {
                // Можно показать уведомление, что нет активных задач
                return;
            }

            // Формируем строку в формате: Название,Цель
            var sb = new StringBuilder();
            foreach (var task in tasks)
            {
                // Заменяем запятые в названии задачи, чтобы не портить формат
                var safeName = task.Title.Replace(",", ";");
                sb.AppendLine($"{safeName}, {task.DailyTarget}");
            }

            var tasksText = sb.ToString().TrimEnd();

            // Копируем в буфер обмена
#if ANDROID || IOS
            await Clipboard.Default.SetTextAsync(tasksText);
#endif

            // Необязательно: можно вернуть текст для отладки
            // return tasksText;
        }
        catch (Exception ex)
        {
            // Логирование ошибки
            Console.WriteLine($"Ошибка при сохранении в буфер: {ex.Message}");
            throw;
        }
    }

    // 2. Метод загрузки задач из буфера обмена
    public async Task LoadTasksFromBuffer()
    {
        try
        {
            // Получаем текст из буфера обмена
#if ANDROID || IOS
            var clipboardText = await Clipboard.Default.GetTextAsync();
#endif

            if (string.IsNullOrWhiteSpace(clipboardText))
            {
                // Можно показать уведомление, что буфер пуст
                return;
            }

            var lines = clipboardText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var importedTasks = new List<TaskItem>();

            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmedLine))
                    continue;

                var parts = trimmedLine.Split(',', 2);
                if (parts.Length != 2)
                {
                    // Пропускаем некорректные строки или можно выбросить исключение
                    continue;
                }

                var name = parts[0].Trim();
                // Восстанавливаем запятые в названии, если они были заменены
                name = name.Replace(";", ",");

                if (!int.TryParse(parts[1].Trim(), out int target))
                {
                    // Если не удалось распарсить число, используем значение по умолчанию
                    target = 10; // или можно пропустить эту строку
                }

                // Создаем новую задачу
                var task = new TaskItem
                {
                    Title = name,
                    DailyTarget = target,
                    IsActive = true,
                };

                importedTasks.Add(task);
            }

            if (importedTasks.Any())
            {
                // Сохраняем все импортированные задачи
                await _db.InsertAllAsync(importedTasks);

                // После добавления задач нужно обновить прогресс на сегодня
                await EnsureDailyProgressForToday();

                // Можно вернуть количество импортированных задач
                // return importedTasks.Count;
            }
        }
        catch (Exception ex)
        {
            // Логирование ошибки
            Console.WriteLine($"Ошибка при загрузке из буфера: {ex.Message}");
            throw;
        }
    }

    public async Task<List<DailyProgress>> GetHistoryAsync(int daysBack)
    {
        var minDate = DateTime.Today.AddDays(-daysBack).ToString("yyyy-MM-dd");

        // ИСПРАВЛЕНИЕ: Используем прямой SQL запрос вместо LINQ с CompareTo
        return await _db.QueryAsync<DailyProgress>(
            "SELECT * FROM DailyProgress WHERE DateStr >= ?", minDate);
    }

    public async Task<int[]> GetHourlyStatsForRangeAsync(int daysBack)
    {
        var minDate = DateTime.Today.AddDays(-daysBack).ToString("yyyy-MM-dd");
        var stats = new int[24];

        // ИСПРАВЛЕНИЕ: Используем прямой SQL запрос вместо LINQ с CompareTo
        var history = await _db.QueryAsync<TimeHistory>(
            "SELECT * FROM TimeHistory WHERE DateKey >= ?", minDate);

        foreach (var day in history)
        {
            if (string.IsNullOrEmpty(day.HourlyDataJson)) continue;

            var dayHours = JsonSerializer.Deserialize<int[]>(day.HourlyDataJson);
            if (dayHours != null)
            {
                for (int i = 0; i < 24; i++) stats[i] += dayHours[i];
            }
        }
        return stats;
    }

    public async Task InitAsync()
    {
        if (_initialized) return;
        _initialized = true;

        await _db.CreateTableAsync<TaskItem>();
        await _db.CreateTableAsync<DailyProgress>();
        await _db.CreateTableAsync<TimeHistory>();

        await _db.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UQ_TaskDate ON DailyProgress(TaskId, DateStr)");

        await CheckAndResetDay();
    }

    // 1. Измененный метод сохранения задачи
    public async Task SaveTaskAsync(TaskItem item)
    {
        await _db.InsertOrReplaceAsync(item);
        // Вместо CheckAndResetDay вызываем принудительную синхронизацию задач на сегодня
        await EnsureDailyProgressForToday();
    }

    // 2. Логика сброса дня (вызывается при старте)
    public async Task CheckAndResetDay()
    {
        var todayStr = DateTime.Today.ToString("yyyy-MM-dd");
        var lastReset = Preferences.Get(LastResetKey, string.Empty);

        // Если день сменился, сбрасываем флаг, чтобы EnsureDailyProgressForToday создал новые записи
        if (lastReset != todayStr)
        {
            // Здесь можно добавить логику архивации, если нужно
            Preferences.Set(LastResetKey, todayStr);
        }

        // В любом случае проверяем, есть ли записи для активных задач на сегодня
        await EnsureDailyProgressForToday();
    }

    // 3. НОВЫЙ МЕТОД: Создает записи DailyProgress для активных задач, если их нет
    public async Task EnsureDailyProgressForToday()
    {
        var todayStr = DateTime.Today.ToString("yyyy-MM-dd");

        // Получаем все активные задачи
        var activeTasks = await GetActiveTasksAsync();
        if (!activeTasks.Any()) return;

        // Получаем уже существующие записи прогресса на сегодня
        var existingToday = await _db.QueryAsync<DailyProgress>(
            "SELECT * FROM DailyProgress WHERE DateStr = ?", todayStr);

        var existingIds = existingToday.Select(p => p.TaskId).ToHashSet();

        // Ищем задачи, для которых нет записи на сегодня
        var toInsert = activeTasks
            .Where(t => !existingIds.Contains(t.Id))
            .Select(t => new DailyProgress
            {
                TaskId = t.Id,
                TargetForToday = t.DailyTarget,
                DateStr = todayStr,
                CurrentCount = 0
            }).ToList();

        if (toInsert.Any())
        {
            await _db.InsertAllAsync(toInsert);
        }
    }

    public async Task UpdateAllTargetsFromTasksAsync()
    {
        // Получаем все задачи с их текущими таргетами
        var allTasks = await _db.QueryAsync<TaskItem>("SELECT Id, DailyTarget FROM TaskItem");

        if (!allTasks.Any()) return;

        // Создаем словарь для быстрого поиска таргетов по ID задачи
        var taskTargets = allTasks.ToDictionary(t => t.Id, t => t.DailyTarget);

        // Получаем все записи DailyProgress
        var allProgress = await _db.Table<DailyProgress>().ToListAsync();

        var toUpdate = new List<DailyProgress>();

        foreach (var progress in allProgress)
        {
            // Проверяем, есть ли задача для этого прогресса
            if (taskTargets.TryGetValue(progress.TaskId, out int currentTarget))
            {
                // Если таргет изменился, обновляем запись
                if (progress.TargetForToday != currentTarget)
                {
                    progress.TargetForToday = currentTarget;
                    toUpdate.Add(progress);
                }
            }
        }

        // Массово обновляем измененные записи
        if (toUpdate.Any())
        {
            await _db.UpdateAllAsync(toUpdate);
        }
    }

    public async Task<DailyProgress> GetRandomTaskAsync()
    {
        await InitAsync();
        var all = await _db.Table<DailyProgress>().ToListAsync();
        if (!all.Any()) return null;
        var pending = all.Where(x => x.CurrentCount < x.TargetForToday).ToList();
        var candidates = pending.Any() ? pending : all;
        var rnd = new Random();
        return candidates[rnd.Next(candidates.Count)];
    }

    public async Task<DailyProgress> GetTaskProgress(Guid taskId) =>
        await _db.Table<DailyProgress>().Where(p => p.TaskId == taskId).FirstOrDefaultAsync();

    public async Task<TaskItem> GetTaskInfoAsync(Guid id) =>
        await _db.FindAsync<TaskItem>(id.ToString());  // FindAsync использует string для Guid

    public async Task IncrementProgressAsync(DailyProgress progress)
    {
        progress.CurrentCount++;
        await _db.UpdateAsync(progress);
        await LogTimeActivity();
    }

    private async Task LogTimeActivity()
    {
        var key = DateTime.Today.ToString("yyyy-MM-dd");
        var hour = DateTime.Now.Hour;
        var record = await _db.FindAsync<TimeHistory>(key);
        int[] hours = new int[24];
        if (record != null)
            hours = JsonSerializer.Deserialize<int[]>(record.HourlyDataJson) ?? new int[24];
        else
            record = new TimeHistory { DateKey = key };
        hours[hour]++;
        record.HourlyDataJson = JsonSerializer.Serialize(hours);
        await _db.InsertOrReplaceAsync(record);
    }

    public async Task<(int current, int total)> GetTotalStatsAsync()
    {
        var all = await GetDailyProgressAsync();
        return (all.Sum(x => x.CurrentCount), all.Sum(x => x.TargetForToday));
    }

    public async Task<int[]> GetHourlyStatsLast30Days()
    {
        var stats = new int[24];
        var history = await _db.Table<TimeHistory>().ToListAsync();
        foreach (var day in history)
        {
            var dayHours = JsonSerializer.Deserialize<int[]>(day.HourlyDataJson);
            for (int i = 0; i < 24; i++) stats[i] += dayHours[i];
        }
        return stats;
    }

    public async Task<List<TaskItem>> GetActiveTasksAsync() =>
        await _db.QueryAsync<TaskItem>("SELECT * FROM TaskItem WHERE IsActive = 1");

    public async Task SoftDeleteTaskAsync(Guid id)
    {
        var item = await _db.FindAsync<TaskItem>(id.ToString());
        if (item != null)
        {
            item.IsActive = false;
            await _db.UpdateAsync(item);

            // Удаляем DailyProgress за сегодня (остальные остаются как история)
            await _db.ExecuteAsync("DELETE FROM DailyProgress WHERE TaskId = ? AND DateStr = ?", id, DateTime.Today.ToString("yyyy-MM-dd"));
        }
    }

    public async Task CleanUpAsync()
    {
        await _db.ExecuteAsync("DELETE FROM TaskItem WHERE IsActive = 0");

        await _db.ExecuteAsync(@"
            DELETE FROM DailyProgress
            WHERE TaskId NOT IN (SELECT Id FROM TaskItem)
        ");
    }

    #region Экспорт/импорт файлов

    /// <summary>
    /// Экспортирует .db3 файл в папку Загрузки (Android)
    /// </summary>
    public async Task<bool> ExportDatabaseToDownloadsAsync()
    {
        try
        {
            await _db.CloseAsync();
            _initialized = false;

            var sourcePath = Path.Combine(FileSystem.AppDataDirectory, DbName);
            if (!File.Exists(sourcePath))
                return false;

            var filename = $"microtracker_{DateTime.Now:yyyyMMdd_HHmmss}.db3";
            var success = await SaveFileToDownloadsAndroidAsync(sourcePath, filename);

            _db = new SQLiteAsyncConnection(sourcePath);
            _initialized = true;

            return success;
        }
        catch
        {
            // Восстанавливаем соединение при ошибке
            var path = Path.Combine(FileSystem.AppDataDirectory, DbName);
            _db = new SQLiteAsyncConnection(path);
            _initialized = true;
            throw;
        }

        throw new PlatformNotSupportedException();

    }

    private async Task<bool> SaveFileToDownloadsAndroidAsync(string sourcePath, string displayName)
    {
        var context = Platform.AppContext;
        var bytes = await File.ReadAllBytesAsync(sourcePath);

        if (OperatingSystem.IsAndroidVersionAtLeast(29)) // Android 10+
        {
            var values = new ContentValues();
            values.Put(MediaStore.Downloads.InterfaceConsts.DisplayName, displayName);
            values.Put(MediaStore.Downloads.InterfaceConsts.MimeType, "application/x-sqlite3");
            values.Put(MediaStore.Downloads.InterfaceConsts.RelativePath, Android.OS.Environment.DirectoryDownloads);

            using var resolver = context.ContentResolver;
            using var uri = resolver.Insert(MediaStore.Downloads.ExternalContentUri, values);
            if (uri == null) return false;

            using var stream = resolver.OpenOutputStream(uri);
            if (stream == null) return false;

            await stream.WriteAsync(bytes, 0, bytes.Length);
            return true;
        }
        else // Android 9 и ниже
        {
            var downloadsDir = Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryDownloads);
            if (downloadsDir == null) return false;

            var targetPath = Path.Combine(downloadsDir.AbsolutePath, displayName);
            await File.WriteAllBytesAsync(targetPath, bytes);

            // Уведомляем систему о новом файле
            var fileUri = Android.Net.Uri.FromFile(new Java.IO.File(targetPath));
            context.SendBroadcast(new Intent(Intent.ActionMediaScannerScanFile, fileUri));
            return true;
        }
    }

    /// <summary>
    /// Импортирует .db3 файл из выбранного пользователем файла
    /// </summary>
    public async Task<bool> ImportDatabaseFromFileAsync()
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[] { ".db3" } }
                }),
                PickerTitle = "Выберите файл базы данных (.db3)"
            });

            if (result == null) return false;

            await _db.CloseAsync();
            _initialized = false;

            var currentPath = Path.Combine(FileSystem.AppDataDirectory, DbName);
            var backupPath = currentPath + ".bak";

            // Резервная копия
            if (File.Exists(currentPath))
                File.Move(currentPath, backupPath);

            try
            {
                // Копируем новый файл
                using var src = await result.OpenReadAsync();
                using var dst = File.Create(currentPath);
                await src.CopyToAsync(dst);

                // Проверка целостности
                var testConn = new SQLiteAsyncConnection(currentPath);
                await testConn.ExecuteScalarAsync<string>("PRAGMA quick_check;");
                await testConn.CloseAsync();

                _db = new SQLiteAsyncConnection(currentPath);
                _initialized = true;

                if (File.Exists(backupPath)) File.Delete(backupPath);
                
                return true;
            }
            catch
            {
                // Откат при ошибке
                if (File.Exists(backupPath))
                {
                    if (File.Exists(currentPath)) File.Delete(currentPath);
                    File.Move(backupPath, currentPath);
                }
                throw;
            }
        }
        catch
        {
            throw;
        }
    }

    #endregion

    public async Task<List<DailyProgress>> GetDailyProgressAsync() =>
        await _db.Table<DailyProgress>().ToListAsync();
}