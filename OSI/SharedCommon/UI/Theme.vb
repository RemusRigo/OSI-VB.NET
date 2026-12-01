'--------------------------------------------------------------------------------------------------
' OSI: SharedCommon: UI theme
'    Colours (light + dark), fonts, icon glyphs and the few Windows calls the UI needs.
'    Every custom control paints itself from Theme.Current and repaints on Theme.Changed.
'    © Remus Rigo
'--------------------------------------------------------------------------------------------------

Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.IO

''' <summary>The colours of one theme.</summary>
Public Class Palette
   Public Property Name As String
   Public Property IsDark As Boolean
   Public Property Back As Color          ' page background (behind the cards)
   Public Property Sidebar As Color
   Public Property Card As Color
   Public Property Border As Color
   Public Property Divider As Color       ' hairlines inside cards
   Public Property Text As Color
   Public Property TextDim As Color       ' labels, secondary text
   Public Property TextFaint As Color     ' hints, counts, section captions
   Public Property Accent As Color
   Public Property AccentText As Color    ' text on an Accent fill
   Public Property AccentSoft As Color    ' selected row / nav item
   Public Property Hover As Color
   Public Property Input As Color
   Public Property Good As Color
   Public Property Bad As Color
   Public Property Match As Color         ' filter match highlight
End Class

''' <summary>Segoe Fluent Icons / Segoe MDL2 Assets code points used by the UI.</summary>
Public NotInheritable Class Glyphs
   Public Const Brand As String = ChrW(&HE9D9)
   Public Const Monitor As String = ChrW(&HE7F4)
   Public Const Code As String = ChrW(&HE943)
   Public Const People As String = ChrW(&HE716)
   Public Const Board As String = ChrW(&HE964)
   Public Const Wrench As String = ChrW(&HE90F)
   Public Const Battery As String = ChrW(&HE83F)
   Public Const HardDrive As String = ChrW(&HEDA2)
   Public Const Keyboard As String = ChrW(&HE765)
   Public Const Memory As String = ChrW(&HEEA0)
   Public Const Chip As String = ChrW(&HE950)
   Public Const Search As String = ChrW(&HE721)
   Public Const Close As String = ChrW(&HE711)
   Public Const Refresh As String = ChrW(&HE72C)
   Public Const Copy As String = ChrW(&HE8C8)
   Public Const Sun As String = ChrW(&HE706)
   Public Const Moon As String = ChrW(&HE708)
   Public Const Globe As String = ChrW(&HE774)
   Public Const ThisPC As String = ChrW(&HE977)
End Class

Public NotInheritable Class Theme

   Public Shared ReadOnly Light As New Palette With {
      .Name = "Light", .IsDark = False,
      .Back = Color.FromArgb(243, 244, 246), .Sidebar = Color.FromArgb(234, 236, 240),
      .Card = Color.White, .Border = Color.FromArgb(222, 225, 231), .Divider = Color.FromArgb(238, 240, 243),
      .Text = Color.FromArgb(24, 27, 33), .TextDim = Color.FromArgb(92, 100, 114), .TextFaint = Color.FromArgb(146, 153, 166),
      .Accent = Color.FromArgb(14, 124, 134), .AccentText = Color.White, .AccentSoft = Color.FromArgb(220, 239, 241),
      .Hover = Color.FromArgb(226, 229, 235), .Input = Color.White,
      .Good = Color.FromArgb(22, 135, 78), .Bad = Color.FromArgb(196, 48, 60), .Match = Color.FromArgb(255, 228, 150)}

   Public Shared ReadOnly Dark As New Palette With {
      .Name = "Dark", .IsDark = True,
      .Back = Color.FromArgb(17, 19, 23), .Sidebar = Color.FromArgb(23, 26, 31),
      .Card = Color.FromArgb(28, 31, 37), .Border = Color.FromArgb(43, 47, 55), .Divider = Color.FromArgb(36, 40, 47),
      .Text = Color.FromArgb(231, 234, 239), .TextDim = Color.FromArgb(150, 158, 171), .TextFaint = Color.FromArgb(104, 111, 124),
      .Accent = Color.FromArgb(64, 200, 206), .AccentText = Color.FromArgb(8, 22, 24), .AccentSoft = Color.FromArgb(25, 50, 55),
      .Hover = Color.FromArgb(36, 40, 47), .Input = Color.FromArgb(32, 36, 43),
      .Good = Color.FromArgb(84, 200, 128), .Bad = Color.FromArgb(240, 104, 114), .Match = Color.FromArgb(110, 88, 24)}

   ''' <summary>Raised after Current changes; custom controls repaint, the main window recolours itself.</summary>
   Public Shared Event Changed As EventHandler

   Private Shared _current As Palette = Light
   Public Shared Property Current As Palette
      Get
         Return _current
      End Get
      Set(value As Palette)
         If value Is Nothing OrElse value Is _current Then Return
         _current = value
         RaiseEvent Changed(Nothing, EventArgs.Empty)
      End Set
   End Property

   '-----------------------------------------------------------------------------------------------
   ' Remember the choice (%LOCALAPPDATA%\OSI\theme.txt); first start follows the Windows app theme

   Private Shared ReadOnly ThemeFile As String =
      Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OSI", "theme.txt")

   Public Shared Function LoadSavedTheme() As Palette
      Try
         If File.Exists(ThemeFile) Then
            Return If(File.ReadAllText(ThemeFile).Trim().Equals("Dark", StringComparison.OrdinalIgnoreCase), Dark, Light)
         End If
      Catch
      End Try
      Return If(WindowsUsesDarkApps(), Dark, Light)
   End Function

   Public Shared Sub SaveTheme(p As Palette)
      Try
         Directory.CreateDirectory(Path.GetDirectoryName(ThemeFile))
         File.WriteAllText(ThemeFile, p.Name)
      Catch
         ' not critical
      End Try
   End Sub

   Private Shared Function WindowsUsesDarkApps() As Boolean
      Try
         Dim v = Microsoft.Win32.Registry.GetValue(
            "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1)
         Return v IsNot Nothing AndAlso CInt(v) = 0
      Catch
         Return False
      End Try
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Fonts (Segoe UI Variable on Windows 11, Segoe UI elsewhere); cached, never disposed

   Private Shared ReadOnly fontCache As New Dictionary(Of String, Font)
   Private Shared installedFamilies As HashSet(Of String)

   Private Shared Function HasFamily(name As String) As Boolean
      If installedFamilies Is Nothing Then
         Using fc As New InstalledFontCollection()
            installedFamilies = New HashSet(Of String)(fc.Families.Select(Function(f) f.Name), StringComparer.OrdinalIgnoreCase)
         End Using
      End If
      Return installedFamilies.Contains(name)
   End Function

   Private Shared Function GetFont(family As String, fallback As String, size As Single, style As FontStyle) As Font
      Dim name As String = If(HasFamily(family), family, fallback)
      Dim key As String = $"{name}|{size}|{CInt(style)}"
      Dim f As Font = Nothing
      If Not fontCache.TryGetValue(key, f) Then
         f = New Font(name, size, style, GraphicsUnit.Point)
         fontCache(key) = f
      End If
      Return f
   End Function

   ''' <summary>Body text.</summary>
   Public Shared Function UiFont(size As Single, Optional style As FontStyle = FontStyle.Regular) As Font
      Return GetFont("Segoe UI Variable Text", "Segoe UI", size, style)
   End Function

   ''' <summary>Titles.</summary>
   Public Shared Function DisplayFont(size As Single, Optional style As FontStyle = FontStyle.Bold) As Font
      Return GetFont("Segoe UI Variable Display", "Segoe UI", size, style)
   End Function

   ''' <summary>Icons (see Glyphs).</summary>
   Public Shared Function GlyphFont(size As Single) As Font
      Return GetFont("Segoe Fluent Icons", "Segoe MDL2 Assets", size, FontStyle.Regular)
   End Function

   '-----------------------------------------------------------------------------------------------
   ' Drawing helpers

   Public Shared Function RoundedRect(r As RectangleF, radius As Single) As GraphicsPath
      Dim path As New GraphicsPath()
      Dim d As Single = radius * 2
      If radius <= 0 Then
         path.AddRectangle(r)
         Return path
      End If
      ' never more than half the shorter side (a pill = radius of half its height)
      d = Math.Min(d, Math.Min(r.Width, r.Height))
      path.AddArc(r.X, r.Y, d, d, 180, 90)
      path.AddArc(r.Right - d, r.Y, d, d, 270, 90)
      path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
      path.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
      path.CloseFigure()
      Return path
   End Function

   Public Shared Sub FillRounded(g As Graphics, c As Color, r As RectangleF, radius As Single)
      Using path = RoundedRect(r, radius), b As New SolidBrush(c)
         g.FillPath(b, path)
      End Using
   End Sub

   Public Shared Sub DrawRounded(g As Graphics, c As Color, r As RectangleF, radius As Single, Optional width As Single = 1)
      Using path = RoundedRect(r, radius), p As New Pen(c, width)
         g.DrawPath(p, path)
      End Using
   End Sub

   ' PreserveGraphicsTranslateTransform: InfoView and NavList scroll by translating the Graphics;
   ' without this flag TextRenderer ignores that and the text stays put while the cards move.
   ''' <summary>Text drawn left-aligned, vertically centred, single line, with an ellipsis if it doesn't fit.</summary>
   Public Const TextLine As TextFormatFlags =
      TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or
      TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding Or
      TextFormatFlags.PreserveGraphicsTranslateTransform

   ''' <summary>For measuring: like TextLine but without the ellipsis (which would shrink the result).</summary>
   Public Const TextMeasure As TextFormatFlags =
      TextFormatFlags.Left Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding

   Public Const TextCentered As TextFormatFlags =
      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or
      TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding Or TextFormatFlags.PreserveGraphicsTranslateTransform

   Public Shared Sub DrawGlyph(g As Graphics, glyph As String, size As Single, c As Color, r As Rectangle)
      TextRenderer.DrawText(g, glyph, GlyphFont(size), r, c, TextCentered)
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Windows: dark scrollbars, title bar colour

   Private Declare Unicode Function SetWindowTheme Lib "uxtheme.dll" (hWnd As IntPtr, pszSubAppName As String, pszSubIdList As String) As Integer
   Private Declare Function DwmSetWindowAttribute Lib "dwmapi.dll" (hwnd As IntPtr, attr As Integer, ByRef attrValue As Integer, attrSize As Integer) As Integer

   ''' <summary>Gives a scrollable control dark (or normal) scrollbars. Call again after a theme change.</summary>
   Public Shared Sub ThemeScrollbars(c As Control)
      If Not c.IsHandleCreated Then Return
      SetWindowTheme(c.Handle, If(Current.IsDark, "DarkMode_Explorer", "Explorer"), Nothing)
   End Sub

   ''' <summary>Title bar in the given colour (Windows 11) and dark-mode caption buttons (Windows 10+).</summary>
   Public Shared Sub ThemeTitleBar(form As Form, caption As Color)
      Try
         Dim dark As Integer = If(Current.IsDark, 1, 0)
         DwmSetWindowAttribute(form.Handle, 20, dark, 4)                     ' DWMWA_USE_IMMERSIVE_DARK_MODE
         Dim c As Integer = ColorTranslator.ToWin32(caption)
         DwmSetWindowAttribute(form.Handle, 35, c, 4)                        ' DWMWA_CAPTION_COLOR
         Dim t As Integer = ColorTranslator.ToWin32(Current.Text)
         DwmSetWindowAttribute(form.Handle, 36, t, 4)                        ' DWMWA_TEXT_COLOR
      Catch
         ' older Windows: default title bar
      End Try
   End Sub

End Class
