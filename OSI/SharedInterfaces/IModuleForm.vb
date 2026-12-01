Public Interface IModuleForm

   Property MainForm As IMainForm

   ' remote computer (empty = local computer)
   Property RemoteHost As String
   Property RemoteUser As String
   Property RemotePass As String

End Interface
