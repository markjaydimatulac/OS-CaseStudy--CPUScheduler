
Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports System.Collections.Generic
Imports System.Linq

Public Class Form1
    Inherits System.Windows.Forms.Form

    ' ─────────────────────────────────────────────
    ' DATA STRUCTURES
    ' ─────────────────────────────────────────────

    Public Structure ProcessInfo
        Dim id As String
        Dim arrivalTime As Integer
        Dim burstTime As Integer
        Dim priority As Integer
        Dim remainingTime As Integer
        Dim completionTime As Integer
        Dim turnaroundTime As Integer
        Dim waitingTime As Integer
    End Structure

    Public Structure GanttSegment
        Dim processId As String
        Dim startTime As Integer
        Dim endTime As Integer
        Dim color As Color
    End Structure

    ' Process color palette
    Private ReadOnly ProcColors() As Color = {
        Color.FromArgb(83, 74, 183),
        Color.FromArgb(15, 110, 86),
        Color.FromArgb(153, 60, 29),
        Color.FromArgb(153, 53, 86),
        Color.FromArgb(24, 95, 165),
        Color.FromArgb(59, 109, 17),
        Color.FromArgb(186, 117, 23),
        Color.FromArgb(163, 45, 45)
    }
    Private ReadOnly IdleColor As Color = Color.FromArgb(120, 120, 116)

    ' State variables
    Private currentGantt As New List(Of GanttSegment)
    Private currentResults() As ProcessInfo
    Private numProcesses As Integer = 3

    ' UI Control references
    Private pnlInput As Panel
    Private pnlOutput As Panel
    Private WithEvents dgvProcesses As DataGridView
    Private WithEvents cmbAlgorithm As ComboBox
    Private nudProcesses As NumericUpDown
    Private nudQuantum As NumericUpDown
    Private lblAlgoDesc As Label
    Private pnlGantt As Panel
    Private dgvResults As DataGridView
    Private lblAvgWT As Label
    Private lblAvgTAT As Label
    Private lblAlgoTitle As Label

    ' ─────────────────────────────────────────────
    ' CONSTRUCTOR
    ' ─────────────────────────────────────────────
    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub InitializeComponent()
        Me.SuspendLayout()
        Me.Text = "CPU Scheduling Simulator"
        Me.BackColor = Color.FromArgb(18, 18, 24)
        Me.ForeColor = Color.White
        Me.Size = New Size(1100, 820)
        Me.MinimumSize = New Size(900, 700)
        Me.Font = New Font("Segoe UI", 9)
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.ResumeLayout(False)
    End Sub

    ' ─────────────────────────────────────────────
    ' FORM LOAD EVENT
    ' ─────────────────────────────────────────────
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        BuildUI()
        BuildProcessTable(3)
    End Sub

    ' ─────────────────────────────────────────────
    ' UI BUILDER
    ' ─────────────────────────────────────────────
    Private Sub BuildUI()

        ' ══ LEFT PANEL (Inputs) ══════════════════════════════
        pnlInput = New Panel()
        pnlInput.BackColor = Color.FromArgb(26, 26, 36)
        pnlInput.Dock = DockStyle.Left
        pnlInput.Width = 345
        pnlInput.Padding = New Padding(16)

        ' Title label
        Dim lblTitle As New Label()
        lblTitle.Text = "CPU Scheduling Simulator"
        lblTitle.ForeColor = Color.FromArgb(160, 150, 255)
        lblTitle.Font = New Font("Segoe UI", 12, FontStyle.Bold)
        lblTitle.AutoSize = False
        lblTitle.Width = 310
        lblTitle.Height = 30
        lblTitle.Location = New Point(16, 16)

        ' Number of processes label
        Dim lblN As New Label()
        lblN.Text = "Number of Processes (min 3):"
        lblN.ForeColor = Color.FromArgb(170, 170, 185)
        lblN.AutoSize = True
        lblN.Location = New Point(16, 60)

        ' NumericUpDown for process count
        nudProcesses = New NumericUpDown()
        nudProcesses.Minimum = 3
        nudProcesses.Maximum = 8
        nudProcesses.Value = 3
        nudProcesses.Location = New Point(16, 82)
        nudProcesses.Width = 70
        nudProcesses.BackColor = Color.FromArgb(36, 36, 50)
        nudProcesses.ForeColor = Color.White

        ' Set button
        Dim btnSetProc As New Button()
        btnSetProc.Text = "Set"
        btnSetProc.Location = New Point(100, 80)
        btnSetProc.Width = 55
        btnSetProc.Height = 27
        btnSetProc.BackColor = Color.FromArgb(83, 74, 183)
        btnSetProc.ForeColor = Color.White
        btnSetProc.FlatStyle = FlatStyle.Flat
        btnSetProc.FlatAppearance.BorderSize = 0
        btnSetProc.Cursor = Cursors.Hand
        AddHandler btnSetProc.Click, AddressOf BtnSetProc_Click

        ' Process table label
        Dim lblProc As New Label()
        lblProc.Text = "Process Details  (lower priority # = higher priority):"
        lblProc.ForeColor = Color.FromArgb(170, 170, 185)
        lblProc.AutoSize = True
        lblProc.Location = New Point(16, 122)

        ' Process DataGridView
        dgvProcesses = New DataGridView()
        dgvProcesses.Location = New Point(16, 144)
        dgvProcesses.Width = 310
        dgvProcesses.Height = 190
        dgvProcesses.BackgroundColor = Color.FromArgb(30, 30, 42)
        dgvProcesses.GridColor = Color.FromArgb(50, 50, 65)
        dgvProcesses.BorderStyle = BorderStyle.None
        dgvProcesses.RowHeadersVisible = False
        dgvProcesses.AllowUserToAddRows = False
        dgvProcesses.AllowUserToDeleteRows = False
        dgvProcesses.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvProcesses.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvProcesses.Font = New Font("Segoe UI", 8.5)
        StyleDGV(dgvProcesses)
        dgvProcesses.Columns.Add("colId", "Process")
        dgvProcesses.Columns.Add("colAT", "Arrival")
        dgvProcesses.Columns.Add("colBT", "Burst")
        dgvProcesses.Columns.Add("colPR", "Priority")
        dgvProcesses.Columns("colId").ReadOnly = True

        ' Algorithm label
        Dim lblAlgo As New Label()
        lblAlgo.Text = "Scheduling Algorithm:"
        lblAlgo.ForeColor = Color.FromArgb(170, 170, 185)
        lblAlgo.AutoSize = True
        lblAlgo.Location = New Point(16, 348)

        ' Algorithm ComboBox
        cmbAlgorithm = New ComboBox()
        cmbAlgorithm.Location = New Point(16, 368)
        cmbAlgorithm.Width = 310
        cmbAlgorithm.BackColor = Color.FromArgb(36, 36, 50)
        cmbAlgorithm.ForeColor = Color.White
        cmbAlgorithm.FlatStyle = FlatStyle.Flat
        cmbAlgorithm.DropDownStyle = ComboBoxStyle.DropDownList
        cmbAlgorithm.Font = New Font("Segoe UI", 9)
        cmbAlgorithm.Items.Add("1. FCFS – First Come First Served (Non-Preemptive)")
        cmbAlgorithm.Items.Add("2. SJF – Shortest Job First (Non-Preemptive)")
        cmbAlgorithm.Items.Add("3. SRT – Shortest Remaining Time (Preemptive)")
        cmbAlgorithm.Items.Add("4. RR – Round Robin (Preemptive)")
        cmbAlgorithm.Items.Add("5. Priority – Non-Preemptive")
        cmbAlgorithm.Items.Add("6. Priority – Preemptive")
        cmbAlgorithm.Items.Add("7. Priority + Round Robin (Preemptive)")
        cmbAlgorithm.SelectedIndex = 0
        AddHandler cmbAlgorithm.SelectedIndexChanged, AddressOf CmbAlgorithm_Changed

        ' Algorithm description label
        lblAlgoDesc = New Label()
        lblAlgoDesc.Location = New Point(16, 402)
        lblAlgoDesc.Width = 310
        lblAlgoDesc.Height = 55
        lblAlgoDesc.ForeColor = Color.FromArgb(130, 130, 150)
        lblAlgoDesc.Font = New Font("Segoe UI", 8, FontStyle.Italic)
        lblAlgoDesc.AutoSize = False
        UpdateAlgoDesc()

        ' Quantum label
        Dim lblQ As New Label()
        lblQ.Text = "Time Quantum (for RR / Priority+RR):"
        lblQ.ForeColor = Color.FromArgb(170, 170, 185)
        lblQ.AutoSize = True
        lblQ.Location = New Point(16, 464)

        ' Quantum NumericUpDown
        nudQuantum = New NumericUpDown()
        nudQuantum.Minimum = 1
        nudQuantum.Maximum = 50
        nudQuantum.Value = 2
        nudQuantum.Location = New Point(16, 484)
        nudQuantum.Width = 70
        nudQuantum.BackColor = Color.FromArgb(36, 36, 50)
        nudQuantum.ForeColor = Color.White

        ' Priority note
        Dim lblPriNote As New Label()
        lblPriNote.Text = "* Lower priority number = Higher priority"
        lblPriNote.ForeColor = Color.FromArgb(186, 117, 23)
        lblPriNote.AutoSize = True
        lblPriNote.Location = New Point(16, 516)
        lblPriNote.Font = New Font("Segoe UI", 8, FontStyle.Italic)

        ' Run button
        Dim btnRun As New Button()
        btnRun.Text = "Run Simulation"
        btnRun.Location = New Point(16, 548)
        btnRun.Width = 310
        btnRun.Height = 42
        btnRun.BackColor = Color.FromArgb(83, 74, 183)
        btnRun.ForeColor = Color.White
        btnRun.FlatStyle = FlatStyle.Flat
        btnRun.FlatAppearance.BorderSize = 0
        btnRun.Font = New Font("Segoe UI", 10, FontStyle.Bold)
        btnRun.Cursor = Cursors.Hand
        AddHandler btnRun.Click, AddressOf BtnRun_Click

        ' Add all controls to left panel
        pnlInput.Controls.Add(lblTitle)
        pnlInput.Controls.Add(lblN)
        pnlInput.Controls.Add(nudProcesses)
        pnlInput.Controls.Add(btnSetProc)
        pnlInput.Controls.Add(lblProc)
        pnlInput.Controls.Add(dgvProcesses)
        pnlInput.Controls.Add(lblAlgo)
        pnlInput.Controls.Add(cmbAlgorithm)
        pnlInput.Controls.Add(lblAlgoDesc)
        pnlInput.Controls.Add(lblQ)
        pnlInput.Controls.Add(nudQuantum)
        pnlInput.Controls.Add(lblPriNote)
        pnlInput.Controls.Add(btnRun)

        ' ══ RIGHT PANEL (Output) ═════════════════════════════
        pnlOutput = New Panel()
        pnlOutput.BackColor = Color.FromArgb(18, 18, 24)
        pnlOutput.Dock = DockStyle.Fill
        pnlOutput.Padding = New Padding(16)
        pnlOutput.AutoScroll = True

        ' Algorithm result title
        lblAlgoTitle = New Label()
        lblAlgoTitle.Text = "Run a simulation to see results"
        lblAlgoTitle.ForeColor = Color.FromArgb(200, 195, 255)
        lblAlgoTitle.Font = New Font("Segoe UI", 13, FontStyle.Bold)
        lblAlgoTitle.AutoSize = False
        lblAlgoTitle.Width = 700
        lblAlgoTitle.Height = 34
        lblAlgoTitle.Location = New Point(16, 16)

        ' Gantt chart title
        Dim lblGanttTitle As New Label()
        lblGanttTitle.Text = "GANTT CHART"
        lblGanttTitle.ForeColor = Color.FromArgb(130, 130, 150)
        lblGanttTitle.Font = New Font("Segoe UI", 8, FontStyle.Bold)
        lblGanttTitle.AutoSize = True
        lblGanttTitle.Location = New Point(16, 58)

        ' Gantt chart drawing panel
        pnlGantt = New Panel()
        pnlGantt.Location = New Point(16, 78)
        pnlGantt.Height = 90
        pnlGantt.Width = 700
        pnlGantt.BackColor = Color.Transparent
        AddHandler pnlGantt.Paint, AddressOf PaintGantt

        ' Results table title
        Dim lblResTitle As New Label()
        lblResTitle.Text = "RESULTS TABLE"
        lblResTitle.ForeColor = Color.FromArgb(130, 130, 150)
        lblResTitle.Font = New Font("Segoe UI", 8, FontStyle.Bold)
        lblResTitle.AutoSize = True
        lblResTitle.Location = New Point(16, 178)

        ' Results DataGridView
        dgvResults = New DataGridView()
        dgvResults.Location = New Point(16, 198)
        dgvResults.Height = 220
        dgvResults.Width = 700
        dgvResults.BackgroundColor = Color.FromArgb(26, 26, 36)
        dgvResults.GridColor = Color.FromArgb(45, 45, 60)
        dgvResults.BorderStyle = BorderStyle.None
        dgvResults.RowHeadersVisible = False
        dgvResults.AllowUserToAddRows = False
        dgvResults.ReadOnly = True
        dgvResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvResults.Font = New Font("Segoe UI", 9)
        StyleDGV(dgvResults)
        dgvResults.Columns.Add("rProcess", "Process")
        dgvResults.Columns.Add("rAT", "Arrival")
        dgvResults.Columns.Add("rBT", "Burst")
        dgvResults.Columns.Add("rPRI", "Priority")
        dgvResults.Columns.Add("rCT", "Completion")
        dgvResults.Columns.Add("rTAT", "Turnaround (TAT)")
        dgvResults.Columns.Add("rWT", "Waiting (WT)")

        ' Average WT card
        Dim pnlWT As New Panel()
        pnlWT.Location = New Point(16, 432)
        pnlWT.Size = New Size(210, 80)
        pnlWT.BackColor = Color.FromArgb(30, 30, 42)

        Dim lblWTTitle As New Label()
        lblWTTitle.Text = "Average Waiting Time"
        lblWTTitle.ForeColor = Color.FromArgb(130, 130, 150)
        lblWTTitle.Font = New Font("Segoe UI", 8)
        lblWTTitle.AutoSize = True
        lblWTTitle.Location = New Point(12, 10)

        lblAvgWT = New Label()
        lblAvgWT.Text = "—"
        lblAvgWT.ForeColor = Color.White
        lblAvgWT.Font = New Font("Segoe UI", 20, FontStyle.Bold)
        lblAvgWT.AutoSize = True
        lblAvgWT.Location = New Point(12, 30)

        pnlWT.Controls.Add(lblWTTitle)
        pnlWT.Controls.Add(lblAvgWT)

        ' Average TAT card
        Dim pnlTAT As New Panel()
        pnlTAT.Location = New Point(240, 432)
        pnlTAT.Size = New Size(210, 80)
        pnlTAT.BackColor = Color.FromArgb(30, 30, 42)

        Dim lblTATTitle As New Label()
        lblTATTitle.Text = "Average Turnaround Time"
        lblTATTitle.ForeColor = Color.FromArgb(130, 130, 150)
        lblTATTitle.Font = New Font("Segoe UI", 8)
        lblTATTitle.AutoSize = True
        lblTATTitle.Location = New Point(12, 10)

        lblAvgTAT = New Label()
        lblAvgTAT.Text = "—"
        lblAvgTAT.ForeColor = Color.White
        lblAvgTAT.Font = New Font("Segoe UI", 20, FontStyle.Bold)
        lblAvgTAT.AutoSize = True
        lblAvgTAT.Location = New Point(12, 30)

        pnlTAT.Controls.Add(lblTATTitle)
        pnlTAT.Controls.Add(lblAvgTAT)

        ' Add all output controls
        pnlOutput.Controls.Add(lblAlgoTitle)
        pnlOutput.Controls.Add(lblGanttTitle)
        pnlOutput.Controls.Add(pnlGantt)
        pnlOutput.Controls.Add(lblResTitle)
        pnlOutput.Controls.Add(dgvResults)
        pnlOutput.Controls.Add(pnlWT)
        pnlOutput.Controls.Add(pnlTAT)

        ' Add panels to form (order matters: Fill panel first, then Left-docked)
        Me.Controls.Add(pnlOutput)
        Me.Controls.Add(pnlInput)

        ' Resize handler to stretch output controls
        AddHandler Me.Resize, AddressOf Form_Resize
    End Sub

    ' Stretch output controls when window is resized
    Private Sub Form_Resize(sender As Object, e As EventArgs)
        If pnlOutput IsNot Nothing Then
            Dim w = pnlOutput.Width - 40
            If pnlGantt IsNot Nothing Then
                pnlGantt.Width = w
                pnlGantt.Invalidate()
            End If
            If dgvResults IsNot Nothing Then dgvResults.Width = w
        End If
    End Sub

    ' ─────────────────────────────────────────────
    ' EVENT HANDLERS
    ' ─────────────────────────────────────────────

    Private Sub BtnSetProc_Click(sender As Object, e As EventArgs)
        BuildProcessTable(CInt(nudProcesses.Value))
    End Sub

    Private Sub CmbAlgorithm_Changed(sender As Object, e As EventArgs)
        UpdateAlgoDesc()
    End Sub

    Private Sub BtnRun_Click(sender As Object, e As EventArgs)
        Dim procs = ReadProcesses()
        If procs Is Nothing Then
            MessageBox.Show("Please fill in all process fields with valid values." & Environment.NewLine &
                            "Burst Time must be at least 1.",
                            "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim quantum = CInt(nudQuantum.Value)
        Dim gantt As New List(Of GanttSegment)
        Dim result() As ProcessInfo = Nothing

        Select Case cmbAlgorithm.SelectedIndex
            Case 0 : result = FCFS(procs, gantt)
            Case 1 : result = SJF(procs, gantt)
            Case 2 : result = SRT(procs, gantt)
            Case 3 : result = RoundRobin(procs, gantt, quantum)
            Case 4 : result = PriorityNonPreemptive(procs, gantt)
            Case 5 : result = PriorityPreemptive(procs, gantt)
            Case 6 : result = PriorityWithRoundRobin(procs, gantt, quantum)
        End Select

        currentGantt = gantt
        currentResults = result

        AssignGanttColors(procs)
        RenderResults(result)
        pnlGantt.Invalidate()

        Dim titles() As String = {
            "FCFS – First Come First Served",
            "SJF – Shortest Job First (Non-Preemptive)",
            "SRT – Shortest Remaining Time (Preemptive)",
            "Round Robin (Preemptive)",
            "Priority Scheduling (Non-Preemptive)",
            "Priority Scheduling (Preemptive)",
            "Priority + Round Robin (Preemptive)"
        }
        lblAlgoTitle.Text = "CPU Scheduling Results — " & titles(cmbAlgorithm.SelectedIndex)
    End Sub

    ' ─────────────────────────────────────────────
    ' PROCESS TABLE BUILDER
    ' ─────────────────────────────────────────────

    Private Sub BuildProcessTable(n As Integer)
        numProcesses = n
        dgvProcesses.Rows.Clear()

        ' Default sample data: {ArrivalTime, BurstTime, Priority}
        Dim defaults(,) As Integer = {
            {0, 1, 2}, {1, 2, 1}, {2, 3, 3}, {3, 4, 4},
            {4, 5, 2}, {5, 6, 5}, {6, 7, 1}, {7, 8, 3}
        }

        For i As Integer = 0 To n - 1
            dgvProcesses.Rows.Add("P" & (i + 1), defaults(i, 0), defaults(i, 1), defaults(i, 2))
            dgvProcesses.Rows(i).Cells(0).Style.BackColor = ProcColors(i Mod ProcColors.Length)
            dgvProcesses.Rows(i).Cells(0).Style.ForeColor = Color.White
            dgvProcesses.Rows(i).Cells(0).Style.Font = New Font("Segoe UI", 9, FontStyle.Bold)
        Next
    End Sub

    Private Function ReadProcesses() As ProcessInfo()
        Try
            Dim procs(dgvProcesses.Rows.Count - 1) As ProcessInfo
            For i As Integer = 0 To dgvProcesses.Rows.Count - 1
                Dim r = dgvProcesses.Rows(i)
                procs(i).id = r.Cells(0).Value.ToString()
                procs(i).arrivalTime = Convert.ToInt32(r.Cells(1).Value)
                procs(i).burstTime = Convert.ToInt32(r.Cells(2).Value)
                procs(i).priority = Convert.ToInt32(r.Cells(3).Value)
                If procs(i).burstTime < 1 Then Return Nothing
                procs(i).remainingTime = procs(i).burstTime
            Next
            Return procs
        Catch
            Return Nothing
        End Try
    End Function

    ' ─────────────────────────────────────────────
    ' GANTT CHART PAINTER
    ' ─────────────────────────────────────────────

    Private Sub PaintGantt(sender As Object, e As PaintEventArgs)
        If currentGantt Is Nothing OrElse currentGantt.Count = 0 Then Return

        Dim g As Graphics = e.Graphics
        g.Clear(Color.FromArgb(26, 26, 36))

        Dim totalTime As Integer = currentGantt(currentGantt.Count - 1).endTime
        If totalTime = 0 Then Return

        Dim w As Integer = pnlGantt.Width - 10
        Dim barH As Integer = 46
        Dim barY As Integer = 6

        For Each seg As GanttSegment In currentGantt
            Dim x As Integer = CInt((CDbl(seg.startTime) / totalTime) * w) + 4
            Dim segW As Integer = CInt((CDbl(seg.endTime - seg.startTime) / totalTime) * w)
            If segW < 2 Then segW = 2

            ' Draw colored block
            Dim br As New SolidBrush(seg.color)
            g.FillRectangle(br, x, barY, segW, barH)
            br.Dispose()

            ' Draw process ID label centered in block
            If segW > 16 Then
                Dim labelFont As New Font("Segoe UI", 9, FontStyle.Bold)
                Dim sz As SizeF = g.MeasureString(seg.processId, labelFont)
                Dim tx As Single = x + (segW - sz.Width) / 2
                Dim ty As Single = barY + (barH - sz.Height) / 2
                g.DrawString(seg.processId, labelFont, Brushes.White, tx, ty)
                labelFont.Dispose()
            End If
        Next

        ' Draw time ticks below the bar
        Dim tickFont As New Font("Segoe UI", 7.5)
        Dim tickBrush As New SolidBrush(Color.FromArgb(160, 160, 175))
        Dim drawnTicks As New HashSet(Of Integer)

        For Each seg As GanttSegment In currentGantt
            For Each t As Integer In {seg.startTime, seg.endTime}
                If drawnTicks.Contains(t) Then Continue For
                drawnTicks.Add(t)
                Dim tx As Integer = CInt((CDbl(t) / totalTime) * w) + 4
                g.DrawString(t.ToString(), tickFont, tickBrush, tx - 4, barY + barH + 3)
            Next
        Next

        tickFont.Dispose()
        tickBrush.Dispose()
    End Sub

    Private Sub AssignGanttColors(procs() As ProcessInfo)
        Dim colorMap As New Dictionary(Of String, Color)
        For i As Integer = 0 To procs.Length - 1
            colorMap(procs(i).id) = ProcColors(i Mod ProcColors.Length)
        Next
        colorMap("IDLE") = IdleColor

        For i As Integer = 0 To currentGantt.Count - 1
            Dim seg As GanttSegment = currentGantt(i)
            If colorMap.ContainsKey(seg.processId) Then
                Dim updated As GanttSegment
                updated.processId = seg.processId
                updated.startTime = seg.startTime
                updated.endTime = seg.endTime
                updated.color = colorMap(seg.processId)
                currentGantt(i) = updated
            End If
        Next
    End Sub

    ' ─────────────────────────────────────────────
    ' RESULTS TABLE & STATS
    ' ─────────────────────────────────────────────

    Private Sub RenderResults(procs() As ProcessInfo)
        dgvResults.Rows.Clear()
        Dim totalWT As Double = 0
        Dim totalTAT As Double = 0

        ' Sort by process ID for display
        Dim sorted() As ProcessInfo = procs.OrderBy(Function(p) p.id).ToArray()

        For i As Integer = 0 To sorted.Length - 1
            Dim p As ProcessInfo = sorted(i)
            dgvResults.Rows.Add(p.id, p.arrivalTime, p.burstTime, p.priority,
                                 p.completionTime, p.turnaroundTime, p.waitingTime)

            ' Color the process ID cell
            Dim origIdx As Integer = Array.FindIndex(procs, Function(x) x.id = p.id)
            If origIdx >= 0 Then
                dgvResults.Rows(i).Cells(0).Style.BackColor = ProcColors(origIdx Mod ProcColors.Length)
                dgvResults.Rows(i).Cells(0).Style.ForeColor = Color.White
                dgvResults.Rows(i).Cells(0).Style.Font = New Font("Segoe UI", 9, FontStyle.Bold)
            End If

            totalWT += p.waitingTime
            totalTAT += p.turnaroundTime
        Next

        lblAvgWT.Text = (totalWT / procs.Length).ToString("F2")
        lblAvgTAT.Text = (totalTAT / procs.Length).ToString("F2")
    End Sub

    Private Sub UpdateAlgoDesc()
        Dim descs() As String = {
            "Execute processes in order of arrival. Simple but may cause convoy effect.",
            "Select shortest burst among arrived processes. Optimal avg WT, may starve.",
            "Preempt current if a new shorter remaining-time process arrives.",
            "Each process gets a time quantum in cyclic order. Fair scheduling.",
            "Highest priority (lowest #) runs to completion. Non-preemptive.",
            "Preempt immediately when a higher priority process arrives.",
            "Priority groups with Round Robin within the same priority level."
        }
        If lblAlgoDesc IsNot Nothing AndAlso cmbAlgorithm IsNot Nothing Then
            lblAlgoDesc.Text = descs(cmbAlgorithm.SelectedIndex)
        End If
    End Sub

    Private Sub StyleDGV(dgv As DataGridView)
        dgv.DefaultCellStyle.BackColor = Color.FromArgb(30, 30, 42)
        dgv.DefaultCellStyle.ForeColor = Color.FromArgb(210, 210, 225)
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(83, 74, 183)
        dgv.DefaultCellStyle.SelectionForeColor = Color.White
        dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(36, 36, 50)
        dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(40, 40, 58)
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(160, 155, 200)
        dgv.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8, FontStyle.Bold)
        dgv.ColumnHeadersHeight = 30
        dgv.EnableHeadersVisualStyles = False
    End Sub

    ' ══════════════════════════════════════════════════════
    '                SCHEDULING ALGORITHMS
    ' ══════════════════════════════════════════════════════

    ' ── 1. FCFS ───────────────────────────────────────────
    Function FCFS(procs() As ProcessInfo, gantt As List(Of GanttSegment)) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Array.Sort(ps, Function(a, b) a.arrivalTime.CompareTo(b.arrivalTime))
        Dim t As Integer = 0
        For Each p As ProcessInfo In ps
            If t < p.arrivalTime Then
                gantt.Add(MakeSeg("IDLE", t, p.arrivalTime))
                t = p.arrivalTime
            End If
            gantt.Add(MakeSeg(p.id, t, t + p.burstTime))
            t += p.burstTime
            Dim idx As Integer = Array.FindIndex(ps, Function(x) x.id = p.id)
            ps(idx).completionTime = t
        Next
        Return ComputeMetrics(procs, ps)
    End Function

    ' ── 2. SJF Non-Preemptive ─────────────────────────────
    Function SJF(procs() As ProcessInfo, gantt As List(Of GanttSegment)) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Dim done As New HashSet(Of String)
        Dim t As Integer = 0
        Do While done.Count < ps.Length
            Dim avail As New List(Of ProcessInfo)
            For Each p As ProcessInfo In ps
                If Not done.Contains(p.id) AndAlso p.arrivalTime <= t Then avail.Add(p)
            Next
            If avail.Count = 0 Then
                Dim minAt As Integer = Integer.MaxValue
                For Each p As ProcessInfo In ps
                    If Not done.Contains(p.id) AndAlso p.arrivalTime < minAt Then minAt = p.arrivalTime
                Next
                gantt.Add(MakeSeg("IDLE", t, minAt))
                t = minAt
                Continue Do
            End If
            avail.Sort(Function(a, b)
                           If a.burstTime <> b.burstTime Then Return a.burstTime.CompareTo(b.burstTime)
                           Return a.arrivalTime.CompareTo(b.arrivalTime)
                       End Function)
            Dim chosen As ProcessInfo = avail(0)
            gantt.Add(MakeSeg(chosen.id, t, t + chosen.burstTime))
            t += chosen.burstTime
            Dim idx As Integer = Array.FindIndex(ps, Function(x) x.id = chosen.id)
            ps(idx).completionTime = t
            done.Add(chosen.id)
        Loop
        Return ComputeMetrics(procs, ps)
    End Function

    ' ── 3. SRT Preemptive ─────────────────────────────────
    Function SRT(procs() As ProcessInfo, gantt As List(Of GanttSegment)) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Dim done As New HashSet(Of String)
        Dim t As Integer = 0
        Do While done.Count < ps.Length
            Dim avail As New List(Of ProcessInfo)
            For Each p As ProcessInfo In ps
                If Not done.Contains(p.id) AndAlso p.arrivalTime <= t Then avail.Add(p)
            Next
            If avail.Count = 0 Then
                Dim minAt As Integer = Integer.MaxValue
                For Each p As ProcessInfo In ps
                    If Not done.Contains(p.id) AndAlso p.arrivalTime < minAt Then minAt = p.arrivalTime
                Next
                gantt.Add(MakeSeg("IDLE", t, minAt))
                t = minAt
                Continue Do
            End If
            avail.Sort(Function(a, b)
                           If a.remainingTime <> b.remainingTime Then Return a.remainingTime.CompareTo(b.remainingTime)
                           Return a.arrivalTime.CompareTo(b.arrivalTime)
                       End Function)
            Dim chosen As ProcessInfo = avail(0)
            Dim ci As Integer = Array.FindIndex(ps, Function(x) x.id = chosen.id)
            Dim nextEvent As Integer = t + ps(ci).remainingTime
            For Each p As ProcessInfo In ps
                If Not done.Contains(p.id) AndAlso p.id <> chosen.id AndAlso p.arrivalTime > t Then
                    If p.arrivalTime < nextEvent Then nextEvent = p.arrivalTime
                End If
            Next
            Dim run As Integer = nextEvent - t
            If gantt.Count > 0 AndAlso gantt(gantt.Count - 1).processId = chosen.id Then
                Dim last As GanttSegment = gantt(gantt.Count - 1)
                gantt(gantt.Count - 1) = MakeSeg(last.processId, last.startTime, last.endTime + run)
            Else
                gantt.Add(MakeSeg(chosen.id, t, t + run))
            End If
            ps(ci).remainingTime -= run
            t = nextEvent
            If ps(ci).remainingTime = 0 Then
                ps(ci).completionTime = t
                done.Add(chosen.id)
            End If
        Loop
        Return ComputeMetrics(procs, ps)
    End Function

    ' ── 4. Round Robin ────────────────────────────────────
    Function RoundRobin(procs() As ProcessInfo, gantt As List(Of GanttSegment), quantum As Integer) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Dim done As New HashSet(Of String)
        Dim queue As New Queue(Of Integer)
        Dim inQueue As New HashSet(Of String)
        Dim t As Integer = 0

        ' Sort indices by arrival time
        Dim order As New List(Of Integer)
        For i As Integer = 0 To ps.Length - 1
            order.Add(i)
        Next
        order.Sort(Function(a, b) ps(a).arrivalTime.CompareTo(ps(b).arrivalTime))

        ' Seed queue
        For Each i As Integer In order
            If ps(i).arrivalTime <= t AndAlso Not inQueue.Contains(ps(i).id) Then
                queue.Enqueue(i)
                inQueue.Add(ps(i).id)
            End If
        Next

        Do While done.Count < ps.Length
            If queue.Count = 0 Then
                Dim minAt As Integer = Integer.MaxValue
                For Each i As Integer In order
                    If Not done.Contains(ps(i).id) AndAlso Not inQueue.Contains(ps(i).id) Then
                        If ps(i).arrivalTime < minAt Then minAt = ps(i).arrivalTime
                    End If
                Next
                If minAt = Integer.MaxValue Then Exit Do
                gantt.Add(MakeSeg("IDLE", t, minAt))
                t = minAt
                For Each i As Integer In order
                    If ps(i).arrivalTime <= t AndAlso Not inQueue.Contains(ps(i).id) AndAlso Not done.Contains(ps(i).id) Then
                        queue.Enqueue(i)
                        inQueue.Add(ps(i).id)
                    End If
                Next
                Continue Do
            End If

            Dim idx As Integer = queue.Dequeue()
            Dim run As Integer = Math.Min(ps(idx).remainingTime, quantum)
            gantt.Add(MakeSeg(ps(idx).id, t, t + run))
            ps(idx).remainingTime -= run
            t += run

            ' Enqueue newly arrived processes
            For Each i As Integer In order
                If ps(i).arrivalTime > t - run AndAlso ps(i).arrivalTime <= t AndAlso
                   Not inQueue.Contains(ps(i).id) AndAlso Not done.Contains(ps(i).id) Then
                    queue.Enqueue(i)
                    inQueue.Add(ps(i).id)
                End If
            Next

            If ps(idx).remainingTime = 0 Then
                ps(idx).completionTime = t
                done.Add(ps(idx).id)
            Else
                queue.Enqueue(idx)
            End If
        Loop
        Return ComputeMetrics(procs, ps)
    End Function

    ' ── 5. Priority Non-Preemptive ────────────────────────
    Function PriorityNonPreemptive(procs() As ProcessInfo, gantt As List(Of GanttSegment)) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Dim done As New HashSet(Of String)
        Dim t As Integer = 0
        Do While done.Count < ps.Length
            Dim avail As New List(Of ProcessInfo)
            For Each p As ProcessInfo In ps
                If Not done.Contains(p.id) AndAlso p.arrivalTime <= t Then avail.Add(p)
            Next
            If avail.Count = 0 Then
                Dim minAt As Integer = Integer.MaxValue
                For Each p As ProcessInfo In ps
                    If Not done.Contains(p.id) AndAlso p.arrivalTime < minAt Then minAt = p.arrivalTime
                Next
                gantt.Add(MakeSeg("IDLE", t, minAt))
                t = minAt
                Continue Do
            End If
            avail.Sort(Function(a, b)
                           If a.priority <> b.priority Then Return a.priority.CompareTo(b.priority)
                           Return a.arrivalTime.CompareTo(b.arrivalTime)
                       End Function)
            Dim chosen As ProcessInfo = avail(0)
            gantt.Add(MakeSeg(chosen.id, t, t + chosen.burstTime))
            t += chosen.burstTime
            Dim idx As Integer = Array.FindIndex(ps, Function(x) x.id = chosen.id)
            ps(idx).completionTime = t
            done.Add(chosen.id)
        Loop
        Return ComputeMetrics(procs, ps)
    End Function

    ' ── 6. Priority Preemptive ────────────────────────────
    Function PriorityPreemptive(procs() As ProcessInfo, gantt As List(Of GanttSegment)) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Dim done As New HashSet(Of String)
        Dim t As Integer = 0
        Do While done.Count < ps.Length
            Dim avail As New List(Of ProcessInfo)
            For Each p As ProcessInfo In ps
                If Not done.Contains(p.id) AndAlso p.arrivalTime <= t Then avail.Add(p)
            Next
            If avail.Count = 0 Then
                Dim minAt As Integer = Integer.MaxValue
                For Each p As ProcessInfo In ps
                    If Not done.Contains(p.id) AndAlso p.arrivalTime < minAt Then minAt = p.arrivalTime
                Next
                gantt.Add(MakeSeg("IDLE", t, minAt))
                t = minAt
                Continue Do
            End If
            avail.Sort(Function(a, b)
                           If a.priority <> b.priority Then Return a.priority.CompareTo(b.priority)
                           Return a.arrivalTime.CompareTo(b.arrivalTime)
                       End Function)
            Dim chosen As ProcessInfo = avail(0)
            Dim ci As Integer = Array.FindIndex(ps, Function(x) x.id = chosen.id)
            Dim nextEvent As Integer = t + ps(ci).remainingTime
            For Each p As ProcessInfo In ps
                If Not done.Contains(p.id) AndAlso p.id <> chosen.id AndAlso p.arrivalTime > t Then
                    If p.arrivalTime < nextEvent Then nextEvent = p.arrivalTime
                End If
            Next
            Dim run As Integer = nextEvent - t
            If gantt.Count > 0 AndAlso gantt(gantt.Count - 1).processId = chosen.id Then
                Dim last As GanttSegment = gantt(gantt.Count - 1)
                gantt(gantt.Count - 1) = MakeSeg(last.processId, last.startTime, last.endTime + run)
            Else
                gantt.Add(MakeSeg(chosen.id, t, t + run))
            End If
            ps(ci).remainingTime -= run
            t = nextEvent
            If ps(ci).remainingTime = 0 Then
                ps(ci).completionTime = t
                done.Add(chosen.id)
            End If
        Loop
        Return ComputeMetrics(procs, ps)
    End Function

    ' ── 7. Priority + Round Robin ─────────────────────────
    Function PriorityWithRoundRobin(procs() As ProcessInfo, gantt As List(Of GanttSegment), quantum As Integer) As ProcessInfo()
        Dim ps() As ProcessInfo = DeepCopy(procs)
        Dim done As New HashSet(Of String)
        Dim inQueue As New HashSet(Of String)
        Dim readyQueue As New List(Of Integer)
        Dim t As Integer = 0

        ' Enqueue helper: inserts maintaining priority order
        Dim EnqueueProc As Action(Of Integer) =
            Sub(i As Integer)
                If Not inQueue.Contains(ps(i).id) AndAlso Not done.Contains(ps(i).id) Then
                    inQueue.Add(ps(i).id)
                    readyQueue.Add(i)
                    readyQueue.Sort(Function(a, b)
                                        If ps(a).priority <> ps(b).priority Then Return ps(a).priority.CompareTo(ps(b).priority)
                                        Return ps(a).arrivalTime.CompareTo(ps(b).arrivalTime)
                                    End Function)
                End If
            End Sub

        For i As Integer = 0 To ps.Length - 1
            If ps(i).arrivalTime <= t Then EnqueueProc(i)
        Next

        Do While done.Count < ps.Length
            If readyQueue.Count = 0 Then
                Dim minAt As Integer = Integer.MaxValue
                For i As Integer = 0 To ps.Length - 1
                    If Not done.Contains(ps(i).id) AndAlso Not inQueue.Contains(ps(i).id) Then
                        If ps(i).arrivalTime < minAt Then minAt = ps(i).arrivalTime
                    End If
                Next
                If minAt = Integer.MaxValue Then Exit Do
                gantt.Add(MakeSeg("IDLE", t, minAt))
                t = minAt
                For i As Integer = 0 To ps.Length - 1
                    If ps(i).arrivalTime <= t Then EnqueueProc(i)
                Next
                Continue Do
            End If

            Dim idx As Integer = readyQueue(0)
            readyQueue.RemoveAt(0)
            Dim run As Integer = Math.Min(ps(idx).remainingTime, quantum)
            gantt.Add(MakeSeg(ps(idx).id, t, t + run))
            ps(idx).remainingTime -= run
            t += run

            For i As Integer = 0 To ps.Length - 1
                If ps(i).arrivalTime > t - run AndAlso ps(i).arrivalTime <= t Then EnqueueProc(i)
            Next

            If ps(idx).remainingTime = 0 Then
                ps(idx).completionTime = t
                done.Add(ps(idx).id)
            Else
                inQueue.Remove(ps(idx).id)
                EnqueueProc(idx)
            End If
        Loop
        Return ComputeMetrics(procs, ps)
    End Function

    ' ─────────────────────────────────────────────
    ' HELPERS
    ' ─────────────────────────────────────────────

    ''' <summary>Creates a GanttSegment without a color (color assigned later).</summary>
    Private Function MakeSeg(pid As String, startT As Integer, endT As Integer) As GanttSegment
        Dim s As GanttSegment
        s.processId = pid
        s.startTime = startT
        s.endTime = endT
        s.color = Color.Gray
        Return s
    End Function

    ''' <summary>Deep copies process array; resets remainingTime to burstTime.</summary>
    Private Function DeepCopy(procs() As ProcessInfo) As ProcessInfo()
        Dim c(procs.Length - 1) As ProcessInfo
        For i As Integer = 0 To procs.Length - 1
            c(i) = procs(i)
            c(i).remainingTime = procs(i).burstTime
        Next
        Return c
    End Function

    ''' <summary>Computes TAT = CT - AT and WT = TAT - BT for each process.</summary>
    Private Function ComputeMetrics(original() As ProcessInfo, simulated() As ProcessInfo) As ProcessInfo()
        Dim result(original.Length - 1) As ProcessInfo
        For i As Integer = 0 To original.Length - 1
            result(i) = original(i)
            Dim matchIdx As Integer = Array.FindIndex(simulated, Function(p) p.id = original(i).id)
            result(i).completionTime = simulated(matchIdx).completionTime
            result(i).turnaroundTime = result(i).completionTime - original(i).arrivalTime
            result(i).waitingTime = result(i).turnaroundTime - original(i).burstTime
        Next
        Return result
    End Function

End Class
