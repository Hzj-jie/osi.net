
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml.onebound(Of Char)
Imports evaluator = osi.service.ml.wordbreaker.cjk.evaluator
Imports cjk_trainer = osi.service.ml.wordbreaker.cjk.trainer

Namespace wordbreaker.cjk
    <test>
    Public NotInheritable Class evaluator_test
        <test>
        Private Shared Sub breaks_cjk_words_and_skips_non_cjk()
            Dim m As model = cjk_trainer.train({"北京", "欢迎", "上海"}).normalize()
            Dim e As New evaluator(m)
            assertion.equal(e("北京欢迎, hello 上海!"), vector.of("北京", "欢迎", "上海"))
        End Sub

        <test>
        <command_line_specified>
        Private Shared Sub from_model()
            Dim m As model = model.load("cjk.model.bin")
            Dim e As New evaluator(m)
            Using o As StreamWriter = New StreamWriter("cjk.result.txt")
                e.break(File.ReadLines("cjk.evaluation.txt"),
                        Sub(ByVal s As String)
                            o.WriteLine(s)
                            o.Flush()
                        End Sub)
            End Using
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
