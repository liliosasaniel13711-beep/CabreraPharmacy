Imports System.Data
Imports System.Drawing
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Windows.Forms

Public Class DisposedProductFilterPanel
    Inherits Panel

    Public Event FilterChanged As EventHandler

    Private ReadOnly accentColor As Color
    Private ReadOnly inactiveColor As Color
    Private ReadOnly monthCombo As ComboBox
    Private ReadOnly yearCombo As ComboBox
    Private ReadOnly productSearch As TextBox
    Private ReadOnly disposedByCombo As ComboBox
    Private ReadOnly batchSearch As TextBox
    Private ReadOnly resetButton As Button
    Private ReadOnly searchDebounce As New Timer With {.Interval = 250}
    Private suppressFilterChanged As Boolean

    Public Sub New(accent As Color, inactive As Color)
        accentColor = accent
        inactiveColor = inactive
        BackColor = Color.White
        Padding = New Padding(14)

        Controls.Add(New Label With {
            .Text = "▼  Filter disposals",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
            .ForeColor = accentColor,
            .Location = New Point(14, 14)
        })
        Controls.Add(New Label With {
            .Text = "Choose a month/year or search below.",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 8.5F),
            .ForeColor = Color.Gray,
            .Location = New Point(14, 43)
        })

        Controls.Add(New Label With {.Text = "Month", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.Gray, .Location = New Point(14, 72)})
        Controls.Add(New Label With {.Text = "Year", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.Gray, .Location = New Point(130, 72)})
        monthCombo = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(14, 92),
            .Size = New Size(106, 30),
            .BackColor = Color.FromArgb(243, 246, 244),
            .ForeColor = accentColor
        }
        monthCombo.Items.Add("All Months")
        For month As Integer = 1 To 12
            monthCombo.Items.Add(CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month))
        Next
        monthCombo.SelectedIndex = 0
        yearCombo = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(130, 92),
            .Size = New Size(106, 30),
            .BackColor = Color.FromArgb(243, 246, 244),
            .ForeColor = accentColor
        }
        yearCombo.Items.Add("All Years")
        For year As Integer = 2026 To Math.Max(2026, Date.Today.Year)
            yearCombo.Items.Add(year.ToString(CultureInfo.InvariantCulture))
        Next
        yearCombo.SelectedIndex = 0

        Controls.Add(New Label With {.Text = "Product", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.Gray, .Location = New Point(14, 140)})
        productSearch = CreateSearchBox("Search by product...", 160)
        Controls.Add(New Label With {.Text = "Disposed By", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.Gray, .Location = New Point(14, 200)})
        disposedByCombo = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(14, 220),
            .Size = New Size(220, 30),
            .BackColor = Color.FromArgb(243, 246, 244),
            .ForeColor = accentColor
        }
        disposedByCombo.Items.Add("All Users")
        disposedByCombo.SelectedIndex = 0
        Controls.Add(New Label With {.Text = "Batch No", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.Gray, .Location = New Point(14, 260)})
        batchSearch = CreateSearchBox("Search by batch number...", 280)
        resetButton = CreateFilterButton("Clear Filters", 330)
        resetButton.TextAlign = ContentAlignment.MiddleCenter
        resetButton.BackColor = inactiveColor

        Controls.Add(monthCombo)
        Controls.Add(yearCombo)
        Controls.Add(productSearch)
        Controls.Add(disposedByCombo)
        Controls.Add(batchSearch)
        Controls.Add(resetButton)

        AddHandler monthCombo.SelectedIndexChanged,
            Sub(sender, e)
                If Not suppressFilterChanged Then RaiseEvent FilterChanged(Me, EventArgs.Empty)
            End Sub
        AddHandler yearCombo.SelectedIndexChanged,
            Sub(sender, e)
                If Not suppressFilterChanged Then RaiseEvent FilterChanged(Me, EventArgs.Empty)
            End Sub
        AddHandler productSearch.TextChanged, Sub(sender, e) QueueSearchFilterChanged()
        AddHandler disposedByCombo.SelectedIndexChanged,
            Sub(sender, e)
                If Not suppressFilterChanged Then RaiseEvent FilterChanged(Me, EventArgs.Empty)
            End Sub
        AddHandler batchSearch.TextChanged, Sub(sender, e) QueueSearchFilterChanged()
        AddHandler searchDebounce.Tick,
            Sub(sender, e)
                searchDebounce.Stop()
                NotifyFilterChanged()
            End Sub
        AddHandler Disposed, Sub(sender, e) searchDebounce.Dispose()
        AddHandler resetButton.Click, Sub(sender, e) ClearFilters()
        AddHandler Resize, Sub(sender, e) ResizeFilterControls()
        ResizeFilterControls()
    End Sub

    Public Sub SetReportData(data As DataTable, authorizedUsers As IEnumerable(Of String))
        Dim selectedUser = If(disposedByCombo.SelectedItem Is Nothing, "All Users", Convert.ToString(disposedByCombo.SelectedItem))
        suppressFilterChanged = True
        disposedByCombo.BeginUpdate()
        disposedByCombo.Items.Clear()
        disposedByCombo.Items.Add("All Users")
        Dim userChoices As New SortedSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If authorizedUsers IsNot Nothing Then
            For Each userName In authorizedUsers
                If Not String.IsNullOrWhiteSpace(userName) Then userChoices.Add(userName.Trim())
            Next
        End If
        If data IsNot Nothing AndAlso data.Columns.Contains("Disposed By") Then
            For Each userName In data.AsEnumerable().
                Select(Function(row) Convert.ToString(row("Disposed By"))).
                Where(Function(name) Not String.IsNullOrWhiteSpace(name)).
                Distinct(StringComparer.OrdinalIgnoreCase)
                userChoices.Add(userName.Trim())
            Next
        End If
        For Each userName In userChoices
            disposedByCombo.Items.Add(userName)
        Next
        disposedByCombo.SelectedItem = If(disposedByCombo.Items.Contains(selectedUser), selectedUser, "All Users")
        disposedByCombo.EndUpdate()
        suppressFilterChanged = False
    End Sub

    Public Function ApplyFilters(data As DataTable) As DataTable
        If data Is Nothing Then Return New DataTable()
        Dim result = data.Clone()
        For Each row As DataRow In data.Rows
            If monthCombo.SelectedIndex > 0 OrElse yearCombo.SelectedIndex > 0 Then
                If row.IsNull("Disposed At") Then Continue For
                Dim disposedAt = Convert.ToDateTime(row("Disposed At"))
                If monthCombo.SelectedIndex > 0 AndAlso disposedAt.Month <> monthCombo.SelectedIndex Then Continue For
                If yearCombo.SelectedIndex > 0 AndAlso disposedAt.Year <> Integer.Parse(Convert.ToString(yearCombo.SelectedItem), CultureInfo.InvariantCulture) Then Continue For
            End If

            If Not String.IsNullOrWhiteSpace(productSearch.Text) Then
                Dim productName = Convert.ToString(row("Brand Name")) & " — " & Convert.ToString(row("Generic Name"))
                If productName.IndexOf(productSearch.Text.Trim(), StringComparison.OrdinalIgnoreCase) < 0 Then Continue For
            End If
            If disposedByCombo.SelectedIndex > 0 AndAlso Not String.Equals(Convert.ToString(row("Disposed By")), Convert.ToString(disposedByCombo.SelectedItem), StringComparison.OrdinalIgnoreCase) Then Continue For
            If Not String.IsNullOrWhiteSpace(batchSearch.Text) AndAlso Convert.ToString(row("Batch No")).IndexOf(batchSearch.Text.Trim(), StringComparison.OrdinalIgnoreCase) < 0 Then Continue For
            result.ImportRow(row)
        Next
        Return result
    End Function

    Private Function CreateSearchBox(placeholder As String, top As Integer) As TextBox
        Return New TextBox With {
            .Text = String.Empty,
            .PlaceholderText = placeholder,
            .Location = New Point(14, top),
            .Size = New Size(220, 30),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
            .Font = New Font("Segoe UI", 9.0F),
            .BackColor = Color.FromArgb(250, 252, 250),
            .ForeColor = Color.FromArgb(45, 60, 52),
            .BorderStyle = BorderStyle.FixedSingle
        }
    End Function

    Private Function CreateFilterButton(caption As String, top As Integer) As Button
        Dim button As New Button With {
            .Text = caption,
            .Location = New Point(14, top),
            .Size = New Size(220, 40),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = accentColor,
            .BackColor = inactiveColor,
            .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(10, 0, 8, 0),
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False,
            .AutoEllipsis = True
        }
        button.FlatAppearance.BorderSize = 0
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(222, 240, 230)
        Return button
    End Function

    Private Sub ResizeFilterControls()
        Dim buttonWidth = Math.Max(120, ClientSize.Width - Padding.Horizontal)
        For Each searchBox In {productSearch, batchSearch}
            If searchBox IsNot Nothing Then searchBox.Width = buttonWidth
        Next
        If disposedByCombo IsNot Nothing Then disposedByCombo.Width = buttonWidth
        If resetButton IsNot Nothing Then resetButton.Width = buttonWidth
        If monthCombo IsNot Nothing AndAlso yearCombo IsNot Nothing Then
            Dim comboWidth = Math.Max(70, (buttonWidth - 10) \ 2)
            monthCombo.Width = comboWidth
            yearCombo.Left = monthCombo.Left + comboWidth + 10
            yearCombo.Width = comboWidth
        End If
    End Sub

    Private Sub ClearFilters()
        suppressFilterChanged = True
        monthCombo.SelectedIndex = 0
        yearCombo.SelectedIndex = 0
        productSearch.Clear()
        disposedByCombo.SelectedIndex = 0
        batchSearch.Clear()
        suppressFilterChanged = False
        RaiseEvent FilterChanged(Me, EventArgs.Empty)
    End Sub

    Private Sub NotifyFilterChanged()
        If Not suppressFilterChanged Then RaiseEvent FilterChanged(Me, EventArgs.Empty)
    End Sub

    Private Sub QueueSearchFilterChanged()
        If suppressFilterChanged Then Return
        searchDebounce.Stop()
        searchDebounce.Start()
    End Sub
End Class
