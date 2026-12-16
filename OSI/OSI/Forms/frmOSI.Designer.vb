<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmOSI
   Inherits System.Windows.Forms.Form

   'Form overrides dispose to clean up the component list.
   <System.Diagnostics.DebuggerNonUserCode()>
   Protected Overrides Sub Dispose(disposing As Boolean)
      Try
         If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
         End If
      Finally
         MyBase.Dispose(disposing)
      End Try
   End Sub

   'Required by the Windows Form Designer
   Private components As System.ComponentModel.IContainer

   'NOTE: The following procedure is required by the Windows Form Designer
   'It can be modified using the Windows Form Designer.
   'Do not modify it using the code editor.
   <System.Diagnostics.DebuggerStepThrough()>
   Private Sub InitializeComponent()
      Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(frmOSI))
      pnlSidebar = New Panel()
      navList = New NavList()
      pnlFooter = New PaintPanel()
      btnTheme = New IconButton()
      pnlSearch = New Panel()
      txtSearch = New SearchBox()
      pnlBrand = New PaintPanel()
      pnlDivider = New Panel()
      pnlMain = New Panel()
      pnlContent = New Panel()
      pnlHeader = New PaintPanel()
      txtFilter = New SearchBox()
      btnCopy = New IconButton()
      btnRefresh = New IconButton()
      pnlSidebar.SuspendLayout()
      pnlFooter.SuspendLayout()
      pnlSearch.SuspendLayout()
      pnlMain.SuspendLayout()
      pnlHeader.SuspendLayout()
      SuspendLayout()
      ' 
      ' pnlSidebar
      ' 
      pnlSidebar.Controls.Add(navList)
      pnlSidebar.Controls.Add(pnlFooter)
      pnlSidebar.Controls.Add(pnlSearch)
      pnlSidebar.Controls.Add(pnlBrand)
      pnlSidebar.Controls.Add(pnlDivider)
      pnlSidebar.Dock = DockStyle.Left
      pnlSidebar.Location = New Point(0, 0)
      pnlSidebar.Name = "pnlSidebar"
      pnlSidebar.Size = New Size(248, 700)
      pnlSidebar.TabIndex = 0
      ' 
      ' navList
      ' 
      navList.AutoScroll = True
      navList.Dock = DockStyle.Fill
      navList.Location = New Point(0, 120)
      navList.Name = "navList"
      navList.Size = New Size(247, 524)
      navList.TabIndex = 1
      ' 
      ' pnlFooter
      ' 
      pnlFooter.Controls.Add(btnTheme)
      pnlFooter.Dock = DockStyle.Bottom
      pnlFooter.Location = New Point(0, 644)
      pnlFooter.Name = "pnlFooter"
      pnlFooter.Size = New Size(247, 56)
      pnlFooter.TabIndex = 2
      ' 
      ' btnTheme
      ' 
      btnTheme.Anchor = AnchorStyles.Top Or AnchorStyles.Right
      btnTheme.Glyph = ""
      btnTheme.Location = New Point(201, 11)
      btnTheme.Name = "btnTheme"
      btnTheme.Size = New Size(34, 34)
      btnTheme.TabIndex = 0
      btnTheme.ToolTipText = "Switch light / dark"
      ' 
      ' pnlSearch
      ' 
      pnlSearch.Controls.Add(txtSearch)
      pnlSearch.Dock = DockStyle.Top
      pnlSearch.Location = New Point(0, 72)
      pnlSearch.Name = "pnlSearch"
      pnlSearch.Padding = New Padding(14, 2, 14, 12)
      pnlSearch.Size = New Size(247, 48)
      pnlSearch.TabIndex = 0
      ' 
      ' txtSearch
      ' 
      txtSearch.Dock = DockStyle.Fill
      txtSearch.Hint = "Ctrl+K"
      txtSearch.Location = New Point(14, 2)
      txtSearch.Name = "txtSearch"
      txtSearch.Placeholder = "Search"
      txtSearch.Size = New Size(219, 34)
      txtSearch.TabIndex = 0
      ' 
      ' pnlBrand
      ' 
      pnlBrand.Dock = DockStyle.Top
      pnlBrand.Location = New Point(0, 0)
      pnlBrand.Name = "pnlBrand"
      pnlBrand.Size = New Size(247, 72)
      pnlBrand.TabIndex = 3
      ' 
      ' pnlDivider
      ' 
      pnlDivider.Dock = DockStyle.Right
      pnlDivider.Location = New Point(247, 0)
      pnlDivider.Name = "pnlDivider"
      pnlDivider.Size = New Size(1, 700)
      pnlDivider.TabIndex = 4
      ' 
      ' pnlMain
      ' 
      pnlMain.Controls.Add(pnlContent)
      pnlMain.Controls.Add(pnlHeader)
      pnlMain.Dock = DockStyle.Fill
      pnlMain.Location = New Point(248, 0)
      pnlMain.Name = "pnlMain"
      pnlMain.Size = New Size(852, 700)
      pnlMain.TabIndex = 1
      ' 
      ' pnlContent
      ' 
      pnlContent.Dock = DockStyle.Fill
      pnlContent.Location = New Point(0, 84)
      pnlContent.Name = "pnlContent"
      pnlContent.Size = New Size(852, 616)
      pnlContent.TabIndex = 2
      ' 
      ' pnlHeader
      ' 
      pnlHeader.Controls.Add(txtFilter)
      pnlHeader.Controls.Add(btnCopy)
      pnlHeader.Controls.Add(btnRefresh)
      pnlHeader.Dock = DockStyle.Top
      pnlHeader.Location = New Point(0, 0)
      pnlHeader.Name = "pnlHeader"
      pnlHeader.Size = New Size(852, 84)
      pnlHeader.TabIndex = 0
      ' 
      ' txtFilter
      ' 
      txtFilter.Anchor = AnchorStyles.Top Or AnchorStyles.Right
      txtFilter.Hint = "Ctrl+F"
      txtFilter.Location = New Point(480, 25)
      txtFilter.Name = "txtFilter"
      txtFilter.Placeholder = "Filter properties"
      txtFilter.Size = New Size(260, 34)
      txtFilter.TabIndex = 0
      ' 
      ' btnCopy
      ' 
      btnCopy.Anchor = AnchorStyles.Top Or AnchorStyles.Right
      btnCopy.Glyph = ""
      btnCopy.Location = New Point(752, 25)
      btnCopy.Name = "btnCopy"
      btnCopy.Size = New Size(34, 34)
      btnCopy.TabIndex = 1
      btnCopy.ToolTipText = "Copy everything on this page"
      ' 
      ' btnRefresh
      ' 
      btnRefresh.Anchor = AnchorStyles.Top Or AnchorStyles.Right
      btnRefresh.Glyph = ""
      btnRefresh.Location = New Point(792, 25)
      btnRefresh.Name = "btnRefresh"
      btnRefresh.Size = New Size(34, 34)
      btnRefresh.TabIndex = 2
      btnRefresh.ToolTipText = "Refresh (F5)"
      ' 
      ' frmOSI
      ' 
      AutoScaleDimensions = New SizeF(7F, 15F)
      AutoScaleMode = AutoScaleMode.Font
      ClientSize = New Size(1100, 700)
      Controls.Add(pnlMain)
      Controls.Add(pnlSidebar)
      Icon = CType(resources.GetObject("$this.Icon"), Icon)
      MinimumSize = New Size(900, 560)
      Name = "frmOSI"
      StartPosition = FormStartPosition.CenterScreen
      Text = "OSI"
      pnlSidebar.ResumeLayout(False)
      pnlFooter.ResumeLayout(False)
      pnlSearch.ResumeLayout(False)
      pnlMain.ResumeLayout(False)
      pnlHeader.ResumeLayout(False)
      ResumeLayout(False)
   End Sub

   Friend WithEvents pnlSidebar As Panel
   Friend WithEvents navList As NavList
   Friend WithEvents pnlFooter As PaintPanel
   Friend WithEvents btnTheme As IconButton
   Friend WithEvents pnlSearch As Panel
   Friend WithEvents txtSearch As SearchBox
   Friend WithEvents pnlBrand As PaintPanel
   Friend WithEvents pnlDivider As Panel
   Friend WithEvents pnlMain As Panel
   Friend WithEvents pnlContent As Panel
   Friend WithEvents pnlHeader As PaintPanel
   Friend WithEvents txtFilter As SearchBox
   Friend WithEvents btnCopy As IconButton
   Friend WithEvents btnRefresh As IconButton

End Class
