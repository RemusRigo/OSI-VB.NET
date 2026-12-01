Imports modWindows, modHardware, SharedInterfaces

'--------------------------------------------------------------------------------------------------
' frmOSI: main window
'    Sidebar (brand, search, navigation, host + theme switch) on the left; on the right a header
'    (page title, WMI class + host, property filter, copy, refresh), a thin progress line and the
'    page itself (a module form embedded in pnlContent).
'
'    Keys: Ctrl+K search the sidebar, Ctrl+F filter the page, F5 refresh.
'--------------------------------------------------------------------------------------------------
Public Class frmOSI
   '-----------------------------------------------------------------------------------------------
   Implements IMainForm

   Public Sub SetTitle(text As String) Implements IMainForm.SetTitle
      Me.Text = text
   End Sub

   ' Progress: not shown. While a page loads its InfoView shows placeholder cards and
   ' "Collecting information…", so the pages' progress calls are accepted and ignored.
   Public Sub ResetProgress() Implements IMainForm.ResetProgress
   End Sub

   Public Sub SetProgressMax(value As Integer) Implements IMainForm.SetProgressMax
   End Sub

   Public Sub SetProgressValue(value As Integer) Implements IMainForm.SetProgressValue
   End Sub

   '-----------------------------------------------------------------------------------------------

   Private isRemote As Boolean = False
   Private remoteHost As String = ""
   Private remoteUser As String = ""
   Private remotePass As String = ""

   Private Function AppHasCommandLineArgs() As Boolean
      Return My.Application.CommandLineArgs.Count > 0
   End Function

   Private Sub ParseCommandLineArgs()
      For Each arg As String In My.Application.CommandLineArgs
         If arg.StartsWith("/", StringComparison.OrdinalIgnoreCase) Then
            Dim separatorIndex As Integer = arg.IndexOf(":"c)

            If separatorIndex > 0 Then
               Dim key As String = arg.Substring(1, separatorIndex - 1).ToLowerInvariant()
               Dim value As String = arg.Substring(separatorIndex + 1)

               Select Case key
                  Case "host"
                     remoteHost = value
                     MessageBox.Show("host" & remoteHost)
                  Case "user"
                     remoteUser = value
                     MessageBox.Show("user" & remoteUser)
                  Case "pass"
                     remotePass = value
                     MessageBox.Show("pass" & remotePass)
                  Case Else
                     ' Unknown switch - ignore or log
               End Select
            End If
         End If
      Next
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Navigation items

   ' Every item: its path ("Parent\Child"), icon, the WMI class it shows (header subtitle) and the
   ' form it opens. Use Nothing for categories (shown as captions: WINDOWS, HARDWARE).
   ' To add an item: create the form (implementing IModuleForm) and add one line here.
   Private ReadOnly navItems As (Path As String, Glyph As String, Source As String, CreateForm As Func(Of Form))() = {
      ("OS", Glyphs.Monitor, "Win32_OperatingSystem", Function() New frmOperatingSystem()),
      ("Windows", Nothing, Nothing, Nothing),
      ("Windows\Environment Variables", Glyphs.Code, "Win32_Environment", Function() New frmEnvironment()),
      ("Windows\User Account", Glyphs.People, "Win32_UserAccount", Function() New frmUserAccount()),
      ("Hardware", Nothing, Nothing, Nothing),
      ("Hardware\BaseBoard", Glyphs.Board, "Win32_BaseBoard", Function() New frmBaseBoard()),
      ("Hardware\BaseBoard\BIOS", Glyphs.Wrench, "Win32_BIOS", Function() New frmBaseBoardBIOS()),
      ("Hardware\Battery", Glyphs.Battery, "Win32_Battery", Function() New frmBattery()),
      ("Hardware\Disk Drive", Glyphs.HardDrive, "Win32_DiskDrive", Function() New frmDiskDrive()),
      ("Hardware\KeyBoard", Glyphs.Keyboard, "Win32_Keyboard", Function() New frmKeyBoard()),
      ("Hardware\Memory", Glyphs.Memory, "Win32_PhysicalMemory", Function() New frmMemory()),
      ("Hardware\Processor", Glyphs.Chip, "Win32_Processor", Function() New frmProcessor())
   }

   Private Function FindItem(path As String) As (Path As String, Glyph As String, Source As String, CreateForm As Func(Of Form))
      Return navItems.FirstOrDefault(Function(i) String.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase))
   End Function

   Private Shared Function LastPathSegment(path As String) As String
      Return path.Substring(path.LastIndexOf("\"c) + 1)
   End Function

   ' First item whose own name matches the search; Enter in the search box opens it.
   Private firstMatchPath As String

   ''' <summary>
   ''' Fills the sidebar, showing only items that match the search text (in their name or a
   ''' parent's name). Parents of matches stay visible; items whose own name matches are highlighted.
   ''' </summary>
   Private Sub BuildNav()
      Dim term As String = txtSearch.Text.Trim()
      Dim filtering As Boolean = term.Length > 0
      Dim hit = Function(s As String) s.Contains(term, StringComparison.OrdinalIgnoreCase)

      ' items with a form that match, plus every parent path of them
      Dim shown As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
      For Each item In navItems.Where(Function(i) i.CreateForm IsNot Nothing)
         If filtering AndAlso Not item.Path.Split("\"c).Any(hit) Then Continue For
         Dim p As String = item.Path
         Do
            shown.Add(p)
            Dim sep As Integer = p.LastIndexOf("\"c)
            If sep < 0 Then Exit Do
            p = p.Substring(0, sep)
         Loop
      Next

      firstMatchPath = Nothing
      Dim entries As New List(Of NavList.Entry)
      For Each item In navItems
         If Not shown.Contains(item.Path) Then Continue For
         Dim name As String = LastPathSegment(item.Path)
         If item.CreateForm Is Nothing Then
            entries.Add(New NavList.Entry With {.Path = item.Path, .Text = name, .IsCaption = True})
         Else
            ' indent under parent items that have a form (BIOS under BaseBoard), not under captions
            Dim depth As Integer = navItems.Count(Function(o) o.CreateForm IsNot Nothing AndAlso
                                                      item.Path.StartsWith(o.Path & "\", StringComparison.OrdinalIgnoreCase))
            Dim isMatch As Boolean = filtering AndAlso hit(name)
            If isMatch AndAlso firstMatchPath Is Nothing Then firstMatchPath = item.Path
            entries.Add(New NavList.Entry With {.Path = item.Path, .Text = name, .Glyph = item.Glyph, .Depth = depth, .IsMatch = isMatch})
         End If
      Next

      navList.SetEntries(entries)
      txtSearch.NoMatch = filtering AndAlso entries.Count = 0
   End Sub

   Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs)
      BuildNav()
   End Sub

   Private Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs)
      Select Case e.KeyCode
         Case Keys.Down
            navList.FocusFirstItem()
            e.SuppressKeyPress = True
         Case Keys.Enter
            ' open the first matching item (or, without a search, the first item)
            Dim path As String = If(firstMatchPath, navItems.FirstOrDefault(Function(i) i.CreateForm IsNot Nothing AndAlso
                                                       (txtSearch.Text.Trim().Length = 0 OrElse i.Path.Contains(txtSearch.Text.Trim(), StringComparison.OrdinalIgnoreCase))).Path)
            If path IsNot Nothing Then ShowModuleForm(path)
            e.SuppressKeyPress = True
         Case Keys.Escape
            txtSearch.Box.Clear()
            e.SuppressKeyPress = True
      End Select
   End Sub

   Private Sub navList_ItemActivated(path As String) Handles navList.ItemActivated
      ShowModuleForm(path)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Pages

   Private currentPath As String
   Private currentSource As String
   Private pageView As InfoView         ' the open page's property view (filter, copy, counts)

   ''' <summary>Creates the form for a path and embeds it in the content area. Categories are ignored.</summary>
   Public Sub ShowModuleForm(path As String)
      Dim item = FindItem(path)
      If item.CreateForm Is Nothing Then Return

      ' close the previous page
      For Each old As Control In pnlContent.Controls.Cast(Of Control)().ToList()
         pnlContent.Controls.Remove(old)
         old.Dispose()
      Next
      If pageView IsNot Nothing Then RemoveHandler pageView.ContentChanged, AddressOf PageView_ContentChanged
      pageView = Nothing

      currentPath = item.Path
      currentSource = item.Source
      navList.SelectedPath = item.Path
      txtFilter.Box.Clear()
      Me.Text = "OSI"

      Dim frmChild As Form = item.CreateForm()

      Dim moduleForm As IModuleForm = TryCast(frmChild, IModuleForm)
      If moduleForm IsNot Nothing Then
         moduleForm.MainForm = Me
         If isRemote Then
            moduleForm.RemoteHost = remoteHost
            moduleForm.RemoteUser = remoteUser
            moduleForm.RemotePass = remotePass
         End If
      End If

      ' Embed the form inside the content area
      frmChild.TopLevel = False
      frmChild.FormBorderStyle = FormBorderStyle.None
      frmChild.Dock = DockStyle.Fill
      frmChild.BackColor = Theme.Current.Back
      pnlContent.Controls.Add(frmChild)
      frmChild.Show()

      pageView = FindInfoView(frmChild)
      If pageView IsNot Nothing Then AddHandler pageView.ContentChanged, AddressOf PageView_ContentChanged
      pnlHeader.Invalidate()
   End Sub

   Private Shared Function FindInfoView(parent As Control) As InfoView
      For Each c As Control In parent.Controls
         If TypeOf c Is InfoView Then Return DirectCast(c, InfoView)
         Dim inner As InfoView = FindInfoView(c)
         If inner IsNot Nothing Then Return inner
      Next
      Return Nothing
   End Function

   Private Sub PageView_ContentChanged(sender As Object, e As EventArgs)
      pnlHeader.Invalidate()
   End Sub

   Private Sub txtFilter_TextChanged(sender As Object, e As EventArgs)
      If pageView IsNot Nothing Then pageView.FilterText = txtFilter.Text
   End Sub

   Private Sub txtFilter_KeyDown(sender As Object, e As KeyEventArgs)
      If e.KeyCode = Keys.Escape Then
         txtFilter.Box.Clear()
         e.SuppressKeyPress = True
      ElseIf e.KeyCode = Keys.Down AndAlso pageView IsNot Nothing Then
         pageView.Focus()
         e.SuppressKeyPress = True
      End If
   End Sub

   Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
      If currentPath IsNot Nothing Then ShowModuleForm(currentPath)
   End Sub

   Private Sub btnCopy_Click(sender As Object, e As EventArgs) Handles btnCopy.Click
      pageView?.CopyAll()
   End Sub

   Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
      Select Case keyData
         Case Keys.Control Or Keys.F
            txtFilter.Box.Focus()
            txtFilter.Box.SelectAll()
            Return True
         Case Keys.Control Or Keys.K, Keys.Control Or Keys.E
            txtSearch.Box.Focus()
            txtSearch.Box.SelectAll()
            Return True
         Case Keys.F5
            btnRefresh_Click(Me, EventArgs.Empty)
            Return True
      End Select
      Return MyBase.ProcessCmdKey(msg, keyData)
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Painting: brand, header, footer

   Private Sub pnlBrand_Paint(sender As Object, e As PaintEventArgs) Handles pnlBrand.Paint
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
      Theme.FillRounded(g, p.Accent, New RectangleF(18, 19, 34, 34), 9)
      Theme.DrawGlyph(g, Glyphs.Brand, 13, p.AccentText, New Rectangle(18, 19, 34, 34))
      TextRenderer.DrawText(g, "OSI", Theme.DisplayFont(13.5F), New Rectangle(62, 15, 160, 24), p.Text, Theme.TextLine)
      TextRenderer.DrawText(g, "System information", Theme.UiFont(8.5F), New Rectangle(62, 38, 170, 18), p.TextFaint, Theme.TextLine)
   End Sub

   Private Sub pnlHeader_Paint(sender As Object, e As PaintEventArgs) Handles pnlHeader.Paint
      If currentPath Is Nothing Then Return
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      Dim right As Integer = txtFilter.Left - 16

      TextRenderer.DrawText(g, LastPathSegment(currentPath), Theme.DisplayFont(18), New Rectangle(28, 14, right - 28, 38), p.Text, Theme.TextLine)

      ' subtitle: WMI class · host · property count
      Dim host As String = If(isRemote AndAlso remoteHost <> "", remoteHost, Environment.MachineName)
      Dim parts As New List(Of String) From {currentSource, host}
      If pageView IsNot Nothing AndAlso pageView.RowCount > 0 Then
         parts.Add(If(pageView.ShownRowCount = pageView.RowCount,
                      pageView.RowCount & " properties",
                      pageView.ShownRowCount & " of " & pageView.RowCount & " properties"))
      End If
      TextRenderer.DrawText(g, String.Join("  ·  ", parts), Theme.UiFont(9), New Rectangle(29, 50, right - 29, 20), p.TextDim, Theme.TextLine)
   End Sub

   Private Sub pnlFooter_Paint(sender As Object, e As PaintEventArgs) Handles pnlFooter.Paint
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      Using pen As New Pen(p.Border)
         g.DrawLine(pen, 14, 0, pnlFooter.Width - 14, 0)
      End Using
      Dim remote As Boolean = isRemote AndAlso remoteHost <> ""
      Theme.DrawGlyph(g, If(remote, Glyphs.Globe, Glyphs.ThisPC), 12, p.TextDim, New Rectangle(16, 0, 26, pnlFooter.Height))
      Dim textWidth As Integer = btnTheme.Left - 54
      TextRenderer.DrawText(g, If(remote, "Remote computer", "This computer"), Theme.UiFont(7.75F), New Rectangle(48, 10, textWidth, 16), p.TextFaint, Theme.TextLine)
      TextRenderer.DrawText(g, If(remote, remoteHost, Environment.MachineName), Theme.UiFont(9, FontStyle.Bold), New Rectangle(48, 26, textWidth, 20), p.Text, Theme.TextLine)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Theme

   Private Sub btnTheme_Click(sender As Object, e As EventArgs) Handles btnTheme.Click
      Theme.Current = If(Theme.Current.IsDark, Theme.Light, Theme.Dark)
      Theme.SaveTheme(Theme.Current)
   End Sub

   Private Sub Theme_Changed(sender As Object, e As EventArgs)
      ApplyTheme()
   End Sub

   ''' <summary>Colours the panels and the open page from Theme.Current (custom controls paint themselves).</summary>
   Private Sub ApplyTheme()
      Dim p As Palette = Theme.Current
      BackColor = p.Back
      For Each c As Control In {pnlSidebar, pnlBrand, pnlSearch, pnlFooter}
         c.BackColor = p.Sidebar
      Next
      pnlDivider.BackColor = p.Border
      For Each c As Control In {pnlMain, pnlHeader, pnlContent}
         c.BackColor = p.Back
      Next
      For Each c As Control In pnlContent.Controls
         c.BackColor = p.Back
      Next
      btnTheme.Glyph = If(p.IsDark, Glyphs.Sun, Glyphs.Moon)
      btnTheme.ToolTipText = If(p.IsDark, "Switch to light", "Switch to dark")
      Theme.ThemeScrollbars(navList)
      Theme.ThemeTitleBar(Me, p.Back)
      Invalidate(True)
   End Sub

   '-----------------------------------------------------------------------------------------------

   Private Sub frmMain_Load(sender As Object, e As EventArgs) Handles MyBase.Load
      If AppHasCommandLineArgs() Then
         isRemote = True
         ParseCommandLineArgs()
      Else
         isRemote = False
      End If

      ' resize
      Me.Width = Screen.PrimaryScreen.WorkingArea.Width * 0.75 ' 75%
      Me.Height = Screen.PrimaryScreen.WorkingArea.Height * 0.75
      ' recenter
      Me.StartPosition = FormStartPosition.Manual
      Me.Left = (Screen.PrimaryScreen.WorkingArea.Width - Me.Width) / 2
      Me.Top = (Screen.PrimaryScreen.WorkingArea.Height - Me.Height) / 2

      Me.Font = Theme.UiFont(9)
      AddHandler txtSearch.Box.TextChanged, AddressOf txtSearch_TextChanged
      AddHandler txtSearch.Box.KeyDown, AddressOf txtSearch_KeyDown
      AddHandler txtFilter.Box.TextChanged, AddressOf txtFilter_TextChanged
      AddHandler txtFilter.Box.KeyDown, AddressOf txtFilter_KeyDown
      AddHandler Theme.Changed, AddressOf Theme_Changed
      AddHandler pnlHeader.Resize, Sub() pnlHeader.Invalidate()

      Theme.Current = Theme.LoadSavedTheme()
      ApplyTheme()
      BuildNav()

      ' auto-start
      ShowModuleForm("OS")
   End Sub

   Private Sub frmOSI_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
      RemoveHandler Theme.Changed, AddressOf Theme_Changed
   End Sub

End Class
