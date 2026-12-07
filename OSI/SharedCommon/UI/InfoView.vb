'--------------------------------------------------------------------------------------------------
' OSI: SharedCommon: InfoView
'    Shows "label: value" properties as cards. Replaces the ListViews on every page.
'
'    Data: AddRow(group, label, value)
'       group = one instance (e.g. "Processor #1"); shown as a heading when there is more than one
'       a row with an empty value starts a new card titled with its label (the old section rows)
'
'    Cards are stacked in one column (MaxColumns; up to 3 if raised). Rows can be hovered, selected (click,
'    arrow keys), copied (Ctrl+C, double-click, right-click menu) and filtered (FilterText).
'    © Remus Rigo
'--------------------------------------------------------------------------------------------------

Imports System.ComponentModel
Imports System.Drawing.Drawing2D

Public Class InfoView
   Inherits ScrollableControl

   Private Class Row
      Public Label As String
      Public Value As String
      Public Bounds As Rectangle          ' content coordinates, set by layout
      Public Card As Card
      Public LabelPixels As Integer       ' measured width of Label (once, when added)
   End Class

   Private Class Card
      Public Title As String              ' Nothing = rows added before any section row
      Public Rows As New List(Of Row)
      Public Shown As New List(Of Row)    ' rows that pass the filter
      Public Bounds As Rectangle
      Public LabelWidth As Integer
      Public DisplayTitle As String
   End Class

   Private Class Group
      Public Name As String
      Public Cards As New List(Of Card)
      Public HeadingBounds As Rectangle
      Public ShowHeading As Boolean
   End Class

   Private ReadOnly groups As New List(Of Group)
   Private ReadOnly shownRows As New List(Of Row)       ' visible rows in display order (keyboard navigation)
   Private hoverRow As Row
   Private selectedRow As Row
   Private _filter As String = ""
   Private _loading As Boolean = True
   Private ReadOnly loadWatch As Stopwatch = Stopwatch.StartNew()   ' runs from creation (or a reload) to LoadComplete
   Private _loadTime As TimeSpan?

   Private ReadOnly layoutTimer As New Timer With {.Interval = 15}
   Private ReadOnly toastTimer As New Timer With {.Interval = 1300}
   Private toastText As String
   Private ReadOnly tip As New ToolTip With {.InitialDelay = 600, .ReshowDelay = 200}
   Private tipRow As Row
   Private ReadOnly menu As New ContextMenuStrip()

   ' layout metrics
   Private Const Pad As Integer = 20
   Private Const Gap As Integer = 14
   Private Const MaxColumns As Integer = 1       ' cards side by side when the page is wide enough (1 = always one column)
   Private Const MinColumn As Integer = 400
   Private Const HeaderHeight As Integer = 42
   Private Const RowHeight As Integer = 28
   Private Const HeadingHeight As Integer = 36

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
               ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
      AutoScroll = True
      TabStop = True

      AddHandler layoutTimer.Tick, Sub()
                                      layoutTimer.Stop()
                                      DoLayout()
                                   End Sub
      AddHandler toastTimer.Tick, Sub()
                                     toastTimer.Stop()
                                     toastText = Nothing
                                     Invalidate()
                                  End Sub
      AddHandler Theme.Changed, AddressOf OnThemeChanged

      menu.Items.Add("Copy value", Nothing, Sub() CopyText(selectedRow?.Value, "Value copied"))
      menu.Items.Add("Copy row", Nothing, Sub() CopyText(RowText(selectedRow), "Row copied"))
      menu.Items.Add("Copy card", Nothing, Sub() CopyText(CardText(selectedRow?.Card), "Card copied"))
      menu.Items.Add(New ToolStripSeparator())
      menu.Items.Add("Copy everything", Nothing, Sub() CopyAll())
   End Sub

   Protected Overrides Sub Dispose(disposing As Boolean)
      If disposing Then
         RemoveHandler Theme.Changed, AddressOf OnThemeChanged
         layoutTimer.Dispose()
         toastTimer.Dispose()
         tip.Dispose()
         menu.Dispose()
      End If
      MyBase.Dispose(disposing)
   End Sub

   Private Sub OnThemeChanged(sender As Object, e As EventArgs)
      ThemeScrollbarsNow()
      Invalidate()
   End Sub

   Protected Overrides Sub OnHandleCreated(e As EventArgs)
      MyBase.OnHandleCreated(e)
      ThemeScrollbarsNow()
   End Sub

   Private Sub ThemeScrollbarsNow()
      Theme.ThemeScrollbars(Me)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Data

   ''' <summary>Removes everything and shows the "collecting" placeholder until LoadComplete.</summary>
   Public Sub Clear()
      If IsDisposed Then Return
      groups.Clear()
      shownRows.Clear()
      hoverRow = Nothing
      selectedRow = Nothing
      ' a reload (e.g. a device pill) restarts the clock; the first load keeps the one started at creation
      If Not _loading Then loadWatch.Restart()
      _loadTime = Nothing
      _loading = True
      AutoScrollPosition = Point.Empty
      DoLayout()
   End Sub

   ''' <summary>Adds one property. An empty value starts a new card titled with the label.</summary>
   Public Sub AddRow(groupName As String, label As String, value As String)
      If IsDisposed Then Return
      groupName = If(groupName, "").Trim()
      Dim grp As Group = groups.FirstOrDefault(Function(x) x.Name = groupName)
      If grp Is Nothing Then
         grp = New Group With {.Name = groupName}
         groups.Add(grp)
      End If

      If String.IsNullOrWhiteSpace(value) Then
         grp.Cards.Add(New Card With {.Title = If(String.IsNullOrWhiteSpace(label), "More", label.Trim())})
      Else
         If grp.Cards.Count = 0 Then grp.Cards.Add(New Card With {.Title = Nothing})
         Dim c As Card = grp.Cards(grp.Cards.Count - 1)
         Dim text As String = If(label, "").Trim()
         c.Rows.Add(New Row With {.Label = text, .Value = value.Trim(), .Card = c,
                                  .LabelPixels = TextRenderer.MeasureText(text, Theme.UiFont(9), Size.Empty, Theme.TextMeasure).Width})
      End If

      ScheduleLayout()
   End Sub

   ''' <summary>Call when the page has finished loading (ends the placeholder, shows "no data" if empty).</summary>
   Public Sub LoadComplete()
      If IsDisposed Then Return
      If _loading Then
         loadWatch.Stop()
         _loadTime = loadWatch.Elapsed
      End If
      _loading = False
      ScheduleLayout()
   End Sub

   ''' <summary>How long the last load took (Nothing while loading).</summary>
   <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public ReadOnly Property LoadTime As TimeSpan?
      Get
         Return _loadTime
      End Get
   End Property

   ''' <summary>Shows only rows whose label or value contains this text (cards whose title matches show all rows).</summary>
   <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property FilterText As String
      Get
         Return _filter
      End Get
      Set(value As String)
         value = If(value, "").Trim()
         If value = _filter Then Return
         _filter = value
         AutoScrollPosition = Point.Empty
         DoLayout()
      End Set
   End Property

   Public ReadOnly Property RowCount As Integer
      Get
         Return groups.Sum(Function(g) g.Cards.Sum(Function(c) c.Rows.Count))
      End Get
   End Property

   Public ReadOnly Property ShownRowCount As Integer
      Get
         Return shownRows.Count
      End Get
   End Property

   ''' <summary>Raised after every layout (rows added, filtered, resized).</summary>
   Public Event ContentChanged As EventHandler

   '-----------------------------------------------------------------------------------------------
   ' Layout

   Private Sub ScheduleLayout()
      If Not layoutTimer.Enabled Then layoutTimer.Start()
   End Sub

   Private Function Matches(s As String) As Boolean
      Return _filter.Length = 0 OrElse (s IsNot Nothing AndAlso s.Contains(_filter, StringComparison.OrdinalIgnoreCase))
   End Function

   Private Sub DoLayout()
      layoutTimer.Stop()
      shownRows.Clear()

      Dim avail As Integer = Math.Max(200, ClientSize.Width - 2 * Pad)
      Dim cols As Integer = Math.Max(1, Math.Min(MaxColumns, (avail + Gap) \ (MinColumn + Gap)))
      Dim colWidth As Integer = (avail - Gap * (cols - 1)) \ cols

      ' which cards / rows pass the filter
      For Each grp In groups
         For Each c In grp.Cards
            c.Shown.Clear()
            Dim titleHit As Boolean = _filter.Length > 0 AndAlso c.Title IsNot Nothing AndAlso Matches(c.Title)
            For Each r In c.Rows
               If titleHit OrElse Matches(r.Label) OrElse Matches(r.Value) Then c.Shown.Add(r)
            Next
         Next
      Next

      Dim visibleGroups = groups.Where(Function(g) g.Cards.Any(Function(c) c.Shown.Count > 0)).ToList()
      Dim headings As Boolean = groups.Count > 1

      ' one label column for every card, so the values line up down the whole page:
      ' as wide as the longest visible label, at most 45% of a card
      Dim longest As Integer = 0
      For Each grp In visibleGroups
         For Each c In grp.Cards
            For Each r In c.Shown
               longest = Math.Max(longest, r.LabelPixels)
            Next
         Next
      Next
      Dim labelWidth As Integer = Math.Max(90, Math.Min(longest + 18, CInt(colWidth * 0.45)))

      ' Cards are placed in the shortest column (masonry). A group heading starts a new block below
      ' everything placed so far; groups without a heading keep flowing into the same columns.
      Dim colY(cols - 1) As Integer
      For i As Integer = 0 To cols - 1 : colY(i) = Pad : Next
      Dim placed As New List(Of Card)

      For Each grp In visibleGroups
         Dim cards = grp.Cards.Where(Function(c) c.Shown.Count > 0).ToList()

         ' a group made of one untitled card: the card takes the group's name, no heading
         Dim oneCard As Boolean = grp.Cards.Count = 1 AndAlso grp.Cards(0).Title Is Nothing
         grp.ShowHeading = headings AndAlso Not oneCard AndAlso grp.Name.Length > 0
         If grp.ShowHeading Then
            Dim y As Integer = If(placed.Count = 0, Pad, colY.Max() - Gap + 22)
            grp.HeadingBounds = New Rectangle(Pad, y, avail, HeadingHeight)
            y += HeadingHeight + 4
            For i As Integer = 0 To cols - 1 : colY(i) = y : Next
         End If

         For Each c In cards
            placed.Add(c)
            c.DisplayTitle = If(c.Title, If(oneCard AndAlso grp.Name.Length > 0, grp.Name, "General"))

            Dim col As Integer = Array.IndexOf(colY, colY.Min())
            Dim h As Integer = HeaderHeight + c.Shown.Count * RowHeight + 8
            c.Bounds = New Rectangle(Pad + col * (colWidth + Gap), colY(col), colWidth, h)
            colY(col) += h + Gap

            c.LabelWidth = labelWidth

            For i As Integer = 0 To c.Shown.Count - 1
               c.Shown(i).Bounds = New Rectangle(c.Bounds.X, c.Bounds.Y + HeaderHeight + i * RowHeight, c.Bounds.Width, RowHeight)
            Next
         Next

      Next

      ' keyboard order: reading order (top to bottom, left to right)
      shownRows.AddRange(placed.OrderBy(Function(c) c.Bounds.Y).ThenBy(Function(c) c.Bounds.X).SelectMany(Function(c) c.Shown))

      If selectedRow IsNot Nothing AndAlso Not shownRows.Contains(selectedRow) Then selectedRow = Nothing
      If hoverRow IsNot Nothing AndAlso Not shownRows.Contains(hoverRow) Then hoverRow = Nothing

      Dim total As Integer = colY.Max() - Gap + Pad
      AutoScrollMinSize = New Size(0, If(placed.Count = 0, 0, total))
      Invalidate()
      RaiseEvent ContentChanged(Me, EventArgs.Empty)
   End Sub

   Protected Overrides Sub OnResize(e As EventArgs)
      MyBase.OnResize(e)
      DoLayout()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Painting

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      g.Clear(p.Back)
      g.SmoothingMode = SmoothingMode.AntiAlias

      If shownRows.Count = 0 Then
         PaintEmpty(g, p)
         PaintToast(g, p)
         Return
      End If

      Dim offset As Point = AutoScrollPosition
      g.TranslateTransform(offset.X, offset.Y)
      Dim view As New Rectangle(-offset.X, -offset.Y, ClientSize.Width, ClientSize.Height)

      For Each grp In groups
         If grp.ShowHeading AndAlso grp.HeadingBounds.IntersectsWith(view) Then PaintHeading(g, p, grp)
         For Each c In grp.Cards
            If c.Shown.Count > 0 AndAlso c.Bounds.IntersectsWith(view) Then PaintCard(g, p, c, view)
         Next
      Next

      g.ResetTransform()
      PaintToast(g, p)
   End Sub

   Private Sub PaintHeading(g As Graphics, p As Palette, grp As Group)
      Dim r = grp.HeadingBounds
      Dim font = Theme.DisplayFont(12.5F, FontStyle.Bold)
      Dim w As Integer = TextRenderer.MeasureText(grp.Name, font, Size.Empty, Theme.TextMeasure).Width
      TextRenderer.DrawText(g, grp.Name, font, New Rectangle(r.X + 2, r.Y, w + 4, r.Height), p.Text, Theme.TextLine)
      Using pen As New Pen(p.Border)
         g.DrawLine(pen, r.X + w + 18, r.Y + r.Height \ 2 + 1, r.Right, r.Y + r.Height \ 2 + 1)
      End Using
   End Sub

   Private Sub PaintCard(g As Graphics, p As Palette, c As Card, view As Rectangle)
      Dim b As Rectangle = c.Bounds
      Theme.FillRounded(g, p.Card, New RectangleF(b.X, b.Y, b.Width - 1, b.Height - 1), 10)
      Theme.DrawRounded(g, p.Border, New RectangleF(b.X + 0.5F, b.Y + 0.5F, b.Width - 2, b.Height - 2), 10)

      ' header: accent tick, title, row count
      Dim hdr As New Rectangle(b.X + 16, b.Y, b.Width - 32, HeaderHeight)
      Theme.FillRounded(g, p.Accent, New RectangleF(b.X + 16, b.Y + HeaderHeight \ 2 - 6, 3, 12), 1.5F)
      TextRenderer.DrawText(g, c.DisplayTitle, Theme.UiFont(9.75F, FontStyle.Bold),
                            New Rectangle(hdr.X + 11, hdr.Y, hdr.Width - 60, hdr.Height), p.Text, Theme.TextLine)
      Dim count As String = If(c.Shown.Count = c.Rows.Count, c.Rows.Count.ToString(), $"{c.Shown.Count} of {c.Rows.Count}")
      TextRenderer.DrawText(g, count, Theme.UiFont(8.5F), hdr, p.TextFaint,
                            TextFormatFlags.Right Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPadding Or TextFormatFlags.PreserveGraphicsTranslateTransform)
      Using pen As New Pen(p.Divider)
         g.DrawLine(pen, b.X + 1, b.Y + HeaderHeight - 1, b.Right - 2, b.Y + HeaderHeight - 1)
      End Using

      For i As Integer = 0 To c.Shown.Count - 1
         Dim r As Row = c.Shown(i)
         If Not r.Bounds.IntersectsWith(view) Then Continue For
         PaintRow(g, p, r, c, i = c.Shown.Count - 1)
      Next
   End Sub

   Private Sub PaintRow(g As Graphics, p As Palette, r As Row, c As Card, isLast As Boolean)
      Dim b As Rectangle = r.Bounds
      Dim inner As New RectangleF(b.X + 6, b.Y + 2, b.Width - 13, b.Height - 4)

      If r Is selectedRow Then
         Theme.FillRounded(g, p.AccentSoft, inner, 6)
      ElseIf r Is hoverRow Then
         Theme.FillRounded(g, p.Hover, inner, 6)
      ElseIf Not isLast Then
         Using pen As New Pen(p.Divider)
            g.DrawLine(pen, b.X + 16, b.Bottom - 1, b.Right - 17, b.Bottom - 1)
         End Using
      End If

      Dim labelRect As New Rectangle(b.X + 16, b.Y, c.LabelWidth - 10, b.Height)
      Dim valueRect As New Rectangle(b.X + 16 + c.LabelWidth, b.Y, b.Width - 32 - c.LabelWidth, b.Height)
      Dim font = Theme.UiFont(9)

      PaintMatch(g, p, r.Label, font, labelRect)
      PaintMatch(g, p, r.Value, font, valueRect)

      TextRenderer.DrawText(g, r.Label, font, labelRect, p.TextDim, Theme.TextLine)
      TextRenderer.DrawText(g, r.Value, font, valueRect, ValueColor(p, r.Value), Theme.TextLine)
   End Sub

   ''' <summary>
   ''' Only status words get a colour (OK = green, problems = red). Empty-ish answers (False, No,
   ''' Unknown...) are dimmed; True/Yes stay neutral, because "Disabled: True" is not good news.
   ''' </summary>
   Private Shared Function ValueColor(p As Palette, value As String) As Color
      Select Case value.ToLowerInvariant()
         Case "ok"
            Return p.Good
         Case "error", "degraded", "pred fail", "nonrecover", "lost comm", "stressed", "no contact"
            Return p.Bad
         Case "false", "no", "unknown", "n/a", "not supported", "not available"
            Return p.TextFaint
         Case Else
            Return p.Text
      End Select
   End Function

   ''' <summary>Highlights the part of the text that matches the filter.</summary>
   Private Sub PaintMatch(g As Graphics, p As Palette, text As String, font As Font, r As Rectangle)
      If _filter.Length = 0 OrElse String.IsNullOrEmpty(text) Then Return
      Dim at As Integer = text.IndexOf(_filter, StringComparison.OrdinalIgnoreCase)
      If at < 0 Then Return
      Dim x As Integer = If(at = 0, 0, TextRenderer.MeasureText(g, text.Substring(0, at), font, Size.Empty, Theme.TextMeasure).Width)
      Dim w As Integer = TextRenderer.MeasureText(g, text.Substring(at, _filter.Length), font, Size.Empty, Theme.TextMeasure).Width
      If x >= r.Width Then Return
      w = Math.Min(w, r.Width - x)
      Theme.FillRounded(g, p.Match, New RectangleF(r.X + x - 1, r.Y + 5, w + 2, r.Height - 10), 3)
   End Sub

   Private Sub PaintEmpty(g As Graphics, p As Palette)
      If _loading Then
         ' skeleton: two cards with grey bars while the data is being collected
         Dim avail As Integer = Math.Max(200, ClientSize.Width - 2 * Pad)
         Dim cols As Integer = Math.Max(1, Math.Min(MaxColumns, (avail + Gap) \ (MinColumn + Gap)))
         Dim w As Integer = (avail - Gap * (cols - 1)) \ cols
         For c As Integer = 0 To cols - 1
            Dim b As New Rectangle(Pad + c * (w + Gap), Pad, w, HeaderHeight + 6 * RowHeight + 8)
            Theme.FillRounded(g, p.Card, New RectangleF(b.X, b.Y, b.Width - 1, b.Height - 1), 10)
            Theme.DrawRounded(g, p.Border, New RectangleF(b.X + 0.5F, b.Y + 0.5F, b.Width - 2, b.Height - 2), 10)
            Theme.FillRounded(g, p.Hover, New RectangleF(b.X + 16, b.Y + 15, 110, 12), 6)
            For i As Integer = 0 To 5
               Dim ry As Integer = b.Y + HeaderHeight + i * RowHeight + 9
               Theme.FillRounded(g, p.Divider, New RectangleF(b.X + 16, ry, 90 + (i * 23) Mod 50, 10), 5)
               Theme.FillRounded(g, p.Divider, New RectangleF(b.X + 16 + w * 0.42F, ry, 120 + (i * 37) Mod 90, 10), 5)
            Next
         Next
         TextRenderer.DrawText(g, "Collecting information…", Theme.UiFont(9), New Rectangle(0, Pad + HeaderHeight + 6 * RowHeight + 24, ClientSize.Width, 24), p.TextFaint, Theme.TextCentered)
         Return
      End If

      Dim msg As String
      Dim detail As String
      If RowCount = 0 Then
         msg = "Nothing to show"
         detail = "Windows reported no information for this item."
      Else
         msg = "No matches"
         detail = $"No property contains ""{_filter}""."
      End If
      Dim mid As Integer = ClientSize.Height \ 2 - 40
      Theme.DrawGlyph(g, If(RowCount = 0, Glyphs.Board, Glyphs.Search), 22, p.TextFaint, New Rectangle(0, mid - 40, ClientSize.Width, 40))
      TextRenderer.DrawText(g, msg, Theme.DisplayFont(12.5F), New Rectangle(0, mid + 6, ClientSize.Width, 28), p.Text, Theme.TextCentered)
      TextRenderer.DrawText(g, detail, Theme.UiFont(9), New Rectangle(0, mid + 34, ClientSize.Width, 22), p.TextDim, Theme.TextCentered)
   End Sub

   Private Sub PaintToast(g As Graphics, p As Palette)
      If toastText Is Nothing Then Return
      Dim font = Theme.UiFont(9, FontStyle.Bold)
      Dim sz As Size = TextRenderer.MeasureText(toastText, font, Size.Empty, Theme.TextMeasure)
      Dim r As New Rectangle((ClientSize.Width - sz.Width - 36) \ 2, ClientSize.Height - 54, sz.Width + 36, 32)
      g.SmoothingMode = SmoothingMode.AntiAlias
      Theme.FillRounded(g, p.Text, New RectangleF(r.X, r.Y, r.Width, r.Height), 16)
      TextRenderer.DrawText(g, toastText, font, r, p.Back, Theme.TextCentered)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Mouse + keyboard

   Private Function RowAt(clientPoint As Point) As Row
      Dim pt As New Point(clientPoint.X - AutoScrollPosition.X, clientPoint.Y - AutoScrollPosition.Y)
      Return shownRows.FirstOrDefault(Function(r) r.Bounds.Contains(pt))
   End Function

   Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
      MyBase.OnMouseMove(e)
      Dim r As Row = RowAt(e.Location)
      If r IsNot hoverRow Then
         hoverRow = r
         Invalidate()
         UpdateTip(r)
      End If
   End Sub

   ''' <summary>Tooltip with the full value when it doesn't fit in its column.</summary>
   Private Sub UpdateTip(r As Row)
      If r Is tipRow Then Return
      tipRow = r
      Dim text As String = Nothing
      If r IsNot Nothing Then
         Dim room As Integer = r.Bounds.Width - 32 - r.Card.LabelWidth
         If TextRenderer.MeasureText(r.Value, Theme.UiFont(9), Size.Empty, Theme.TextMeasure).Width > room OrElse
            TextRenderer.MeasureText(r.Label, Theme.UiFont(9), Size.Empty, Theme.TextMeasure).Width > r.Card.LabelWidth - 10 Then
            text = r.Label & ":" & Environment.NewLine & r.Value
         End If
      End If
      tip.SetToolTip(Me, text)
   End Sub

   Protected Overrides Sub OnMouseLeave(e As EventArgs)
      MyBase.OnMouseLeave(e)
      hoverRow = Nothing
      UpdateTip(Nothing)
      Invalidate()
   End Sub

   Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
      MyBase.OnMouseDown(e)
      Focus()
      Dim r As Row = RowAt(e.Location)
      If r IsNot selectedRow Then
         selectedRow = r
         Invalidate()
      End If
      If e.Button = MouseButtons.Right AndAlso r IsNot Nothing Then
         For Each item As ToolStripItem In menu.Items
            item.Enabled = True
         Next
         menu.Show(Me, e.Location)
      End If
   End Sub

   Protected Overrides Sub OnMouseDoubleClick(e As MouseEventArgs)
      MyBase.OnMouseDoubleClick(e)
      Dim r As Row = RowAt(e.Location)
      If r IsNot Nothing Then CopyText(r.Value, "Value copied")
   End Sub

   Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
      MyBase.OnMouseWheel(e)
      Invalidate()
   End Sub

   Protected Overrides Sub OnScroll(se As ScrollEventArgs)
      MyBase.OnScroll(se)
      Invalidate()
   End Sub

   Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
      Select Case keyData And Keys.KeyCode
         Case Keys.Up, Keys.Down, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown
            Return True
      End Select
      Return MyBase.IsInputKey(keyData)
   End Function

   Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
      MyBase.OnKeyDown(e)
      If e.Control AndAlso e.KeyCode = Keys.C Then
         If selectedRow IsNot Nothing Then CopyText(selectedRow.Value, "Value copied")
         e.Handled = True
         Return
      End If
      If shownRows.Count = 0 Then Return

      Dim i As Integer = If(selectedRow Is Nothing, -1, shownRows.IndexOf(selectedRow))
      Dim pageRows As Integer = Math.Max(1, ClientSize.Height \ RowHeight - 2)
      Select Case e.KeyCode
         Case Keys.Down : i = Math.Min(shownRows.Count - 1, i + 1)
         Case Keys.Up : i = Math.Max(0, i - 1)
         Case Keys.PageDown : i = Math.Min(shownRows.Count - 1, i + pageRows)
         Case Keys.PageUp : i = Math.Max(0, i - pageRows)
         Case Keys.Home : i = 0
         Case Keys.End : i = shownRows.Count - 1
         Case Else : Return
      End Select
      selectedRow = shownRows(Math.Max(0, i))
      ScrollIntoView(selectedRow)
      Invalidate()
      e.Handled = True
   End Sub

   Private Sub ScrollIntoView(r As Row)
      Dim top As Integer = -AutoScrollPosition.Y
      Dim b As Rectangle = r.Bounds
      ' include the card header when on the card's first row
      If r.Card.Shown.IndexOf(r) = 0 Then b = Rectangle.Union(b, New Rectangle(b.X, r.Card.Bounds.Y, 1, 1))
      If b.Top - 8 < top Then
         AutoScrollPosition = New Point(0, Math.Max(0, b.Top - 8))
      ElseIf b.Bottom + 8 > top + ClientSize.Height Then
         AutoScrollPosition = New Point(0, b.Bottom + 8 - ClientSize.Height)
      End If
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Copy

   Private Shared Function RowText(r As Row) As String
      Return If(r Is Nothing, Nothing, r.Label & ": " & r.Value)
   End Function

   Private Shared Function CardText(c As Card) As String
      If c Is Nothing Then Return Nothing
      Dim sb As New System.Text.StringBuilder()
      sb.AppendLine(c.DisplayTitle)
      For Each r In c.Shown
         sb.AppendLine("   " & r.Label & ": " & r.Value)
      Next
      Return sb.ToString()
   End Function

   ''' <summary>Copies every visible card (respects the filter) as plain text.</summary>
   Public Sub CopyAll()
      Dim sb As New System.Text.StringBuilder()
      For Each grp In groups
         Dim cards = grp.Cards.Where(Function(c) c.Shown.Count > 0).ToList()
         If cards.Count = 0 Then Continue For
         If grp.ShowHeading Then
            sb.AppendLine(grp.Name)
            sb.AppendLine(New String("="c, grp.Name.Length))
         End If
         For Each c In cards
            sb.Append(CardText(c))
            sb.AppendLine()
         Next
      Next
      CopyText(sb.ToString().TrimEnd(), "Copied " & shownRows.Count & " properties")
   End Sub

   Private Sub CopyText(text As String, message As String)
      If String.IsNullOrEmpty(text) Then Return
      Try
         Clipboard.SetText(text)
         ShowToast(message)
      Catch
         ShowToast("Could not copy")
      End Try
   End Sub

   Private Sub ShowToast(message As String)
      toastText = message
      toastTimer.Stop()
      toastTimer.Start()
      Invalidate()
   End Sub

End Class
