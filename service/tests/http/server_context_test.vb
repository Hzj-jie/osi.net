
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Text
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class server_context_test
    Private Shared Sub run_request(ByVal handler As Func(Of server.context, event_comb),
                                   ByVal build_request As Func(Of UInt16, request_builder))
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(15))})
        Dim handled As Boolean = False
        AddHandler s.context_received,
            Sub(ByVal ctx As server.context)
                Dim ec As event_comb = Nothing
                assert_begin(New event_comb(Function() As Boolean
                                                ec = handler(ctx)
                                                Return waitfor(ec) AndAlso goto_next()
                                            End Function,
                                            Function() As Boolean
                                                assertion.is_true(ec.end_result())
                                                handled = True
                                                ctx.set_status(HttpStatusCode.OK, "OK")
                                                ctx.finish()
                                                Return goto_end()
                                            End Function))
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Dim resp As New client.string_response()
                assertion.is_true(async_sync(build_request(port).request(resp)))
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.is_true(handled)
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    <test>
    Private Shared Sub malformed_query_caches_failure_cleanly()
        run_request(
            Function(ByVal ctx As server.context) As event_comb
                Dim ec1 As event_comb = Nothing
                Dim ec2 As event_comb = Nothing
                Dim r1 As New ref(Of map(Of String, vector(Of String)))()
                Dim r2 As New ref(Of map(Of String, vector(Of String)))()
                Return New event_comb(Function() As Boolean
                                          assertion.is_null(ctx.parse_query())
                                          assertion.is_null(ctx.parse_query())
                                          Dim p1 As vector(Of String) = ctx.parse_path()
                                          assertion.is_not_null(p1)
                                          assertion.is_true(p1.empty())
                                          assertion.reference_equal(ctx.parse_path(), p1)
                                          ec1 = ctx.parse_post_query(r1)
                                          Return waitfor(ec1) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_false(ec1.end_result())
                                          assertion.is_true(r1.empty())
                                          ec2 = ctx.parse_post_query(r2)
                                          Return waitfor(ec2) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_false(ec2.end_result())
                                          assertion.is_true(r2.empty())
                                          Return goto_end()
                                      End Function)
            End Function,
            Function(ByVal port As UInt16) As request_builder
                Return request_builder.[New]().
                    with_url(strcat("http://localhost:", port, "/?=val"))
            End Function)
    End Sub

    <test>
    Private Shared Sub non_form_body_returns_non_null_www_form_urlencoded()
        run_request(
            Function(ByVal ctx As server.context) As event_comb
                Dim ec1 As event_comb = Nothing
                Dim ec2 As event_comb = Nothing
                Dim r1 As New ref(Of server.context.www_form_urlencoded)()
                Dim r2 As New ref(Of server.context.www_form_urlencoded)()
                Return New event_comb(Function() As Boolean
                                          ec1 = ctx.parse_www_form_encoded_body(r1)
                                          Return waitfor(ec1) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec1.end_result())
                                          assertion.is_not_null(+r1)
                                          assertion.is_false((+r1).is_www_form_urlencoded)
                                          assertion.is_not_null((+r1).encoder)
                                          assertion.is_not_null((+r1).query)
                                          assertion.is_true((+r1).query.empty())
                                          ec2 = ctx.parse_www_form_encoded_body(r2)
                                          Return waitfor(ec2) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec2.end_result())
                                          assertion.reference_equal(+r2, +r1)
                                          Return goto_end()
                                      End Function)
            End Function,
            Function(ByVal port As UInt16) As request_builder
                Return request_builder.[New]().
                    with_url(strcat("http://localhost:", port, "/")).
                    with_header("Content-Type", "text/plain; charset=utf-8").
                    with_body("plain text", Encoding.UTF8())
            End Function)

        run_request(
            Function(ByVal ctx As server.context) As event_comb
                Dim ec1 As event_comb = Nothing
                Dim ec2 As event_comb = Nothing
                Dim ec3 As event_comb = Nothing
                Dim r1 As New ref(Of server.context.www_form_urlencoded)()
                Dim r2 As New ref(Of server.context.www_form_urlencoded)()
                Dim pq As New ref(Of map(Of String, vector(Of String)))()
                Return New event_comb(Function() As Boolean
                                          ec1 = ctx.parse_www_form_encoded_body(r1)
                                          Return waitfor(ec1) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec1.end_result())
                                          assertion.is_not_null(+r1)
                                          assertion.is_false((+r1).is_www_form_urlencoded)
                                          assertion.is_not_null((+r1).encoder)
                                          assertion.is_not_null((+r1).query)
                                          assertion.is_true((+r1).query.empty())
                                          ec2 = ctx.parse_www_form_encoded_body(r2)
                                          Return waitfor(ec2) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec2.end_result())
                                          assertion.reference_equal(+r2, +r1)
                                          ec3 = ctx.parse_post_query(pq)
                                          Return waitfor(ec3) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec3.end_result())
                                          assertion.is_not_null(+pq)
                                          assertion.equal((+pq)("k"), vector.of("v"))
                                          Return goto_end()
                                      End Function)
            End Function,
            Function(ByVal port As UInt16) As request_builder
                Return request_builder.[New]().
                    with_url(strcat("http://localhost:", port, "/?k=v"))
            End Function)
    End Sub

    <test>
    Private Shared Sub parse_post_query_merges_url_and_form_body()
        run_request(
            Function(ByVal ctx As server.context) As event_comb
                Dim ec1 As event_comb = Nothing
                Dim ec2 As event_comb = Nothing
                Dim r1 As New ref(Of map(Of String, vector(Of String)))()
                Dim r2 As New ref(Of map(Of String, vector(Of String)))()
                Return New event_comb(Function() As Boolean
                                          ec1 = ctx.parse_post_query(r1)
                                          Return waitfor(ec1) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec1.end_result())
                                          assertion.is_not_null(+r1)
                                          assertion.equal((+r1).size(), CUInt(3))
                                          assertion.equal((+r1)("a"), vector.of("1"))
                                          assertion.equal((+r1)("b"), vector.of("url", "post"))
                                          assertion.equal((+r1)("c"), vector.of("3"))
                                          ec2 = ctx.parse_post_query(r2)
                                          Return waitfor(ec2) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec2.end_result())
                                          assertion.reference_equal(+r2, +r1)
                                          Return goto_end()
                                      End Function)
            End Function,
            Function(ByVal port As UInt16) As request_builder
                Return request_builder.[New]().
                    with_url(strcat("http://localhost:", port, "/?a=1&b=url")).
                    with_header("Content-Type", "application/x-www-form-urlencoded; charset=utf-8").
                    with_body("b=post&c=3", Encoding.UTF8())
            End Function)

        run_request(
            Function(ByVal ctx As server.context) As event_comb
                Dim ec As event_comb = Nothing
                Dim r As New ref(Of map(Of String, vector(Of String)))()
                Return New event_comb(Function() As Boolean
                                          ec = ctx.parse_post_query(r)
                                          Return waitfor(ec) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assertion.is_true(ec.end_result())
                                          assertion.is_not_null(+r)
                                          assertion.equal((+r).size(), CUInt(1))
                                          assertion.equal((+r)("x"), vector.of("9"))
                                          Return goto_end()
                                      End Function)
            End Function,
            Function(ByVal port As UInt16) As request_builder
                Return request_builder.[New]().
                    with_url(strcat("http://localhost:", port, "/")).
                    with_header("Content-Type", "application/x-www-form-urlencoded; charset=utf-8").
                    with_body("x=9", Encoding.UTF8())
            End Function)
    End Sub

    <test>
    Private Shared Sub add_port_string_rejects_invalid_ports()
        Dim s As New server()
        assertion.is_false(s.add_port(""))
        assertion.is_false(s.add_port(CType(Nothing, String)))
        assertion.is_false(s.add_port("abc"))
        assertion.is_false(s.add_port("-1"))
        assertion.is_false(s.add_port("99999"))
        assertion.equal(s.prefixes_count(), 0)

        assertion.is_true(s.add_port("8080"))
        assertion.equal(s.prefixes_count(), 1)
    End Sub

    Private Sub New()
    End Sub
End Class
