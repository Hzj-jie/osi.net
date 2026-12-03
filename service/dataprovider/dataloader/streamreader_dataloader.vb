
Imports System.IO
Imports System.Text
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.root.delegates
Imports osi.root.threadpool
Imports osi.root.connector
Imports osi.root.utils

Public MustInherit Class streamreader_dataloader(Of T)
    Implements istreamdataloader(Of T)

    Private ReadOnly e As Encoding

    Protected Sub New(Optional ByVal e As Encoding = Nothing)
        Me.e = e
    End Sub

    Protected MustOverride Function load(ByVal s As StreamReader, ByRef result As T) As Boolean

    Public Function load(ByVal s As Stream,
                         ByVal result As ref(Of T)) As event_comb Implements istreamdataloader(Of T).load
        Dim suc As Boolean = False
        Dim rst As T = Nothing
        Return New event_comb(Function() As Boolean
                                  If s Is Nothing Then
                                      Return False
                                  End If
                                  Return waitfor(Sub()
                                                     Using r As StreamReader = If(e Is Nothing,
                                                                                  New StreamReader(s),
                                                                                  New StreamReader(s, e))
                                                         suc = load(r, rst)
                                                     End Using
                                                 End Sub) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return suc AndAlso
                                         eva(result, rst) AndAlso
                                         goto_end()
                              End Function)
    End Function
End Class
