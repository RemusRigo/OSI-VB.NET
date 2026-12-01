'--------------------------------------------------------------------------------------------------
' OSI: SharedCommon: InstanceBar
'    Row of pills above the cards: "All" + one per device (disk, DIMM, user...).
'    Wraps onto more lines when there are many. Created by BuildInstanceButtons.
'    © Remus Rigo
'--------------------------------------------------------------------------------------------------

Imports System.Drawing.Drawing2D

Public Class InstanceBar
   Inherits Control

   Private Class Pill
      Public Text As String
      Public Tip As String
      Public Filter As InstanceFilter
      Public Bounds As Rectangle
   End Class

   Private ReadOnly pills As New List(Of Pill)
   Private _selected As Integer = 0
   Private hover As Integer = -1
   Private ReadOnly tip As New ToolTip()

   Private Const Pad As Integer = 20
   Private Const PillHeight As Integer = 30
   Private Const PillGap As Integer = 8

   ''' <summary>Raised when another pill is clicked; read SelectedFilter (Nothing = All).</summary>
   Public Event SelectionChanged As EventHandler

   Public Sub New()
      SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
      Height = PillHeight + 22
      AddHandler Theme.Changed, AddressOf OnThemeChanged
   End Sub

   Protected Overrides Sub Dispose(disposing As Boolean)
      If disposing Then
         RemoveHandler Theme.Changed, AddressOf OnThemeChanged
         tip.Dispose()
      End If
      MyBase.Dispose(disposing)
   End Sub

   Private Sub OnThemeChanged(sender As Object, e As EventArgs)
      Invalidate()
   End Sub

   Public Sub AddPill(text As String, tipText As String, filter As InstanceFilter)
      pills.Add(New Pill With {.Text = text, .Tip = tipText, .Filter = filter})
      LayoutPills()
   End Sub

   Public ReadOnly Property Count As Integer
      Get
         Return pills.Count
      End Get
   End Property

   Public ReadOnly Property SelectedFilter As InstanceFilter
      Get
         Return If(_selected >= 0 AndAlso _selected < pills.Count, pills(_selected).Filter, Nothing)
      End Get
   End Property

   Private Sub LayoutPills()
      Dim font = Theme.UiFont(9, FontStyle.Bold)
      Dim x As Integer = Pad
      Dim y As Integer = 14
      Dim maxRight As Integer = Math.Max(Pad + 200, Width - Pad)
      For Each p In pills
         Dim w As Integer = Math.Min(220, TextRenderer.MeasureText(p.Text, font, Size.Empty, Theme.TextMeasure).Width + 30)
         If x > Pad AndAlso x + w > maxRight Then
            x = Pad
            y += PillHeight + PillGap
         End If
         p.Bounds = New Rectangle(x, y, w, PillHeight)
         x += w + PillGap
      Next
      Dim wanted As Integer = If(pills.Count = 0, 0, pills.Max(Function(p) p.Bounds.Bottom)) + 8
      If Height <> wanted Then Height = wanted
      Invalidate()
   End Sub

   Protected Overrides Sub OnResize(e As EventArgs)
      MyBase.OnResize(e)
      LayoutPills()
   End Sub

   Protected Overrides Sub OnPaint(e As PaintEventArgs)
      Dim p As Palette = Theme.Current
      Dim g As Graphics = e.Graphics
      g.Clear(p.Back)
      g.SmoothingMode = SmoothingMode.AntiAlias
      Dim font = Theme.UiFont(9, FontStyle.Bold)

      For i As Integer = 0 To pills.Count - 1
         Dim b As Rectangle = pills(i).Bounds
         Dim r As New RectangleF(b.X + 0.5F, b.Y + 0.5F, b.Width - 1, b.Height - 1)
         Dim fore As Color
         If i = _selected Then
            Theme.FillRounded(g, p.Accent, r, b.Height / 2.0F)
            fore = p.AccentText
         Else
            Theme.FillRounded(g, If(i = hover, p.Hover, p.Card), r, b.Height / 2.0F)
            Theme.DrawRounded(g, p.Border, r, b.Height / 2.0F)
            fore = p.Text
         End If
         Dim textRect As New Rectangle(b.X + 14, b.Y, b.Width - 28, b.Height)
         TextRenderer.DrawText(g, pills(i).Text, font, textRect, fore, Theme.TextCentered Or TextFormatFlags.EndEllipsis)
      Next
   End Sub

   Private Function PillAt(pt As Point) As Integer
      For i As Integer = 0 To pills.Count - 1
         If pills(i).Bounds.Contains(pt) Then Return i
      Next
      Return -1
   End Function

   Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
      MyBase.OnMouseMove(e)
      Dim i As Integer = PillAt(e.Location)
      If i <> hover Then
         hover = i
         Cursor = If(i >= 0, Cursors.Hand, Cursors.Default)
         tip.SetToolTip(Me, If(i >= 0, pills(i).Tip, Nothing))
         Invalidate()
      End If
   End Sub

   Protected Overrides Sub OnMouseLeave(e As EventArgs)
      MyBase.OnMouseLeave(e)
      hover = -1
      Invalidate()
   End Sub

   Protected Overrides Sub OnMouseClick(e As MouseEventArgs)
      MyBase.OnMouseClick(e)
      Dim i As Integer = PillAt(e.Location)
      If i >= 0 AndAlso i <> _selected Then
         _selected = i
         Invalidate()
         RaiseEvent SelectionChanged(Me, EventArgs.Empty)
      End If
   End Sub

End Class
