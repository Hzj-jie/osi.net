
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation

Partial Public Class rlexer
    Public Class macros
        Public Shared ReadOnly [default] As macros
        Private ReadOnly vs As vector(Of pair(Of String, String))

        Shared Sub New()
            [default] = New macros()
            [default].define({({"lw", "a,b,c,d,e,f,g,h,i,j,k,l,m,n,o,p,q,r,s,t,u,v,w,x,y,z"}),
                              ({"uw", "A,B,C,D,E,F,G,H,I,J,K,L,M,N,O,P,Q,R,S,T,U,V,W,X,Y,Z"}),
                              ({"w", "\lw,\uw"}),
                              ({"W", "[\w]!"}),
                              ({"d", "0,1,2,3,4,5,6,7,8,9"}),
                              ({"b", " ,\t,\f,\v,\r,\n,\uFEFF"}),
                              ({"D", "[\d]!"}),
                              ({",", "\x2C"}),
                              ({"[", "\x5B"}),
                              ({"]", "\x5D"}),
                              ({"*", "\x2A"}),
                              ({"+", "\x2B"}),
                              ({"?", "\x3F"}),
                              ({"!", "\x21"}),
                              ({"-", "\x2D"}),
                              ({"\", "\x5C"})})
        End Sub

        Public Sub New(Optional ByVal c As characters = Nothing)
            Me.vs = New vector(Of pair(Of String, String))()
        End Sub

        Public Sub define(ByVal macro As String, ByVal expanded As String)
            assert(Not macro.null_or_empty())
            assert(Not expanded.null_or_empty())
            Dim key As String = characters.macro_escape + macro
            Dim i As UInt32 = 0
            While i < vs.size()
                If strsame(vs(i).first, key) Then
                    vs(i) = pair.emplace_of(key, expanded)
                    Return
                End If
                i += uint32_1
            End While
            vs.emplace_back(pair.emplace_of(key, expanded))
        End Sub

        Public Sub define(ByVal pairs()() As String)
            assert(Not isemptyarray(pairs))
            For i As UInt32 = 0 To array_size(pairs) - uint32_1
                assert(array_size(pairs(CInt(i))) = CUInt(2))
                define(pairs(CInt(i))(0), pairs(CInt(i))(1))
            Next
        End Sub

        Public Sub define(ByVal p As pair(Of String, String))
            assert(Not p Is Nothing)
            define(p.first, p.second)
        End Sub

        Public Sub define(ByVal pairs() As pair(Of String, String))
            assert(Not isemptyarray(pairs))
            For i As UInt32 = 0 To array_size(pairs) - uint32_1
                define(pairs(CInt(i)))
            Next
        End Sub

        Public Sub define(ByVal v As vector(Of pair(Of String, String)))
            define(+v)
        End Sub

        Private Function expand(ByVal s As String,
                                ByVal active As unordered_set(Of UInt32),
                                ByVal sb As StringBuilder) As Boolean
            assert(Not active Is Nothing)
            assert(Not sb Is Nothing)
            Dim pos As UInt32 = 0
            While pos < strlen(s)
                Dim matched As Int32 = npos
                Dim id As UInt32 = 0
                For i As UInt32 = 0 To vs.size() - uint32_1
                    Dim x As Int32 = s.IndexOf(vs(i).first, CInt(pos), StringComparison.Ordinal)
                    If x <> npos AndAlso
                       (matched = npos OrElse
                        x < matched OrElse
                        (x = matched AndAlso strlen(vs(i).first) > strlen(vs(id).first))) Then
                        matched = x
                        id = i
                    End If
                Next
                If matched = npos Then
                    sb.Append(s, CInt(pos), s.Length() - CInt(pos))
                    Exit While
                End If
                If matched > CInt(pos) Then
                    sb.Append(s, CInt(pos), matched - CInt(pos))
                End If
                If active.find(id) <> active.end() Then
                    Return False
                End If
                assert(active.emplace(id).second())
                If Not expand(vs(id).second, active, sb) Then
                    Return False
                End If
                assert(active.erase(id))
                pos = CUInt(matched) + strlen(vs(id).first)
            End While
            Return True
        End Function

        Public Function expand(ByVal s As String, ByRef o As String) As Boolean
            If s.null_or_empty() OrElse vs.empty() Then
                o = s
                Return True
            End If
            Dim sb As New StringBuilder()
            If Not expand(s, New unordered_set(Of UInt32)(), sb) Then
                Return False
            End If
            o = sb.ToString()
            Return True
        End Function

        Public Function expand(ByVal s As String) As String
            Dim o As String = Nothing
            assert(expand(s, o))
            Return o
        End Function

        Public Function export() As vector(Of pair(Of String, String))
            Dim r As New vector(Of pair(Of String, String))()
            If vs.empty() Then
                Return r
            End If
            For i As UInt32 = 0 To vs.size() - uint32_1
                assert(vs(i).first(0) = characters.macro_escape)
                r.emplace_back(pair.emplace_of(strmid(vs(i).first, uint32_1), vs(i).second))
            Next
            Return r
        End Function

        Public Function defined(ByVal macro As String) As Boolean
            If macro.null_or_empty() Then
                Return False
            End If
            If strlen(macro) = uint32_1 OrElse Not macro.StartsWith(characters.macro_escape) Then
                macro = strcat(characters.macro_escape, macro)
            End If
            Dim i As UInt32 = 0
            While i < vs.size()
                If strsame(vs(i).first, macro) Then
                    Return True
                End If
                i += uint32_1
            End While
            Return False
        End Function
    End Class
End Class
