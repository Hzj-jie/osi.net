
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public NotInheritable Class optional_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        Dim p As [optional](Of Object) = [optional].of(New Object())
        assertion.is_true(p)
        assertion.is_false(Not p)
        assertion.is_false(p.empty())
        assertion.is_not_null(+p)
        assertion.is_not_null(-p)
        assertion.reference_equal(p.or_assert(), +p)

        p = [optional].empty(Of Object)()
        assertion.is_false(p)
        assertion.is_true(Not p)
        assertion.is_true(p.empty())
        assertion.is_null(-p)
        assertion.equal(p.ToString(), "optional.empty()")

        assertion.is_true([optional].new_or_empty(DirectCast(Nothing, String)).empty())
        assertion.equal(+[optional].new_or_empty("hi"), "hi")
        assertion.is_true([optional].of_nullable(DirectCast(Nothing, String)).empty())
        assertion.equal(+[optional].of_nullable("ok"), "ok")

        Dim factory_calls As Int32 = 0
        Dim opt_false As [optional](Of Int32) = [optional].optionally(False, Function() As Int32
                                                                                 factory_calls += 1
                                                                                 Return 10
                                                                             End Function)
        assertion.is_true(opt_false.empty())
        assertion.equal(factory_calls, 0)
        Dim opt_true As [optional](Of Int32) = [optional].optionally(True, Function() As Int32
                                                                               factory_calls += 1
                                                                               Return 42
                                                                           End Function)
        assertion.equal(+opt_true, 42)
        assertion.equal(factory_calls, 1)
        assertion.equal(opt_true.ToString(), "optional(42)")

        Dim map_calls As Int32 = 0
        assertion.equal(+opt_true.map(Function(ByVal x As Int32) As String
                                          map_calls += 1
                                          Return x.ToString()
                                      End Function),
                        "42")
        assertion.equal(map_calls, 1)
        assertion.is_true([optional].empty(Of Int32)().map(Function(ByVal x As Int32) As String
                                                               map_calls += 1
                                                               Return x.ToString()
                                                           End Function).empty())
        assertion.equal(map_calls, 1)

        Dim fallback_calls As Int32 = 0
        assertion.equal(opt_true.or_else(7), 42)
        assertion.equal(opt_true.or_else(Function() As Int32
                                             fallback_calls += 1
                                             Return 7
                                         End Function),
                        42)
        assertion.equal(fallback_calls, 0)
        assertion.equal([optional].empty(Of Int32)().or_else(7), 7)
        assertion.equal([optional].empty(Of Int32)().or_else(Function() As Int32
                                                                 fallback_calls += 1
                                                                 Return 9
                                                             End Function),
                        9)
        assertion.equal(fallback_calls, 1)

        Dim seen As Int32 = 0
        opt_true.if_present(Sub(ByVal x As Int32)
                                seen = x
                            End Sub)
        assertion.equal(seen, 42)
        [optional].empty(Of Int32)().if_present(Sub(ByVal x As Int32)
                                                    seen = -1
                                                End Sub)
        assertion.equal(seen, 42)

        Dim a1 As [optional](Of Byte()) = [optional].of(New Byte() {1, 2})
        Dim a2 As [optional](Of Byte()) = [optional].of(New Byte() {1, 2})
        Dim a3 As [optional](Of Byte()) = [optional].of(New Byte() {1, 3})
        assertion.is_true(equal(a1, a2))
        assertion.is_true(a1.Equals(a2))
        assertion.is_true(a1.Equals(CObj(a2)))
        assertion.equal(a1.GetHashCode(), a2.GetHashCode())
        assertion.is_false(equal(a1, a3))
        assertion.is_false(a1.Equals(a3))
        assertion.is_false(a1.Equals(CObj(a3)))

        Dim v1 As [optional](Of vector(Of Int32)) = [optional].of(vector.emplace_of(1, 2))
        Dim v2 As [optional](Of vector(Of Int32)) = [optional].of(vector.emplace_of(1, 2))
        assertion.is_true(equal(v1, v2))
        assertion.equal(v1.GetHashCode(), v2.GetHashCode())

        Dim empty_i As [optional](Of Int32) = [optional].empty(Of Int32)()
        Dim default_i As New [optional](Of Int32)()
        Dim zero_i As [optional](Of Int32) = [optional].of(0)
        assertion.is_true(empty_i.Equals(default_i))
        assertion.is_true(empty_i.Equals(CObj(default_i)))
        assertion.equal(empty_i.GetHashCode(), 0)
        assertion.equal(default_i.GetHashCode(), 0)
        assertion.is_false(empty_i.Equals(zero_i))
        assertion.is_false(zero_i.Equals(empty_i))
        assertion.is_false(empty_i.Equals(CObj(Nothing)))
        assertion.is_false(opt_true.Equals(CObj(Nothing)))
        assertion.is_false(opt_true.Equals(CObj([optional].of(42L))))
        assertion.is_false(opt_true.Equals(CObj(42)))
        assertion.is_false(opt_true.Equals(CObj("42")))

        Dim m As New unordered_map(Of [optional](Of Byte()), String)()
        m(a1) = "pair"
        m([optional].empty(Of Byte())()) = "none"
        assertion.equal(m([optional].of(New Byte() {1, 2})), "pair")
        assertion.equal(m(New [optional](Of Byte())()), "none")
        assertion.is_true(m.find(a3) = m.end())

        Return True
    End Function
End Class
