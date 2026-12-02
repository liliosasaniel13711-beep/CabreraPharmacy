Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Threading.Tasks
Imports System.Windows.Forms

Public Class DatabaseSettingsDialog
    Inherits Form

    Private ReadOnly serverTextBox As New TextBox()
    Private ReadOnly portNumeric As New NumericUpDown()
    Private ReadOnly databaseTextBox As New TextBox()
    Private ReadOnly usernameTextBox As New TextBox()
    Private ReadOnly passwordTextBox As New TextBox()
    Private ReadOnly showPasswordCheckBox As New CheckBox()
    Private ReadOnly syncIntervalCombo As New ComboBox()
    Private ReadOnly sslModeCombo As New ComboBox()
    Private ReadOnly statusLabel As New Label()
    Private ReadOnly testButton As New Button()
    Private ReadOnly saveButton As New Button()
    Private ReadOnly closeDialogButton As New Button()
    Private ReadOnly localPresetButton As New Button()
    Private isTesting As Boolean

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SavedSettings As DatabaseSettings

    Public Sub New()
        Dim current = DatabaseConfig.Current

        Text = "LAN Database & Sync Settings"
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(520, 498)
        BackColor = Color.White
        Font = New Font("Segoe UI", 9.5F)

        Dim headerPanel As New Panel With {
            .Dock = DockStyle.Top,
            .Height = 64,
            .BackColor = Color.FromArgb(20, 100, 60),
            .Padding = New Padding(20, 10, 20, 10)
        }
        headerPanel.Controls.Add(New Label With {
            .Text = "Multi-Device LAN Database Settings",
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 12.5F, FontStyle.Bold),
            .AutoSize = True,
            .Location = New Point(18, 10)
        })
        Dim headerSubtitle As New Label With {
            .Text = "Point all 3 devices to the Host PC's shared MySQL server for live sync.",
            .ForeColor = Color.FromArgb(45, 92, 68),
            .Font = New Font("Segoe UI", 8.5F),
            .AutoSize = True,
            .Location = New Point(19, 36)
        }
        headerPanel.Controls.Add(headerSubtitle)

        Dim contentPanel As New Panel With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(20, 14, 20, 10),
            .BackColor = Color.White
        }

        Dim y As Integer = 14
        Dim addLabel As Action(Of String, Integer, Integer) =
            Sub(caption, xPos, yPos)
                contentPanel.Controls.Add(New Label With {
                    .Text = caption,
                    .AutoSize = True,
                    .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
                    .ForeColor = Color.FromArgb(40, 62, 52),
                    .Location = New Point(xPos, yPos)
                })
            End Sub

        ' Server + Port row
        addLabel("MySQL Host / LAN IP (e.g., 192.168.1.100 or localhost)", 20, y)
        addLabel("Port", 386, y)
        y += 20

        serverTextBox.Location = New Point(20, y)
        serverTextBox.Size = New Size(354, 28)
        serverTextBox.Text = current.Server
        serverTextBox.PlaceholderText = "192.168.1.100"
        contentPanel.Controls.Add(serverTextBox)

        portNumeric.Location = New Point(386, y)
        portNumeric.Size = New Size(112, 28)
        portNumeric.Minimum = 1
        portNumeric.Maximum = 65535
        portNumeric.Value = Math.Max(1D, Math.Min(65535D, CDec(current.Port)))
        contentPanel.Controls.Add(portNumeric)
        y += 38

        ' Database + SSL row
        addLabel("Database Name", 20, y)
        addLabel("SSL Mode", 316, y)
        y += 20

        databaseTextBox.Location = New Point(20, y)
        databaseTextBox.Size = New Size(284, 28)
        databaseTextBox.Text = current.Database
        contentPanel.Controls.Add(databaseTextBox)

        sslModeCombo.Location = New Point(316, y)
        sslModeCombo.Size = New Size(182, 28)
        sslModeCombo.DropDownStyle = ComboBoxStyle.DropDownList
        sslModeCombo.Items.AddRange(New Object() {"Preferred", "None", "Required"})
        Dim sslIndex = sslModeCombo.FindStringExact(current.SslMode)
        sslModeCombo.SelectedIndex = If(sslIndex >= 0, sslIndex, 0)
        contentPanel.Controls.Add(sslModeCombo)
        y += 38

        ' Username + Sync Interval row
        addLabel("MySQL Username (e.g., cabrera_pos or root)", 20, y)
        addLabel("Real-Time Sync Interval", 316, y)
        y += 20

        usernameTextBox.Location = New Point(20, y)
        usernameTextBox.Size = New Size(284, 28)
        usernameTextBox.Text = current.Username
        contentPanel.Controls.Add(usernameTextBox)

        syncIntervalCombo.Location = New Point(316, y)
        syncIntervalCombo.Size = New Size(182, 28)
        syncIntervalCombo.DropDownStyle = ComboBoxStyle.DropDownList
        syncIntervalCombo.Items.AddRange(New Object() {
            "1 second (Fastest)",
            "2 seconds (Recommended)",
            "3 seconds (Balanced)",
            "5 seconds (Light LAN)"
        })
        Select Case current.SyncIntervalMs
            Case <= 1500
                syncIntervalCombo.SelectedIndex = 0
            Case <= 2500
                syncIntervalCombo.SelectedIndex = 1
            Case <= 4000
                syncIntervalCombo.SelectedIndex = 2
            Case Else
                syncIntervalCombo.SelectedIndex = 3
        End Select
        contentPanel.Controls.Add(syncIntervalCombo)
        y += 38

        ' Password row
        addLabel("MySQL Password", 20, y)
        y += 20

        passwordTextBox.Location = New Point(20, y)
        passwordTextBox.Size = New Size(354, 28)
        passwordTextBox.UseSystemPasswordChar = True
        passwordTextBox.Text = current.Password
        contentPanel.Controls.Add(passwordTextBox)

        showPasswordCheckBox.Text = "Show password"
        showPasswordCheckBox.AutoSize = True
        showPasswordCheckBox.Location = New Point(386, y + 4)
        AddHandler showPasswordCheckBox.CheckedChanged,
            Sub(sender, e) passwordTextBox.UseSystemPasswordChar = Not showPasswordCheckBox.Checked
        contentPanel.Controls.Add(showPasswordCheckBox)
        y += 40

        ' Quick host preset + tip
        localPresetButton.Text = "Use This PC (localhost)"
        localPresetButton.Size = New Size(176, 30)
        localPresetButton.Location = New Point(20, y)
        localPresetButton.FlatStyle = FlatStyle.Flat
        localPresetButton.BackColor = Color.FromArgb(240, 247, 243)
        localPresetButton.ForeColor = Color.FromArgb(20, 100, 60)
        localPresetButton.Cursor = Cursors.Hand
        localPresetButton.UseVisualStyleBackColor = False
        AddHandler localPresetButton.Click,
            Sub(sender, e)
                serverTextBox.Text = "localhost"
                portNumeric.Value = 3306
                databaseTextBox.Text = "cabreradb"
                statusLabel.ForeColor = Color.FromArgb(55, 75, 65)
                statusLabel.Text = "Filled Host PC defaults (localhost:3306). Click Test Connection to verify."
            End Sub
        contentPanel.Controls.Add(localPresetButton)

        Dim configPathNote As New Label With {
            .Text = "Device: " & Environment.MachineName,
            .AutoSize = True,
            .ForeColor = Color.Gray,
            .Font = New Font("Segoe UI", 8.5F),
            .Location = New Point(210, y + 7)
        }
        contentPanel.Controls.Add(configPathNote)
        y += 42

        ' Status panel
        Dim statusBox As New Panel With {
            .Location = New Point(20, y),
            .Size = New Size(478, 72),
            .BackColor = Color.FromArgb(245, 249, 247),
            .BorderStyle = BorderStyle.FixedSingle,
            .Padding = New Padding(10, 8, 10, 8)
        }
        statusLabel.Dock = DockStyle.Fill
        statusLabel.Font = New Font("Segoe UI", 8.75F)
        statusLabel.ForeColor = Color.FromArgb(45, 68, 56)
        statusLabel.Text = "Current endpoint: " & DatabaseConfig.GetDisplayEndpoint(current) & Environment.NewLine &
                           "Click 'Test Connection' to verify LAN reachability before saving."
        statusBox.Controls.Add(statusLabel)
        contentPanel.Controls.Add(statusBox)

        ' Footer buttons
        Dim footerPanel As New Panel With {
            .Dock = DockStyle.Bottom,
            .Height = 62,
            .BackColor = Color.FromArgb(248, 250, 248),
            .Padding = New Padding(20, 12, 20, 12)
        }

        testButton.Text = "Test Connection"
        testButton.Size = New Size(136, 36)
        testButton.Location = New Point(20, 13)
        testButton.FlatStyle = FlatStyle.Flat
        testButton.BackColor = Color.White
        testButton.ForeColor = Color.FromArgb(20, 100, 60)
        testButton.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        testButton.Cursor = Cursors.Hand
        testButton.UseVisualStyleBackColor = False
        AddHandler testButton.Click, AddressOf TestButton_Click

        closeDialogButton.Text = "Cancel"
        closeDialogButton.Size = New Size(96, 36)
        closeDialogButton.Location = New Point(268, 13)
        closeDialogButton.FlatStyle = FlatStyle.Flat
        closeDialogButton.BackColor = Color.FromArgb(236, 240, 242)
        closeDialogButton.ForeColor = Color.FromArgb(50, 62, 68)
        closeDialogButton.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        closeDialogButton.DialogResult = DialogResult.Cancel
        closeDialogButton.Cursor = Cursors.Hand
        closeDialogButton.UseVisualStyleBackColor = False

        saveButton.Text = "Save && Apply"
        saveButton.Size = New Size(124, 36)
        saveButton.Location = New Point(374, 13)
        saveButton.FlatStyle = FlatStyle.Flat
        saveButton.BackColor = Color.FromArgb(20, 100, 60)
        saveButton.ForeColor = Color.White
        saveButton.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        saveButton.Cursor = Cursors.Hand
        saveButton.UseVisualStyleBackColor = False
        AddHandler saveButton.Click, AddressOf SaveButton_Click

        AttachSmoothDialogButton(localPresetButton, 8.0F, contentPanel.BackColor)
        AttachSmoothDialogButton(testButton, 8.0F, footerPanel.BackColor)
        AttachSmoothDialogButton(closeDialogButton, 8.0F, footerPanel.BackColor)
        AttachSmoothDialogButton(saveButton, 8.0F, footerPanel.BackColor)

        footerPanel.Controls.AddRange({testButton, closeDialogButton, saveButton})

        Controls.Add(contentPanel)
        Controls.Add(footerPanel)
        Controls.Add(headerPanel)

        AcceptButton = saveButton
        CancelButton = closeDialogButton
        ThemedDialogStyler.Apply(Me)
    End Sub

    Private Function BuildDialogRoundPath(rect As RectangleF, radius As Single) As GraphicsPath
        Dim p As New GraphicsPath()
        Dim d As Single = Math.Max(1.0F, radius * 2.0F)
        d = Math.Min(d, Math.Min(rect.Width, rect.Height))
        If radius <= 0.0F OrElse rect.Width <= 0.0F OrElse rect.Height <= 0.0F Then
            p.AddRectangle(rect)
            p.CloseFigure()
            Return p
        End If
        p.AddArc(rect.Left, rect.Top, d, d, 180.0F, 90.0F)
        p.AddArc(rect.Right - d, rect.Top, d, d, 270.0F, 90.0F)
        p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0.0F, 90.0F)
        p.AddArc(rect.Left, rect.Bottom - d, d, d, 90.0F, 90.0F)
        p.CloseFigure()
        Return p
    End Function

    Private Sub SyncDialogButtonRegion(btn As Button, cornerRadius As Single)
        If btn Is Nothing OrElse btn.Width <= 1 OrElse btn.Height <= 1 Then Return
        Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(btn.Width), CSng(btn.Height))
        Using path As GraphicsPath = BuildDialogRoundPath(clipRect, cornerRadius + 1.0F)
            Dim oldRegion = btn.Region
            btn.Region = New Region(path)
            If oldRegion IsNot Nothing Then oldRegion.Dispose()
        End Using
    End Sub

    Private Sub AttachSmoothDialogButton(btn As Button, cornerRadius As Single, fallbackHostBg As Color)
        If btn Is Nothing Then Return

        btn.FlatStyle = FlatStyle.Flat
        btn.UseVisualStyleBackColor = False
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = Color.Transparent
        btn.FlatAppearance.MouseDownBackColor = Color.Transparent

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(btn, True, Nothing)
        Catch
        End Try

        SyncDialogButtonRegion(btn, cornerRadius)

        Dim tagKey As String = "SmoothDialogRoundedButton:" & cornerRadius.ToString(Globalization.CultureInfo.InvariantCulture)
        If btn.AccessibleDescription <> tagKey Then
            btn.AccessibleDescription = tagKey

            Dim isHovered As Boolean = False
            Dim isPressed As Boolean = False

            AddHandler btn.HandleCreated,
                Sub(sender, e)
                    SyncDialogButtonRegion(btn, cornerRadius)
                    btn.Invalidate()
                End Sub

            AddHandler btn.Resize,
                Sub(sender, e)
                    SyncDialogButtonRegion(btn, cornerRadius)
                    btn.Invalidate()
                End Sub

            AddHandler btn.EnabledChanged,
                Sub(sender, e)
                    If Not btn.Enabled Then
                        isHovered = False
                        isPressed = False
                    End If
                    btn.Invalidate()
                End Sub

            AddHandler btn.MouseEnter,
                Sub(sender, e)
                    If Not btn.Enabled Then Return
                    isHovered = True
                    btn.Invalidate()
                End Sub

            AddHandler btn.MouseLeave,
                Sub(sender, e)
                    isHovered = False
                    isPressed = False
                    btn.Invalidate()
                End Sub

            AddHandler btn.MouseDown,
                Sub(sender, e)
                    If btn.Enabled AndAlso e.Button = MouseButtons.Left Then
                        isPressed = True
                        btn.Invalidate()
                    End If
                End Sub

            AddHandler btn.MouseUp,
                Sub(sender, e)
                    isPressed = False
                    btn.Invalidate()
                End Sub

            AddHandler btn.Paint,
                Sub(sender, e)
                    If btn.ClientSize.Width <= 2 OrElse btn.ClientSize.Height <= 2 Then Return

                    Dim g As Graphics = e.Graphics
                    g.SmoothingMode = SmoothingMode.AntiAlias
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality
                    g.CompositingQuality = CompositingQuality.HighQuality
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic

                    Dim hostBg As Color = fallbackHostBg
                    If btn.Parent IsNot Nothing AndAlso btn.Parent.BackColor <> Color.Transparent Then
                        hostBg = btn.Parent.BackColor
                    End If
                    g.Clear(hostBg)

                    Dim baseFill As Color = If(btn.BackColor <> Color.Transparent, btn.BackColor, Color.White)
                    Dim fillColor As Color

                    If Not btn.Enabled Then
                        fillColor = Color.FromArgb(
                            Math.Min(255, (baseFill.R + 255) \ 2),
                            Math.Min(255, (baseFill.G + 255) \ 2),
                            Math.Min(255, (baseFill.B + 255) \ 2)
                        )
                    ElseIf isPressed Then
                        fillColor = Color.FromArgb(
                            Math.Max(0, baseFill.R - 18),
                            Math.Max(0, baseFill.G - 20),
                            Math.Max(0, baseFill.B - 16)
                        )
                    ElseIf isHovered Then
                        fillColor = Color.FromArgb(
                            Math.Max(0, Math.Min(255, baseFill.R - 8)),
                            Math.Max(0, Math.Min(255, baseFill.G - 8)),
                            Math.Max(0, Math.Min(255, baseFill.B - 6))
                        )
                    Else
                        fillColor = baseFill
                    End If

                    Dim drawRect As New RectangleF(1.0F, 1.0F, btn.ClientSize.Width - 2.0F, btn.ClientSize.Height - 2.0F)
                    Dim safeRadius As Single = Math.Min(cornerRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                    Using fillPath As GraphicsPath = BuildDialogRoundPath(drawRect, safeRadius),
                          brush As New SolidBrush(fillColor)
                        g.FillPath(brush, fillPath)
                    End Using

                    Dim textColor As Color = If(btn.ForeColor <> Color.Transparent, btn.ForeColor, Color.Black)
                    TextRenderer.DrawText(
                        g,
                        btn.Text,
                        btn.Font,
                        Rectangle.Round(drawRect),
                        textColor,
                        TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                    )
                End Sub
        End If

        btn.Invalidate()
    End Sub

    Private Function BuildSettingsFromInputs() As DatabaseSettings
        Dim intervalMs As Integer = 2000
        Select Case syncIntervalCombo.SelectedIndex
            Case 0
                intervalMs = 1000
            Case 1
                intervalMs = 2000
            Case 2
                intervalMs = 3000
            Case 3
                intervalMs = 5000
        End Select

        Return New DatabaseSettings With {
            .Server = serverTextBox.Text.Trim(),
            .Port = CUInt(portNumeric.Value),
            .Database = databaseTextBox.Text.Trim(),
            .Username = usernameTextBox.Text.Trim(),
            .Password = passwordTextBox.Text,
            .SslMode = Convert.ToString(sslModeCombo.SelectedItem),
            .SyncIntervalMs = intervalMs,
            .DeviceName = Environment.MachineName
        }
    End Function

    Private Async Sub TestButton_Click(sender As Object, e As EventArgs)
        If isTesting Then Return
        If String.IsNullOrWhiteSpace(serverTextBox.Text) Then
            statusLabel.ForeColor = Color.FromArgb(175, 45, 45)
            statusLabel.Text = "Enter the MySQL Host IP or hostname before testing."
            serverTextBox.Focus()
            Return
        End If

        Dim candidate = BuildSettingsFromInputs()
        isTesting = True
        testButton.Enabled = False
        saveButton.Enabled = False
        statusLabel.ForeColor = Color.FromArgb(55, 75, 65)
        statusLabel.Text = "Testing connection to " & DatabaseConfig.GetDisplayEndpoint(candidate) & "..."

        Try
            Dim result = Await Task.Run(Function() DatabaseConfig.TestConnection(candidate))
            If Me.IsDisposed Then Return

            If result.Success Then
                Dim schemaNote = If(result.SchemaReady, "Schema OK", "Core tables not initialized yet")
                Dim v001Note = If(result.V001Ready, "V001 active", "V001 missing")
                statusLabel.ForeColor = Color.FromArgb(20, 110, 62)
                statusLabel.Text = result.Message & Environment.NewLine &
                                   schemaNote & "  |  " & v001Note &
                                   If(result.ServerTime.HasValue, "  |  Server Time: " & result.ServerTime.Value.ToString("hh:mm:ss tt"), String.Empty)
            Else
                statusLabel.ForeColor = Color.FromArgb(175, 45, 45)
                statusLabel.Text = "Connection failed: " & result.Message
            End If
        Finally
            If Not Me.IsDisposed Then
                isTesting = False
                testButton.Enabled = True
                saveButton.Enabled = True
            End If
        End Try
    End Sub

    Private Sub SaveButton_Click(sender As Object, e As EventArgs)
        If String.IsNullOrWhiteSpace(serverTextBox.Text) Then
            ThemedMessageBox.Show(Me, "MySQL Host / LAN IP is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            serverTextBox.Focus()
            Return
        End If
        If String.IsNullOrWhiteSpace(databaseTextBox.Text) Then
            ThemedMessageBox.Show(Me, "Database name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            databaseTextBox.Focus()
            Return
        End If
        If String.IsNullOrWhiteSpace(usernameTextBox.Text) Then
            ThemedMessageBox.Show(Me, "MySQL username is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            usernameTextBox.Focus()
            Return
        End If

        Try
            Dim settings = BuildSettingsFromInputs()
            Dim savedPath = DatabaseConfig.Save(settings)
            ApplyDatabaseSettings(settings)
            SavedSettings = settings
            ThemedMessageBox.Show(
                Me,
                "Saved LAN database settings to:" & Environment.NewLine & savedPath & Environment.NewLine & Environment.NewLine &
                "Active server: " & DatabaseConfig.GetDisplayEndpoint(settings),
                "Settings Saved",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            ThemedMessageBox.Show(Me, "Could not save database settings: " & ex.Message, "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class