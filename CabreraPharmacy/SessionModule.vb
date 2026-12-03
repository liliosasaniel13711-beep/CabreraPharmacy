Imports MySql.Data.MySqlClient

Module SessionModule

    Public CurrentUserID As Integer
    Public CurrentUsername As String
    Public CurrentFullName As String
    Public CurrentStaffInitials As String
    Public CurrentRole As String

    Private Class PresentationAccount
        Public Property UserID As Integer
        Public Property Username As String
        Public Property FullName As String
        Public Property StaffInitials As String
        Public Property Role As String
    End Class

    Public Function ReceiptStaffInitials(staffInitials As String) As String
        If Not String.IsNullOrWhiteSpace(staffInitials) Then Return staffInitials.Trim().ToUpperInvariant()
        Return "STAFF"
    End Function

    Public Function CreatePresentationShortcutPanel(owner As Form) As Panel
        Dim panel As New Panel With {
            .Name = "presentationShortcutPanel",
            .BackColor = Color.FromArgb(20, 100, 60),
            .Size = New Size(140, 112),
            .Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        }
        Dim title As New Label With {
            .Text = "PRESENTATION MODE",
            .ForeColor = Color.FromArgb(210, 235, 220),
            .Font = New Font("Segoe UI", 7.0F, FontStyle.Bold),
            .TextAlign = ContentAlignment.MiddleLeft,
            .Location = New Point(4, 0),
            .Size = New Size(132, 18)
        }
        panel.Controls.Add(title)

        Dim roles As String() = {"Super Admin", "Admin", "Staff"}
        For index As Integer = 0 To roles.Length - 1
            Dim roleName = roles(index)
            Dim shortcut As New Button With {
                .Name = "presentationRole" & roleName.Replace(" ", String.Empty),
                .Text = "↪  " & roleName,
                .Tag = roleName,
                .Location = New Point(0, 19 + index * 30),
                .Size = New Size(140, 27),
                .BackColor = Color.FromArgb(24, 116, 68),
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
                .TextAlign = ContentAlignment.MiddleLeft,
                .Padding = New Padding(8, 0, 0, 0),
                .FlatStyle = FlatStyle.Flat,
                .UseVisualStyleBackColor = False,
                .Cursor = Cursors.Hand
            }
            shortcut.FlatAppearance.BorderSize = 0
            shortcut.FlatAppearance.MouseOverBackColor = Color.FromArgb(32, 132, 78)
            AddHandler shortcut.Click, Sub(sender, e) OpenPresentationRole(owner, CStr(DirectCast(sender, Button).Tag))
            panel.Controls.Add(shortcut)
        Next
        Return panel
    End Function

    Public Sub PositionPresentationShortcutPanel(panel As Panel, sidebar As Panel)
        If panel Is Nothing OrElse sidebar Is Nothing Then Return
        panel.SetBounds(14, sidebar.ClientSize.Height - 176, Math.Max(100, sidebar.ClientSize.Width - 28), 112)
        panel.BringToFront()
    End Sub
    Public Sub OpenPresentationRole(owner As Form, requestedRole As String)
        Try
            Dim account = FindPresentationAccount(requestedRole)
            If account Is Nothing Then
                ThemedMessageBox.Show(owner,
                    "No active " & requestedRole & " account is available for presentation mode.",
                    "Presentation shortcut",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)
                Return
            End If

            Dim previousUserID = CurrentUserID
            Dim previousUsername = CurrentUsername
            Dim previousFullName = CurrentFullName
            Dim previousStaffInitials = CurrentStaffInitials
            Dim previousRole = CurrentRole

            CurrentUserID = account.UserID
            CurrentUsername = account.Username
            CurrentFullName = account.FullName
            CurrentStaffInitials = account.StaffInitials
            CurrentRole = account.Role

            Try
                Dim page As Form
                Select Case NormalizeRole(account.Role)
                    Case "superadmin", "superadministrator"
                        page = New SuperAdmin()
                    Case "admin", "administrator"
                        page = New Admin()
                    Case "staff"
                        page = New Staff()
                    Case Else
                        Return
                End Select

                page.StartPosition = FormStartPosition.CenterParent
                page.ShowDialog(owner)
                page.Dispose()
            Finally
                CurrentUserID = previousUserID
                CurrentUsername = previousUsername
                CurrentFullName = previousFullName
                CurrentStaffInitials = previousStaffInitials
                CurrentRole = previousRole
            End Try
        Catch ex As Exception
            ThemedMessageBox.Show(owner,
                "Could not open the presentation role. " & ex.Message,
                "Presentation shortcut",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
        End Try
    End Sub

    Private Function FindPresentationAccount(requestedRole As String) As PresentationAccount
        Using connection = GetConnection()
            connection.Open()
            Using command As New MySqlCommand(
                "SELECT user_id, username, full_name, staff_initials, role " &
                "FROM users WHERE is_active = 1 ORDER BY user_id", connection)
                Using reader = command.ExecuteReader()
                    While reader.Read()
                        Dim role = reader.GetString("role")
                        If Not String.Equals(NormalizeRole(role), NormalizeRole(requestedRole), StringComparison.OrdinalIgnoreCase) Then Continue While

                        Return New PresentationAccount With {
                            .UserID = reader.GetInt32("user_id"),
                            .Username = reader.GetString("username"),
                            .FullName = reader.GetString("full_name"),
                            .StaffInitials = If(reader.IsDBNull(reader.GetOrdinal("staff_initials")), String.Empty, reader.GetString("staff_initials")),
                            .Role = role
                        }
                    End While
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    Private Function NormalizeRole(role As String) As String
        Return If(role, String.Empty).Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "")
    End Function

End Module

