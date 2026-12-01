<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmBaseBoard
   Inherits System.Windows.Forms.Form

   'Form overrides dispose to clean up the component list.
   <System.Diagnostics.DebuggerNonUserCode()> _
   Protected Overrides Sub Dispose(ByVal disposing As Boolean)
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
   <System.Diagnostics.DebuggerStepThrough()> _
   Private Sub InitializeComponent()
      lvBaseBoard = New SharedCommon.InfoView()
      SuspendLayout()
      ' 
      ' lvBaseBoard
      ' 
      lvBaseBoard.Dock = DockStyle.Fill
      lvBaseBoard.Location = New Point(0, 0)
      lvBaseBoard.Name = "lvBaseBoard"
      lvBaseBoard.Size = New Size(800, 450)
      lvBaseBoard.TabIndex = 1
      ' 
      ' frmBaseBoard
      ' 
      AutoScaleDimensions = New SizeF(7F, 15F)
      AutoScaleMode = AutoScaleMode.Font
      ClientSize = New Size(800, 450)
      Controls.Add(lvBaseBoard)
      Name = "frmBaseBoard"
      Text = "BaseBoard"
      ResumeLayout(False)
   End Sub

   Friend WithEvents lvBaseBoard As SharedCommon.InfoView
End Class