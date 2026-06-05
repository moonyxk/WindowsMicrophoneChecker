using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace WindowsMicrophoneChecker;

public sealed class MainForm : Form
{
    private readonly DataGridView _liveGrid;
    private readonly DataGridView _historyGrid;
    private readonly Label _liveTitle;
    private readonly Label _historyTitle;

    private readonly BindingList<LiveMicUsage> _liveRows = new();
    private readonly BindingList<MicHistoryEntry> _historyRows = new();

    private readonly MicrophoneUsageService _liveService = new();
    private readonly RegistryHistoryService _historyService = new();

    private readonly System.Windows.Forms.Timer _liveTimer;
    private readonly System.Windows.Forms.Timer _historyTimer;

    public MainForm()
    {
        Text = "Windows Mikrofon Checker";
        Width = 1180;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal
        };

        _liveTitle = new Label
        {
            Text = "Live: Prozess -> Physisches Mikrofon",
            Dock = DockStyle.Top,
            Height = 30,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            Font = new System.Drawing.Font("Segoe UI Semibold", 10.5f)
        };

        _historyTitle = new Label
        {
            Text = "Verlauf: CapabilityAccessManager (Registry)",
            Dock = DockStyle.Top,
            Height = 30,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            Font = new System.Drawing.Font("Segoe UI Semibold", 10.5f)
        };

        _liveGrid = CreateGrid();
        _historyGrid = CreateGrid();

        _liveGrid.DataSource = _liveRows;
        _historyGrid.DataSource = _historyRows;

        split.Panel1.Controls.Add(_liveGrid);
        split.Panel1.Controls.Add(_liveTitle);

        split.Panel2.Controls.Add(_historyGrid);
        split.Panel2.Controls.Add(_historyTitle);

        Controls.Add(split);

        _liveTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        _liveTimer.Tick += (_, _) => RefreshLiveData();

        _historyTimer = new System.Windows.Forms.Timer { Interval = 15000 };
        _historyTimer.Tick += (_, _) => RefreshHistoryData();

        Load += (_, _) =>
        {
            split.Panel1MinSize = 220;
            split.Panel2MinSize = 220;
            split.SplitterDistance = Math.Max(240, split.Height / 2);
            RefreshLiveData();
            RefreshHistoryData();
            _liveTimer.Start();
            _historyTimer.Start();
        };

        FormClosed += (_, _) =>
        {
            _liveTimer.Stop();
            _historyTimer.Stop();
            _liveTimer.Dispose();
            _historyTimer.Dispose();
        };
    }

    private static DataGridView CreateGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = true,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false
        };
    }

    private void RefreshLiveData()
    {
        var rows = _liveService.GetLiveMicrophoneUsages();
        _liveRows.Clear();

        foreach (var row in rows)
        {
            _liveRows.Add(row);
        }
    }

    private void RefreshHistoryData()
    {
        var rows = _historyService.ReadMicrophoneHistory();
        _historyRows.Clear();

        foreach (var row in rows)
        {
            _historyRows.Add(row);
        }
    }
}
