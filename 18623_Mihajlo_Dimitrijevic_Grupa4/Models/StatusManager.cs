using ImageServiceLibrary.Models;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;

/// <summary>
/// Manages the display of operation statuses in a Windows Forms application.
/// Handles queuing messages, updating a status strip, and maintaining a history of operations.
/// Also supports saving logs to JSON for later analysis.
/// </summary>
public class StatusManager {
    private const string DEFAULT_INFO_TEXT = "CLICK FOR MORE INFORMATION";
    
    private readonly Form _form;
    private readonly StatusStrip _statusStrip;
    private readonly ToolStripStatusLabel _labelPrefix;
    private readonly ToolStripStatusLabel _lblOperationInfoText;

    private readonly Queue<OperationLog> _queue = new();
    private readonly List<OperationLog> _history = new();
    private readonly int _defaultDurationMs;
    private volatile bool _processing;
    /// <summary>
    /// Indicates whether operation logs should be saved when added.
    /// </summary>
    public bool SaveLogs { get; set; }

    /// <summary>
    /// Returns a read-only list of <see cref="OperationLog"/> entries.
    /// The returned <see cref="IReadOnlyList{T}"/> guarantees that the consumer
    /// cannot modify the underlying collection of logged operations.
    /// </summary>
    public IReadOnlyList<OperationLog> LogHistory => _history.AsReadOnly();


    /// <summary>
    /// Initializes a new instance of <see cref="StatusManager"/> with the given form and default display duration.
    /// </summary>
    /// <param name="form">The Windows Form where the status strip will be displayed.</param>
    /// <param name="defaultDurationMs">Default duration in milliseconds to display each status message (default is 1000ms).</param>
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

    /// <summary>
    /// Adds an operation log to the queue for display and appends it to the history.
    /// </summary>
    /// <param name="log">The operation log to enqueue.</param>
    /// <param name="durationMs">Optional duration in milliseconds to display this log. Defaults to the manager's default duration.</param>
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

    /// <summary>
    /// Processes the queued <see cref="OperationLog"/> entries asynchronously.
    /// Each log is displayed in the status strip for the specified duration
    /// before being cleared. The method continues until the queue is empty.
    /// </summary>
    /// <param name="durationMs">
    /// Duration in milliseconds to display each log entry in the status strip.
    /// </param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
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

    /// <summary>
    /// Clears the status strip display, resetting text and colors to the default idle state.
    /// </summary>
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

    /// <summary>
    /// Returns a tuple of background and foreground <see cref="Color"/> values
    /// corresponding to the specified <see cref="Result"/> type.
    /// </summary>
    /// <param name="result">The <see cref="Result"/> to get colors for.</param>
    /// <returns>
    /// A tuple where <c>Back</c> is the background color and <c>Fore</c> is the foreground color.
    /// </returns>
    private static (Color Back, Color Fore) GetColors(Result result) => result switch {
        Result.SUCCESS => (Color.FromArgb(40, 167, 69), Color.White),
        Result.WARNING => (Color.FromArgb(255, 193, 7), Color.Black),
        Result.ERROR => (Color.FromArgb(220, 53, 69), Color.White),
        _ => (Color.Gray, Color.White)
    };

    /// <summary>
    /// Adds a single <see cref="OperationLog"/> to the history without displaying it in the status strip.
    /// </summary>
    /// <param name="log">The operation log to add.</param>
    public void AddToHistory(OperationLog log) {
        lock (_history) {
            _history.Add(log);
        }
    }

    /// <summary>
    /// Adds multiple <see cref="OperationLog"/> entries to the history at once.
    /// </summary>
    /// <param name="logs">The collection of logs to add.</param>
    public void AddToHistory(IEnumerable<OperationLog> logs) {
        if (logs == null) return;
        lock (_history) {
            _history.AddRange(logs);
        }
    }
    //TODO add info on avrage times and such .... I did :)

    /// <summary>
    /// Saves the current log history and summary statistics to a JSON file in the user's Application Data (Roaming) folder.
    /// The log file is created under the following path:
    /// <code>%APPDATA%\18623_Mihajlo_Dimitrijevic_Grupa4\operation_logs_yyyyMMdd_HHmmss.json</code>
    /// </summary>
    public void SaveLogsToJson() {
        try {
            var logsDirectory = 
            Path.Combine(Environment.GetFolderPath(
                         Environment.SpecialFolder.ApplicationData),
                         "18623_Mihajlo_Dimitrijevic_Grupa4");

            // Check if directory exists, create if it doesn't
            if (!Directory.Exists(logsDirectory))
                Directory.CreateDirectory(logsDirectory);
            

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

    /// <summary>
    /// Generates aggregated statistics from a collection of <see cref="OperationLog"/> entries.
    /// For each operation type, computes the minimum, maximum, and average execution time,
    /// as well as counts of results classified as success, warning, or error.
    /// </summary>
    /// <param name="logs">The collection of <see cref="OperationLog"/> entries to analyze.</param>
    /// <returns>
    /// A <see cref="List{T}"/> of <see cref="OperationTypeInfo"/> objects, 
    /// where each item represents a specific operation type and its corresponding statistics:
    /// minimum duration, maximum duration, average duration, total number of occurrences,
    /// and counts of success, warning, and error results.
    /// </returns>
    public static List<OperationTypeInfo> CreateStatsFromHistory(IReadOnlyList<OperationLog> logs) {
        // Dictionary to accumulate stats per operation type
        var stats = new Dictionary<AppOperation, (long Min, long Max, long Sum, int Count, int Success, int Warning, int Error)>();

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