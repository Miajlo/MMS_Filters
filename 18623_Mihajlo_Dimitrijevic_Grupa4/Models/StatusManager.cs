using ImageServiceLibrary.Models;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public class StatusManager {
    private readonly Form _form;
    private readonly StatusStrip _statusStrip;
    private readonly ToolStripStatusLabel _labelPrefix;
    private readonly ToolStripStatusLabel _lblOperationInfoText;

    private readonly Queue<OperationLog> _queue = new();
    private readonly List<OperationLog> _history = new();
    private readonly int _defaultDurationMs;
    private volatile bool _processing;
    public bool SaveLogs { get; set; }
    private const string DEFAULT_INFO_TEXT = "CLICK FOR MORE INFORMATION";

    public StatusManager(Form form, int defaultDurationMs = 1000) {
        _form = form ?? throw new ArgumentNullException(nameof(form));
        _defaultDurationMs = defaultDurationMs;

        // Create and configure strip and labels
        _statusStrip = new StatusStrip { Dock = DockStyle.Bottom, Visible = true };
        _labelPrefix = new ToolStripStatusLabel { Text = "INFO:" };
        _lblOperationInfoText = new ToolStripStatusLabel {
            Spring = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = DEFAULT_INFO_TEXT,
            ForeColor = Color.Black,            
        };

        _lblOperationInfoText.Click += (sender, e) =>
        {
            // Create the form with current history
            var logForm = new LogForm(_history);

            // Optionally show as dialog
            logForm.StartPosition = FormStartPosition.CenterParent;
            logForm.ShowDialog(_form); // or .Show() if you want it non-modal
        };

        _statusStrip.Items.Add(_labelPrefix);
        _statusStrip.Items.Add(_lblOperationInfoText);

        _form.Controls.Add(_statusStrip);
    }

    public IReadOnlyList<OperationLog> LogHistory => _history.AsReadOnly();

    public void Enqueue(OperationLog log, int? durationMs = null) {
        lock (_queue) {
            _queue.Enqueue(log);
            _history.Add(log);

            if (!_processing) {
                _processing = true;
                _ = ProcessQueueAsync(durationMs ?? _defaultDurationMs);
            }
        }
    }

    private async Task ProcessQueueAsync(int durationMs) {
        while (true) {
            OperationLog log;
            lock (_queue) {
                if (_queue.Count == 0) {
                    _processing = false;
                    return;
                }
                log = _queue.Dequeue();
            }

            UpdateStatus(log);

            await Task.Delay(durationMs).ConfigureAwait(true);

            ClearStatus();
        }
    }

    private void UpdateStatus(OperationLog log) {
        void action() {
            _labelPrefix.Text = "INFO:";
            _lblOperationInfoText.Text = $"{log.Operation} ELAPSED [{log.Elapsed}] ms";
            (_lblOperationInfoText.BackColor, _lblOperationInfoText.ForeColor) = GetColors(log.Result);
            _statusStrip.Visible = true;
        }

        if (_form.IsHandleCreated && !_form.IsDisposed) {
            if (_form.InvokeRequired) _form.BeginInvoke((Action)action);
            else action();
        }
    }

    private void ClearStatus() {
        if (_form.IsHandleCreated && !_form.IsDisposed) {
            void action() {
                _lblOperationInfoText.Text = DEFAULT_INFO_TEXT;
                _lblOperationInfoText.BackColor = Color.White;
                _statusStrip.BackColor = Color.White; // idle color
                _labelPrefix.ForeColor = Color.Black;
                _lblOperationInfoText.ForeColor = Color.Black;
            }

            if (_form.InvokeRequired) _form.BeginInvoke((Action)action);
            else action();
        }
    }



    private static (Color Back, Color Fore) GetColors(Result result) => result switch {
        Result.SUCCESS => (Color.FromArgb(40, 167, 69), Color.White),
        Result.WARNING => (Color.FromArgb(255, 193, 7), Color.Black),
        Result.ERROR => (Color.FromArgb(220, 53, 69), Color.White),
        _ => (Color.Gray, Color.White)
    };

    public void AddToHistory(OperationLog log) {
        lock (_history) {
            _history.Add(log);
        }
    }

    public void AddToHistory(IEnumerable<OperationLog> logs) {
        if (logs == null) return;
        lock (_history) {
            _history.AddRange(logs);
        }
    }
    //TODO add info on avrage times and such
    public void SaveLogsToJson() {
        try {
            var logsDirectory = 
            Path.Combine(Environment.GetFolderPath(
                         Environment.SpecialFolder.ApplicationData),
                         "18623_Mihajlo_Dimitrijevic_Grupa4");

            // Check if directory exists, create if it doesn't
            if (!Directory.Exists(logsDirectory)) {
                Directory.CreateDirectory(logsDirectory);
            }

            var fileName = $"operation_logs_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            var filePath = Path.Combine(logsDirectory, fileName);

            var dataToSave = new {
                Stats = CreateStatsFromHistory(_history),
                History = _history
            };

            var json = JsonSerializer.Serialize(dataToSave, new JsonSerializerOptions {
                WriteIndented = true,
                Converters = { new JsonStringEnumConverter() }
            });

            File.WriteAllText(filePath, json);
        }
        catch (Exception ex) {
            // Handle logging errors silently or show a brief message
            System.Diagnostics.Debug.WriteLine($"Failed to save logs: {ex.Message}");
        }
    }

    public static List<OperationTypeInfo> CreateStatsFromHistory(IReadOnlyList<OperationLog> logs) {
        // Dictionary to accumulate stats per operation type
        var stats = new Dictionary<AppOperation, (double Min, double Max, double Sum, int Count, int Success, int Warning, int Error)>();

        foreach (var log in logs) {
            if (!stats.TryGetValue(log.Operation, out var entry)) {
                // First occurrence
                stats[log.Operation] = (
                    Min: log.Elapsed,
                    Max: log.Elapsed,
                    Sum: log.Elapsed,
                    Count: 1,
                    Success: log.Result == Result.SUCCESS ? 1 : 0,
                    Warning: log.Result == Result.WARNING ? 1 : 0,
                    Error: log.Result == Result.ERROR ? 1 : 0
                );
            }
            else {
                // Update min, max, sum, count, and result counters
                stats[log.Operation] = (
                    Min: Math.Min(entry.Min, log.Elapsed),
                    Max: Math.Max(entry.Max, log.Elapsed),
                    Sum: entry.Sum + log.Elapsed,
                    Count: entry.Count + 1,
                    Success: entry.Success + (log.Result == Result.SUCCESS ? 1 : 0),
                    Warning: entry.Warning + (log.Result == Result.WARNING ? 1 : 0),
                    Error: entry.Error + (log.Result == Result.ERROR ? 1 : 0)
                );
            }
        }

        // Convert dictionary to list of OperationTypeInfo
        var result = stats.Select(kvp => new OperationTypeInfo(
            OperationType: kvp.Key,
            MinDuration: kvp.Value.Min,
            AvrageDuration: kvp.Value.Sum / kvp.Value.Count,
            MaxDuration: kvp.Value.Max,
            OperationCount: kvp.Value.Count,
            SuccessCount: kvp.Value.Success,
            WarningCount: kvp.Value.Warning,
            ErrorCount: kvp.Value.Error
        )).ToList();

        return result;
    }
}