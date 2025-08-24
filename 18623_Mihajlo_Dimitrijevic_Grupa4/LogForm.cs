using ImageServiceLibrary.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
public partial class LogForm : Form {
    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    public LogForm(IReadOnlyList<OperationLog> logs) {
        InitializeComponent();

        this.MouseDown += DragForm;

        InitDataGridView(logs);
    }

    private void DragForm(object? sender, MouseEventArgs e) {
        if (e.Button == MouseButtons.Left) {
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }
    }

    public void InitDataGridView(IReadOnlyList<OperationLog> logs) {
        var dataGridView = new DataGridView {
            Dock = DockStyle.Bottom,
            AutoGenerateColumns = true,
            ReadOnly = true, // makes it non-editable
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            Height = (int)(this.ClientSize.Height * 0.9) // 90% of form height
        };

        Controls.Add(dataGridView);

        dataGridView.CellFormatting += (s, e) =>
        {
            if (dataGridView.Columns[e.ColumnIndex].Name == nameof(OperationLog.Timestamp)) {
                if (e.Value is DateTime dt) {
                    e.Value = dt.ToString("dd/MM/yyyy HH:mm"); // 24-hour format
                    e.FormattingApplied = true;
                }
            }
            else if (dataGridView.Columns[e.ColumnIndex].Name == nameof(OperationLog.ElapsedTime)) {
                if (e.Value is TimeSpan ts) {
                    e.Value = ts.TotalMilliseconds.ToString("F0"); // show ms rounded
                    e.FormattingApplied = true;
                }
            }
        };

        // Bind to BindingList
        dataGridView.DataSource = logs;

        // Optional nicer headers
        dataGridView.Columns[nameof(OperationLog.Timestamp)].HeaderText = "Time";
        dataGridView.Columns[nameof(OperationLog.Operation)].HeaderText = "Operation";
        dataGridView.Columns[nameof(OperationLog.Result)].HeaderText = "Result";
        dataGridView.Columns[nameof(OperationLog.ElapsedTime)].HeaderText = "Elapsed";
        dataGridView.Columns[nameof(OperationLog.Description)].HeaderText = "Description";
    }

    private void btnCloseLogForm_Click(object sender, EventArgs e) {
        this.Close();
    }
}
