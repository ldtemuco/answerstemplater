using ClosedXML.Excel;
using System;
using System.IO;

namespace AnswersTemplater;

public static class ExcelExporter
{
    public static byte[] Generate(
        Settings settings,
        int[] key,
        string identifier)
    {
        using var workbook = new XLWorkbook();

        var sheet = workbook.Worksheets.Add("RESPUESTAS");

        // Color de la evaluación
        var color = XLColor.FromArgb(
            settings.Ink.R,
            settings.Ink.G,
            settings.Ink.B
        );

        // Información general
        sheet.Cell("A1").Value = "Identificador";
        sheet.Cell("A2").Value = "Evaluación";
        sheet.Cell("A3").Value = "Forma";
        sheet.Cell("A4").Value = "Fecha";
        sheet.Cell("A5").Value = "Preguntas";

        sheet.Cell("B1").Style.NumberFormat.Format = "@";
        sheet.Cell("B1").Value = identifier;

        sheet.Cell("B2").Value = settings.Exam;

        sheet.Cell("B3").Style.NumberFormat.Format = "@";
        sheet.Cell("B3").Value = settings.Form;

        sheet.Cell("B4").Value = settings.Date;
        sheet.Cell("B5").Value = settings.Count;

        // Estilo de la información general
        sheet.Range("A1:A5").Style.Font.Bold = true;

        sheet.Range("B1:B5").Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Left;

        // Encabezado de respuestas
        sheet.Cell("A7").Value = "PREGUNTA";
        sheet.Cell("B7").Value = "RESPUESTA";

        var header = sheet.Range("A7:B7");

        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = color;

        header.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        // Clave de respuestas
        for (int i = 0; i < settings.Count; i++)
        {
            int row = i + 8;

            if (key[i] < 0 || key[i] > 4)
            {
                throw new InvalidOperationException(
                    $"La pregunta {i + 1} no tiene una respuesta válida."
                );
            }

            sheet.Cell(row, 1).Value = i + 1;
            sheet.Cell(row, 2).Value = ((char)('A' + key[i])).ToString();
        }

        // Formato de la tabla
        int lastRow = settings.Count + 7;

        var table = sheet.Range(7, 1, lastRow, 2);

        table.Style.Border.OutsideBorder =
            XLBorderStyleValues.Thin;

        table.Style.Border.InsideBorder =
            XLBorderStyleValues.Thin;

        table.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        table.Style.Alignment.Vertical =
            XLAlignmentVerticalValues.Center;

        // Dimensiones
        sheet.Column(1).Width = 20;
        sheet.Column(2).Width = 38;

        sheet.Rows(1, lastRow).Height = 20;
        sheet.Row(7).Height = 25;

        // Inmovilizar encabezado
        sheet.SheetView.FreezeRows(7);

        // Generar documento en memoria
        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        return stream.ToArray();
    }
}