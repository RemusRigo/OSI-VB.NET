'--------------------------------------------------------------------------------------------------
' ShellControls.vb: controls used by the main window (frmOSI)
'    NavList     sidebar navigation: category captions + items with an icon
'    SearchBox   rounded text box with a search icon, clear button and shortcut hint
'    IconButton  small square button showing one glyph
'    All paint themselves from Theme.Current.
'    © Remus Rigo
'--------------------------------------------------------------------------------------------------

Imports System.ComponentModel
Imports System.Drawing.Drawing2D

'==================================================================================================
' NavList
'==================================================================================================
Public Class NavList
   Inherits ScrollableControl

   Public Class Entry
      Public Property Path As String
      Public Property Text As String
      Public Property Glyph As String
      Public Property Depth As Integer
      Public Property IsCaption As Boolean      ' category caption (WINDOWS, HARDWARE), not clickable
      Public Property IsMatch As Boolean        ' matches the search text
      Friend Bounds As Rectangle
   End Class

   Private ReadOnly entries As New List(Of Entry)
   Private _selectedPath As String
   Private hoverIndex As Integer = -1
   Private focusIndex As Integer = -1

   Private Const ItemHeight As Integer = 34
   Private Const CaptionHeight As Integer = 34

   ''' <summary>Raised when an item is clicked or Enter is pressed on it.</summary>
   Public Event ItemActivated(path As String)

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
               ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
      AutoScroll = True
      TabStop = True
   End Sub

   Protected Overrides Sub OnHandleCreated(e As EventArgs)
      MyBase.OnHandleCreated(e)
      Theme.ThemeScrollbars(Me)
   End Sub

   Public Sub SetEntries(items As IEnumerable(Of Entry))
      entries.Clear()
      entries.AddRange(items)
      hoverIndex = -1
      focusIndex = -1
      Dim y As Integer = 4
      For i As Integer = 0 To entries.Count - 1
         Dim en = entries(i)
         If en.IsCaption Then
            If i > 0 Then y += 8
            en.Bounds = New Rectangle(0, y, 0, CaptionHeight)
            y += CaptionHeight
         Else
            en.Bounds = New Rectangle(0, y, 0, ItemHeight)
            y += ItemHeight + 2
         End If
      Next
      AutoScrollMinSize = New Size(0, y + 8)
      Invalidate()
   End Sub

   <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property SelectedPath As String
      Get
         Return _selectedPath
      End Get
      Set(value As String)
         _selectedPath = value
         Invalidate()
      End Set
   End Property

   ''' <summary>Moves the keyboard highlight to the first item (used when arrowing down from the search box).</summary>
   Public Sub FocusFirstItem()
      focusIndex = NextItem(-1, 1)
      Focus()
      Invalidate()
   End Sub

   Private Function NextItem(from As Integer, dir As Integer) As Integer
      Dim i As Integer = from + dir
      While i >= 0 AndAlso i < entries.Count
         If Not entries(i).IsCaption Then Return i
         i += dir
      End While
      Return from
   End Function

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      g.Clear(p.Sidebar)
      g.SmoothingMode = SmoothingMode.AntiAlias
      g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y)

      Dim w As Integer = ClientSize.Width
      For i As Integer = 0 To entries.Count - 1
         Dim en = entries(i)
         Dim b As New Rectangle(0, en.Bounds.Y, w, en.Bounds.Height)

         If en.IsCaption Then
            TextRenderer.DrawText(g, en.Text.ToUpperInvariant(), Theme.UiFont(7.75F, FontStyle.Bold),
                                  New Rectangle(22, b.Y + 8, w - 30, b.Height - 8), p.TextFaint, Theme.TextLine)
            Continue For
         End If

         Dim selected As Boolean = String.Equals(en.Path, _selectedPath, StringComparison.OrdinalIgnoreCase)
         Dim pill As New RectangleF(10, b.Y, w - 20, b.Height)
         If selected Then
            Theme.FillRounded(g, p.AccentSoft, pill, 7)
            Theme.FillRounded(g, p.Accent, New RectangleF(10, b.Y + 9, 3, b.Height - 18), 1.5F)
         ElseIf i = hoverIndex Then
            Theme.FillRounded(g, p.Hover, pill, 7)
         End If
         If i = focusIndex AndAlso Focused Then Theme.DrawRounded(g, p.Accent, New RectangleF(10.5F, b.Y + 0.5F, w - 21, b.Height - 1), 7)

         Dim indent As Integer = en.Depth * 20
         Theme.DrawGlyph(g, en.Glyph, 11, If(selected, p.Accent, p.TextDim), New Rectangle(22 + indent, b.Y, 20, b.Height))
         Dim fore As Color = If(selected, p.Text, If(en.IsMatch, p.Accent, p.Text))
         Dim font = If(selected OrElse en.IsMatch, Theme.UiFont(9.5F, FontStyle.Bold), Theme.UiFont(9.5F))
         TextRenderer.DrawText(g, en.Text, font, New Rectangle(52 + indent, b.Y, w - 62 - indent, b.Height), fore, Theme.TextLine)
      Next
   End Sub

   Private Function IndexAt(pt As Point) As Integer
      Dim y As Integer = pt.Y - AutoScrollPosition.Y
      For i As Integer = 0 To entries.Count - 1
         If Not entries(i).IsCaption AndAlso y >= entries(i).Bounds.Top AndAlso y < entries(i).Bounds.Bottom Then Return i
      Next
      Return -1
   End Function

   Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
      MyBase.OnMouseMove(e)
      Dim i As Integer = IndexAt(e.Location)
      If i <> hoverIndex Then
         hoverIndex = i
         Cursor = If(i >= 0, Cursors.Hand, Cursors.Default)
         Invalidate()
      End If
   End Sub

   Protected Overrides Sub OnMouseLeave(e As EventArgs)
      MyBase.OnMouseLeave(e)
      hoverIndex = -1
      Invalidate()
   End Sub

   Protected Overrides Sub OnMouseClick(e As MouseEventArgs)
      MyBase.OnMouseClick(e)
      Dim i As Integer = IndexAt(e.Location)
      If i >= 0 AndAlso e.Button = MouseButtons.Left Then
         focusIndex = i
         RaiseEvent ItemActivated(entries(i).Path)
      End If
   End Sub

   Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
      MyBase.OnMouseWheel(e)
      Invalidate()
   End Sub

   Protected Overrides Sub OnScroll(se As ScrollEventArgs)
      MyBase.OnScroll(se)
      Invalidate()
   End Sub

   Protected Overrides Sub OnGotFocus(e As EventArgs)
      MyBase.OnGotFocus(e)
      Invalidate()
   End Sub

   Protected Overrides Sub OnLostFocus(e As EventArgs)
      MyBase.OnLostFocus(e)
      Invalidate()
   End Sub

   Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
      Select Case keyData
         Case Keys.Up, Keys.Down, Keys.Enter, Keys.Home, Keys.End
            Return True
      End Select
      Return MyBase.IsInputKey(keyData)
   End Function

   Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
      MyBase.OnKeyDown(e)
      If entries.Count = 0 Then Return
      If focusIndex < 0 Then
         focusIndex = Math.Max(0, entries.FindIndex(Function(x) String.Equals(x.Path, _selectedPath, StringComparison.OrdinalIgnoreCase)))
         If entries(focusIndex).IsCaption Then focusIndex = NextItem(focusIndex, 1)
      End If
      Select Case e.KeyCode
         Case Keys.Down : focusIndex = NextItem(focusIndex, 1)
         Case Keys.Up : focusIndex = NextItem(focusIndex, -1)
         Case Keys.Home : focusIndex = NextItem(-1, 1)
         Case Keys.End : focusIndex = NextItem(entries.Count, -1)
         Case Keys.Enter
            If focusIndex >= 0 Then RaiseEvent ItemActivated(entries(focusIndex).Path)
         Case Else
            Return
      End Select
      ' keep the highlighted item visible
      Dim b = entries(focusIndex).Bounds
      Dim top As Integer = -AutoScrollPosition.Y
      If b.Top < top Then
         AutoScrollPosition = New Point(0, b.Top)
      ElseIf b.Bottom > top + ClientSize.Height Then
         AutoScrollPosition = New Point(0, b.Bottom - ClientSize.Height)
      End If
      e.Handled = True
      e.SuppressKeyPress = True
      Invalidate()
   End Sub

End Class

'==================================================================================================
' SearchBox
'==================================================================================================
Public Class SearchBox
   Inherits Control

   ''' <summary>The inner (borderless) text box: use it for TextChanged / KeyDown / Focus.</summary>
   Public ReadOnly Property Box As New TextBox With {.BorderStyle = BorderStyle.None}

   Private _hint As String = ""
   Private _noMatch As Boolean
   Private hoverClear As Boolean

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
      Height = 34
      Controls.Add(Box)
      AddHandler Box.TextChanged, Sub() Invalidate()
      AddHandler Box.GotFocus, Sub() Invalidate()
      AddHandler Box.LostFocus, Sub() Invalidate()
      AddHandler Theme.Changed, AddressOf OnThemeChanged
      ApplyColors()
   End Sub

   Protected Overrides Sub Dispose(disposing As Boolean)
      If disposing Then RemoveHandler Theme.Changed, AddressOf OnThemeChanged
      MyBase.Dispose(disposing)
   End Sub

   Private Sub OnThemeChanged(sender As Object, e As EventArgs)
      ApplyColors()
      Invalidate()
   End Sub

   Private Sub ApplyColors()
      Box.BackColor = Theme.Current.Input
      Box.ForeColor = Theme.Current.Text
      Box.Font = Theme.UiFont(9.5F)
   End Sub

   <Category("Appearance"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
   Public Property Placeholder As String
      Get
         Return Box.PlaceholderText
      End Get
      Set(value As String)
         Box.PlaceholderText = value
      End Set
   End Property

   ''' <summary>Shortcut shown on the right while the box is empty (e.g. "Ctrl+K").</summary>
   <Category("Appearance"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
   Public Property Hint As String
      Get
         Return _hint
      End Get
      Set(value As String)
         _hint = If(value, "")
         PerformLayout()
         Invalidate()
      End Set
   End Property

   ''' <summary>Red border: the search found nothing.</summary>
   <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
   Public Property NoMatch As Boolean
      Get
         Return _noMatch
      End Get
      Set(value As Boolean)
         If value <> _noMatch Then
            _noMatch = value
            Invalidate()
         End If
      End Set
   End Property

   <Browsable(True), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
   Public Overrides Property Text As String
      Get
         Return Box.Text
      End Get
      Set(value As String)
         Box.Text = value
      End Set
   End Property

   Private ReadOnly Property ClearRect As Rectangle
      Get
         Return New Rectangle(Width - 30, 0, 26, Height)
      End Get
   End Property

   ''' <summary>Where the shortcut hint is drawn (empty when there is no hint).</summary>
   Private ReadOnly Property HintRect As Rectangle
      Get
         If _hint.Length = 0 Then Return Rectangle.Empty
         Dim sz = TextRenderer.MeasureText(_hint, Theme.UiFont(7.5F), Size.Empty, Theme.TextMeasure)
         Return New Rectangle(Width - sz.Width - 22, (Height - 20) \ 2, sz.Width + 12, 20)
      End Get
   End Property

   Protected Overrides Sub OnLayout(levent As LayoutEventArgs)
      MyBase.OnLayout(levent)
      Dim h As Integer = Box.PreferredHeight
      ' the text box ends before the clear button / shortcut hint, which are painted on the right
      Dim reserve As Integer = Math.Max(34, HintRect.Width + 26)
      Box.SetBounds(34, (Height - h) \ 2 + 1, Math.Max(20, Width - 34 - reserve), h)
   End Sub

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      g.Clear(If(Parent IsNot Nothing, Parent.BackColor, Theme.Current.Back))
      g.SmoothingMode = SmoothingMode.AntiAlias

      Dim r As New RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F)
      Theme.FillRounded(g, p.Input, r, 8)
      Dim border As Color = If(_noMatch, p.Bad, If(Box.Focused, p.Accent, p.Border))
      Theme.DrawRounded(g, border, r, 8, If(Box.Focused OrElse _noMatch, 1.5F, 1))

      Theme.DrawGlyph(g, Glyphs.Search, 10, p.TextFaint, New Rectangle(8, 0, 22, Height))

      If Box.TextLength > 0 Then
         Theme.DrawGlyph(g, Glyphs.Close, 8, If(hoverClear, p.Text, p.TextFaint), ClearRect)
      ElseIf _hint.Length > 0 AndAlso Not Box.Focused Then
         Dim font = Theme.UiFont(7.5F)
         Dim hr As Rectangle = HintRect
         Theme.DrawRounded(g, p.Border, New RectangleF(hr.X + 0.5F, hr.Y + 0.5F, hr.Width - 1, hr.Height - 1), 5)
         TextRenderer.DrawText(g, _hint, font, hr, p.TextFaint, Theme.TextCentered)
      End If
   End Sub

   Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
      MyBase.OnMouseMove(e)
      Dim over As Boolean = Box.TextLength > 0 AndAlso ClearRect.Contains(e.Location)
      If over <> hoverClear Then
         hoverClear = over
         Cursor = If(over, Cursors.Hand, Cursors.IBeam)
         Invalidate()
      End If
   End Sub

   Protected Overrides Sub OnMouseLeave(e As EventArgs)
      MyBase.OnMouseLeave(e)
      hoverClear = False
      Invalidate()
   End Sub

   Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
      MyBase.OnMouseDown(e)
      If Box.TextLength > 0 AndAlso ClearRect.Contains(e.Location) Then Box.Clear()
      Box.Focus()
   End Sub

End Class

'==================================================================================================
' IconButton
'==================================================================================================
Public Class IconButton
   Inherits Control

   Private _glyph As String = Glyphs.Refresh
   Private hover As Boolean
   Private ReadOnly tip As New ToolTip()

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
      SetStyle(ControlStyles.Selectable, False)
      Size = New Size(34, 34)
      Cursor = Cursors.Hand
   End Sub

   Protected Overrides Sub Dispose(disposing As Boolean)
      If disposing Then tip.Dispose()
      MyBase.Dispose(disposing)
   End Sub

   <Category("Appearance"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
   Public Property Glyph As String
      Get
         Return _glyph
      End Get
      Set(value As String)
         _glyph = value
         Invalidate()
      End Set
   End Property

   <Category("Appearance"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
   Public Property ToolTipText As String
      Get
         Return tip.GetToolTip(Me)
      End Get
      Set(value As String)
         tip.SetToolTip(Me, value)
      End Set
   End Property

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim p As Palette = Theme.Current
      e.Graphics.Clear(If(Parent IsNot Nothing, Parent.BackColor, Theme.Current.Back))
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
      If hover Then Theme.FillRounded(e.Graphics, p.Hover, New RectangleF(0, 0, Width - 1, Height - 1), 8)
      Theme.DrawGlyph(e.Graphics, _glyph, 11, If(hover, p.Text, p.TextDim), ClientRectangle)
   End Sub

   Protected Overrides Sub OnMouseEnter(e As EventArgs)
      MyBase.OnMouseEnter(e)
      hover = True
      Invalidate()
   End Sub

   Protected Overrides Sub OnMouseLeave(e As EventArgs)
      MyBase.OnMouseLeave(e)
      hover = False
      Invalidate()
   End Sub

End Class


'==================================================================================================
' PaintPanel: Panel that is double-buffered and repaints on resize (for panels drawn in Paint)
'==================================================================================================
Public Class PaintPanel
   Inherits Panel

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
   End Sub
End Class
