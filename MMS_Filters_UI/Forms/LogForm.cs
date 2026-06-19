using ImageServiceLibrary.Models;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
/// <summary>
/// A form that displays a log of image operations in a <see cref="DataGridView"/>.
/// Supports dragging the form by clicking anywhere on it.
/// </summary>
public partial class LogForm : Form {

    /// <summary>
    /// Provides methods for dragging the form by clicking on it.
    /// </summary>
    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();

    /// <summary>
    /// Sends a Windows message to the specified window handle.
    /// </summary>
    /// <param name="hWnd">Handle to the window.</param>
    /// <param name="Msg">Message code.</param>
    /// <param name="wParam">Message parameter.</param>
    /// <param name="lParam">Message parameter.</param>
    /// <returns>Returns a pointer indicating the result of the message.</returns>

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    private DataGridView dgvLogView;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogForm"/> class
    /// and populates it with operation logs.
    /// Enables dragging the form via mouse down.
    /// </summary>
    /// <param name="logs">A read-only list of <see cref="OperationLog"/> items to display in the log view.</param>
    public LogForm(IReadOnlyList<OperationLog> logs) {
        InitializeComponent();

        MouseDown += DragForm;

        InitDataGridView(logs);
    }

    private void DragForm(object? sender, MouseEventArgs e) {
        if (e.Button == MouseButtons.Left) {
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }
    }

    [MemberNotNull(nameof(dgvLogView))]
    private void InitDataGridView(IReadOnlyList<OperationLog> logs) {
        // remove old grid if present
        DataGridView? old = Controls.Find("operationLogGrid", true).FirstOrDefault() as DataGridView;
        if (old != null) {
            Controls.Remove(old);
            old.Dispose();
        }

        var dataGridView = new DataGridView {
            Name = "operationLogGrid",
            Dock = DockStyle.Bottom,
            Margin = Padding.Empty,
            AutoGenerateColumns = true,
            ReadOnly = true,
            MultiSelect = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            Height = (int)(this.ClientSize.Height * 0.90),
            Width = this.ClientSize.Width,
            RowHeadersVisible = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
        };

        // Cell formatting for timestamp and elapsed time
        dataGridView.CellFormatting += (s, e) =>
        {
            var colName = dataGridView.Columns[e.ColumnIndex].Name;
            if (colName == nameof(OperationLog.Timestamp) && e.Value is DateTime dt) {
                e.Value = dt.ToString("dd/MM/yyyy HH:mm");
                e.FormattingApplied = true;
            }
            else if (colName == nameof(OperationLog.Elapsed) && e.Value is TimeSpan ts) {
                e.Value = ts.TotalMilliseconds.ToString("F0");
                e.FormattingApplied = true;
            }
        };

        // Bind the list (so columns get created reliably)
        var bindingList = new BindingList<OperationLog>(logs.ToList());
        dataGridView.DataSource = bindingList;

        // After binding, set headers and column sizing rules
        dataGridView.DataBindingComplete += (s, e) =>
        {
            // safety: ensure columns exist
            if (!dataGridView.Columns.Contains(nameof(OperationLog.Timestamp))) return;

            // Headers
            dataGridView.Columns[nameof(OperationLog.Timestamp)].HeaderText = "Time";
            dataGridView.Columns[nameof(OperationLog.Operation)].HeaderText = "Operation";
            dataGridView.Columns[nameof(OperationLog.Result)].HeaderText = "Result";
            dataGridView.Columns[nameof(OperationLog.Elapsed)].HeaderText = "Elapsed";
            dataGridView.Columns[nameof(OperationLog.Information)].HeaderText = "Information";

            // Let non-description columns size to content
            foreach (DataGridViewColumn col in dataGridView.Columns) {
                if (col.Name == nameof(OperationLog.Information))
                    continue;

                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                col.Resizable = DataGridViewTriState.False;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            // Force resize so AllCells widths are computed
            dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);

            // Cap wide non-description columns if you want (optional)
            const int maxNonDescriptionWidth = 300;
            foreach (DataGridViewColumn col in dataGridView.Columns) {
                if (col.Name == nameof(OperationLog.Information))
                    continue;

                if (col.Width > maxNonDescriptionWidth) {
                    col.Width = maxNonDescriptionWidth;
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                }
            }

            // Make Description take remaining space
            var descCol = dataGridView.Columns[nameof(OperationLog.Information)];
            descCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            descCol.MinimumWidth = 120;
            descCol.Resizable = DataGridViewTriState.False;
            descCol.SortMode = DataGridViewColumnSortMode.NotSortable;

            // Ensure Description is displayed last (optional)
            descCol.DisplayIndex = dataGridView.Columns.Count - 1;
        };

        dataGridView.CellDoubleClick += (s, e) => {
            if (e.RowIndex < 0) return; // ignore header clicks

            var row = dataGridView.Rows[e.RowIndex];
            ShowRowDetails(row);
        };

        Controls.Add(dataGridView);
        dgvLogView = dataGridView;
    }


    private void btnCloseLogForm_Click(object sender, EventArgs e) {
        this.Close();
    }

    private void ShowRowDetails(DataGridViewRow row) {
        var detailsForm = new Form {
            Width = 400,
            Height = 300,
            Text = "Row Details"
        };

        var textBox = new TextBox {
            Multiline = true,
            ReadOnly = true,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Vertical
        };

        // Concatenate cell values
        var sb = new StringBuilder();
        foreach (DataGridViewCell cell in row.Cells) {
            sb.AppendLine($"{dgvLogView.Columns[cell.ColumnIndex].HeaderText}: {cell.Value}");
        }

        textBox.Text = sb.ToString();
        detailsForm.Controls.Add(textBox);
        detailsForm.ShowDialog(); // modal
    }

}
