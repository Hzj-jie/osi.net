
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation

Partial Public NotInheritable Class syntaxer
    Partial Public NotInheritable Class rule
        Public Function export() As exporter
            Dim o As exporter = Nothing
            assert(export(o))
            Return o
        End Function

        Public Function export(ByRef o As exporter) As Boolean
            If roots.empty() OrElse Not collection.complete() Then
                Return False
            End If
            o = New exporter(Me)
            Return True
        End Function

        Partial Public Class exporter
            Public ReadOnly syntaxer As syntaxer
            Public ReadOnly ignore_types As unordered_set(Of UInt32)
            Public ReadOnly root_types As vector(Of UInt32)
            Public ReadOnly collection As syntax_collection

            Public Sub New(ByVal i As rule)
                assert(Not i Is Nothing)
                Me.ignore_types = i.ignores
                Me.root_types = i.roots
                Me.collection = i.collection
                Me.syntaxer = New syntaxer(collection, ignore_types, root_types)
            End Sub
        End Class
    End Class
End Class
