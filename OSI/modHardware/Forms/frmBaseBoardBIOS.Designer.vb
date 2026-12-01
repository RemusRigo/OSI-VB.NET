<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class frmBaseBoardBIOS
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
      lvBaseBoardBIOS = New SharedCommon.InfoView()
      SuspendLayout()
      ' 
      ' lvBaseBoardBIOS
      ' 
      lvBaseBoardBIOS.Dock = DockStyle.Fill
      lvBaseBoardBIOS.Location = New Point(0, 0)
      lvBaseBoardBIOS.Name = "lvBaseBoardBIOS"
      lvBaseBoardBIOS.Size = New Size(800, 450)
      lvBaseBoardBIOS.TabIndex = 1
      ' 
      ' frmBaseBoardBIOS
      ' 
      AutoScaleDimensions = New SizeF(7F, 15F)
      AutoScaleMode = AutoScaleMode.Font
      ClientSize = New Size(800, 450)
      Controls.Add(lvBaseBoardBIOS)
      Name = "frmBaseBoardBIOS"
      Text = "BaseBoard BIOS"
      ResumeLayout(False)
   End Sub

   Friend WithEvents lvBaseBoardBIOS As SharedCommon.InfoView
End Class