
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Friend Class heap_case
    Inherits random_run_case

    Private Const size As Int64 = 1048576
    Private ReadOnly h As heap(Of Int64) = Nothing
    Private ReadOnly s As [set](Of Int64) = Nothing

    Private Function validate() As Boolean
        Return Not s Is Nothing
    End Function

    Private Sub push()
        Dim i As Int64 = rnd_int(0, size)
        If validate() Then
            If s.find(i) = s.end() Then
                assertion.is_true(s.emplace(i).second)
                Dim j As Int64 = h.push(i)
                assertion.less(j, h.size())
                assertion.more_or_equal(j, 0)
                assertion.equal(h.size(), s.size())
            End If
        Else
            h.push(i)
        End If
    End Sub

    Private Function pop(ByRef i As Int64) As Boolean
        If h.pop(i) Then
            assertion.less(i, size)
            assertion.more_or_equal(i, 0)
            If validate() Then
                assertion.is_false(s.empty())
                assertion.equal(i, +s.rbegin())
                assertion.is_true(s.erase(i))
                assertion.equal(h.size(), s.size())
            End If
            Return True
        Else
            If validate() Then
                assertion.is_true(s.empty())
            End If
            Return False
        End If
    End Function

    Private Sub pop()
        Dim i As Int64 = 0
        Dim j As Int64 = 0
        If pop(i) AndAlso pop(j) AndAlso validate() Then
            assertion.more(i, j)
        End If
    End Sub

    Private Sub [erase]()
        If h.empty() Then
            assertion.is_false(h.erase(rnd_int(0, size)))
            If validate() Then
                assertion.is_true(s.empty())
            End If
        Else
            Dim idx As Int64 = rnd_int(0, h.size())
            Dim erased As Int64 = 0
            If validate() Then
                assertion.is_true(h.take(idx, erased))
            End If
            assertion.is_true(h.erase(idx))
            If validate() Then
                assertion.is_true(s.erase(erased))
                assertion.equal(h.size(), s.size())
            End If
        End If
    End Sub

    Public Sub New(Optional ByVal validate As Boolean = True)
        h = New heap(Of Int64)()
        If validate Then
            s = New [set](Of Int64)()
        End If
        insert_call(0.475, AddressOf push)
        insert_call(0.175, AddressOf pop)
        insert_call(0.35, AddressOf [erase])
    End Sub

    Public Overrides Function finish() As Boolean
        If validate() Then
            s.clear()
        End If
        h.clear()
        Return MyBase.finish()
    End Function
End Class
