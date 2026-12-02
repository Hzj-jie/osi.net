
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports System.IO
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml.boolaffinity(Of String)

Namespace boolaffinity
    <test>
    Public NotInheritable Class model_test
        <test>
        <repeat(100)>
        Private Shared Sub load_and_dump()
            Using ms As MemoryStream = New MemoryStream()
                Dim m As New model()
                For i As Int32 = 0 To 100
                    Dim k As String = guid_str()
                    If m.has(k) Then
                        Continue For
                    End If
                    If rnd_bool() Then
                        m.set(k,
                              thread_random.of_double.larger_than_0_and_less_or_equal_than_1(),
                              thread_random.of_double.larger_or_equal_than_0_and_less_than_1())
                    Else
                        m.set(k,
                              thread_random.of_double.larger_or_equal_than_0_and_less_than_1(),
                              thread_random.of_double.larger_than_0_and_less_or_equal_than_1())
                    End If
                Next
                assertion.is_true(m.dump(ms))
                ms.Position() = 0
                Dim m2 As New model()
                assertion.is_true(m2.load(ms))
                assertion.equal(m, m2)
            End Using
        End Sub

        <test>
        Private Shared Sub affinity_and_model_equality_and_hash_code()
            Dim def_a As New model.affinity()
            assertion.is_false(def_a.Equals(DirectCast(Nothing, Object)))
            assertion.is_false(def_a.Equals("x"))
            assertion.is_false(def_a.Equals(0))
            assertion.is_true(def_a.Equals(CObj(New model.affinity())))

            Dim z_pos_t As New model.affinity(0.0, 1.0)
            Dim z_neg_t As New model.affinity(-0.0, 1.0)
            assertion.is_true(z_pos_t.Equals(z_neg_t))
            assertion.equal(z_pos_t.GetHashCode(), z_neg_t.GetHashCode())

            Dim z_pos_f As New model.affinity(1.0, 0.0)
            Dim z_neg_f As New model.affinity(1.0, -0.0)
            assertion.is_true(z_pos_f.Equals(z_neg_f))
            assertion.equal(z_pos_f.GetHashCode(), z_neg_f.GetHashCode())

            Dim m1 As New model()
            m1.set("a", 0.25, 0.75)
            m1.set("b", 0.0, 1.0)
            Dim m2 As New model()
            m2.set("a", 0.25, 0.75)
            m2.set("b", -0.0, 1.0)

            assertion.is_false(m1.Equals(Nothing))
            assertion.is_false(m1.Equals("x"))
            assertion.is_true(m1.Equals(m2))
            assertion.is_true(m1.Equals(CObj(m2)))
            assertion.equal(m1.GetHashCode(), m2.GetHashCode())

            Dim hs As New HashSet(Of model)()
            assertion.is_true(hs.Add(m1))
            assertion.is_false(hs.Add(m2))
            assertion.equal(hs.Count(), 1)

            Dim us As New unordered_set(Of model)()
            assertion.is_true(us.insert(m1).second)
            assertion.not_equal(us.find(m2), us.end())
            assertion.equal(us.size(), CUInt(1))
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
