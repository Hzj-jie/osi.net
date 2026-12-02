
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class binding_flags_test
    <test>
    Private Shared Sub return_default()
        Dim bf As BindingFlags = Nothing
        assertion.is_true(bf.from_str(default_str))
        assertion.equal(bf, BindingFlags.Default)

        bf = Nothing
        assertion.is_true(bf.from_str(""))
        assertion.equal(bf, BindingFlags.Default)

        bf = Nothing
        assertion.is_true(bf.from_str("|,    " + character.tab))
        assertion.equal(bf, BindingFlags.Default)

        bf = Nothing
        assertion.is_true(bf.method_from_str(default_str))
        assertion.equal(bf, BindingFlags.Default Or BindingFlags.InvokeMethod)

        bf = Nothing
        assertion.is_true(bf.method_from_str(""))
        assertion.equal(bf, BindingFlags.Default Or BindingFlags.InvokeMethod)

        bf = Nothing
        assertion.is_true(bf.method_from_str("|,"))
        assertion.equal(bf, BindingFlags.Default Or BindingFlags.InvokeMethod)
    End Sub

    <test>
    Private Shared Sub should_fail()
        Dim bf As BindingFlags = Nothing
        assertion.is_false(bf.from_str("what's this"))
        assertion.is_false(bf.from_str("private|public?"))
    End Sub

    <test>
    Private Shared Sub predefined_cases()
        Dim bf As BindingFlags = Nothing
        assertion.is_true(bf.from_str("private"))
        assertion.equal(bf, BindingFlags.NonPublic)

        bf = Nothing
        assertion.is_true(bf.from_str("protected"))
        assertion.equal(bf, BindingFlags.NonPublic)
    End Sub

    <test>
    <repeat(1000)>
    Private Shared Sub random_case()
        Dim separators() As String = strsplitter.with_default_separators(character.sheffer, character.comma)
        Dim random_separator As Func(Of String) = Function() As String
                                                      Return separators(rnd_int(0, array_size_i(separators)))
                                                  End Function
        Dim bf As BindingFlags = Nothing
        Dim s As StringBuilder = New StringBuilder()
        enum_def(Of BindingFlags).foreach(Sub(ByVal x As BindingFlags, ByVal y As String)
                                              If rnd_bool() Then
                                                  bf = bf Or x
                                                  s.Append(random_separator())
                                                  If rnd_bool() Then
                                                      s.Append(random_separator())
                                                  End If
                                                  s.Append(y)
                                                  If rnd_bool() Then
                                                      s.Append(random_separator())
                                                  End If
                                              End If
                                          End Sub)
        Dim nbf As BindingFlags = Nothing
        assertion.is_true(nbf.from_str(Convert.ToString(s)))
        assertion.equal(nbf, bf)

        nbf = Nothing
        assertion.is_true(nbf.method_from_str(Convert.ToString(s)))
        assertion.equal(nbf, bf Or BindingFlags.InvokeMethod)
    End Sub

    <test>
    Private Shared Sub failed_parse_preserves_target_and_method_binding_flags_serializer()
        For Each bad As String In {"what's this", "private|public?"}
            Dim bf As BindingFlags = BindingFlags.Instance
            assertion.is_false(bf.from_str(bad), bad)
            assertion.equal(bf, BindingFlags.Instance, bad)

            bf = BindingFlags.Instance
            assertion.is_false(bf.method_from_str(bad), bad)
            assertion.equal(bf, BindingFlags.Instance, bad)

            Dim mbf As New method_binding_flags(BindingFlags.Static)
            assertion.is_false(string_serializer.from_str(bad, mbf), bad)
            assertion.equal(CType(mbf, BindingFlags), BindingFlags.Static Or BindingFlags.InvokeMethod, bad)
        Next

        Dim cases() As Tuple(Of String, BindingFlags) = {
            Tuple.Create("private", BindingFlags.NonPublic Or BindingFlags.InvokeMethod),
            Tuple.Create("protected", BindingFlags.NonPublic Or BindingFlags.InvokeMethod),
            Tuple.Create("public|static", BindingFlags.Public Or BindingFlags.Static Or BindingFlags.InvokeMethod),
            Tuple.Create("public, instance", BindingFlags.Public Or BindingFlags.Instance Or BindingFlags.InvokeMethod),
            Tuple.Create("", BindingFlags.Default Or BindingFlags.InvokeMethod)
        }
        For Each c As Tuple(Of String, BindingFlags) In cases
            Dim mbf As method_binding_flags = Nothing
            assertion.is_true(string_serializer.from_str(c.Item1, mbf), c.Item1)
            assertion.equal(CType(mbf, BindingFlags), c.Item2, c.Item1)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
