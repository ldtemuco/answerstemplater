using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace AnswersTemplater;

public partial class Editor : Window
{
    readonly int[] key = Enumerable.Repeat(-1, 60).ToArray();

    readonly ComboBox[] boxes = new ComboBox[60];
    Preview? preview;
    Settings? settings;
    bool busy;
    bool teacher;
    public Editor()
    {
        InitializeComponent();
        var area = SystemParameters.WorkArea;
        Height = Math.Min(Height, area.Height - 12);
        Left = area.Left + Math.Max(0, (area.Width - 1080) / 2);
        Top = area.Top + (area.Height - Height) / 2;
        Date.SelectedDate = DateTime.Today;
        Exam.ItemsSource = new[] { "Competencia Lectora", "Competencia Matemática 1", "Ciencias Técnico Profesional", "Ciencias Biología", "Ciencias Física", "Ciencias Química", "Historia y Ciencias Sociales", "Competencia Matemática 2" };
        Exam.SelectedIndex = 0;
        for (int i = 0; i < 60; i++)
        {
            int n = i % 3 * 20 + i / 3;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            row.Children.Add(new TextBlock { Text = $"{n + 1:00}", Width = 29, VerticalAlignment = VerticalAlignment.Center });
            var box = boxes[n] = new ComboBox { Width = 63, Height = 28, ItemsSource = new[] { "—", "A", "B", "C", "D", "E" }, SelectedIndex = 0, ToolTip = $"Pregunta {n + 1}", TabIndex = 100 + n };
            box.SelectionChanged += (_, _) => { key[n] = box.SelectedIndex - 1; Refresh(); };
            row.Children.Add(box); Answers.Children.Add(row);
        }
        Loaded += (_, _) =>
        {
            if (Exam.Template.FindName("PART_EditableTextBox", Exam) is TextBox input)
            {
                input.MaxLength = 30;
                input.TextChanged += (_, _) => Dispatcher.InvokeAsync(Refresh);
            }
            Exam.SelectionChanged += (_, _) => Dispatcher.InvokeAsync(Refresh);
            Date.SelectedDateChanged += (_, _) => Refresh();
            foreach (var field in new[] { Form, Count, Ink, Heading }) field.TextChanged += (_, _) => Refresh();
            Form.LostFocus += (_, _) => { if (Regex.IsMatch(Form.Text, "^[0-9]{1,3}$")) Form.Text = Form.Text.PadLeft(3, '0'); };
            ShowPreview();
        };
    }

    private static string GenerateIdentifier()
    {
        string date = DateTime.Now.ToString("ddMM");
        string random = Random.Shared.Next(0, 1000000).ToString("D6");

        return $"{date}{random}";
    }


    void OpenPreview(object s, RoutedEventArgs e) => ShowPreview();
    void ShowPreview()
    {
        if (preview != null) { preview.WindowState = WindowState.Normal; preview.Activate(); return; }
        var area = SystemParameters.WorkArea;
        var p = preview = new Preview { Height = Height, Top = Top, Left = Math.Min(Left + ActualWidth + 10, area.Right - 610) };
        p.Teacher.IsChecked = teacher;
        p.Student.Checked += (_, _) => { teacher = false; Refresh(); };
        p.Teacher.Checked += (_, _) => { teacher = true; Refresh(); };
        p.Closed += (_, _) => preview = null;
        p.Save.Click += Export;
        p.Show(); Refresh();
    }
    void Refresh()
    {
        if (busy) return;
        string? error = null;
        if (!int.TryParse(Count.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n < 1 || n > 60) error = "Indica entre 1 y 60 preguntas.";
        else if (!Regex.IsMatch(Form.Text, "^[0-9]{1,3}$")) error = "La forma requiere de 1 a 3 dígitos.";
        else if (Date.SelectedDate == null) error = "Elige la fecha.";
        else if (Exam.Text.Trim().Length is < 1 or > 30) error = "Indica una evaluación de hasta 30 caracteres.";
        else if (!Regex.IsMatch(Ink.Text, "^#[0-9a-fA-F]{6}$")) error = "Usa un color hexadecimal como #ED6928.";
        Save.IsEnabled = false;
        if (error != null)
        {
            settings = null; Status.Text = error;
            if (preview != null) { preview.Info.Text = error; preview.Save.IsEnabled = false; preview.Sheet.Source = null; }
            return;
        }
        var color = (Color)ColorConverter.ConvertFromString(Ink.Text);
        Swatch.Background = new SolidColorBrush(color);
        settings = new Settings(Date.SelectedDate!.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), Heading.Text.Trim(), Exam.Text.Trim(), Form.Text.PadLeft(3, '0'), n, color);
        for (int i = 0; i < 60; i++) ((StackPanel)boxes[i].Parent).Visibility = i < n ? Visibility.Visible : Visibility.Hidden;
        int complete = key.Take(n).Count(k => k >= 0);
        Status.Text = $"{complete} de {n} respuestas definidas." + (complete < n ? " Completa la clave para exportar ambas hojas." : "");
        Save.IsEnabled = complete == n;
        if (preview == null) return;
        preview.Info.Text = teacher ? $"Clave de perforación · {complete} de {n}" : $"{n} preguntas · Forma {settings.Form}";
        preview.Save.IsEnabled = complete == n;
        preview.Sheet.Source = new Page(settings, teacher ? key : null).Image();
    }
    void Randomize(object s, RoutedEventArgs e)
    {
        if (settings == null) return;
        if (key.Take(settings.Count).Any(k => k >= 0) && MessageBox.Show(this, "¿Reemplazar la clave actual?", "Generar al azar", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        busy = true;
        for (int i = 0; i < settings.Count; i++) boxes[i].SelectedIndex = Random.Shared.Next(1, 6);
        busy = false;
        if (preview != null) preview.Teacher.IsChecked = true;
        Refresh();
    }
    void Pick(object s, RoutedEventArgs e)
    {
        var c = settings?.Ink ?? Colors.OrangeRed;
        using var dialog = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B) };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) Ink.Text = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
    }
    private void Export(object sender, RoutedEventArgs e)
    {
        if (settings == null)
        {
            return;
        }

        if (key.Take(settings.Count).Any(k => k < 0))
        {
            MessageBox.Show(
                this,
                "Debe completar todas las respuestas antes de exportar.",
                "Clave incompleta",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );

            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = "Seleccione la carpeta de destino",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        Write(dialog.FolderName);
    }
    private void Write(string folder)
    {
        if (settings == null)
        {
            return;
        }

        string identifier = GenerateIdentifier();

        string studentFile = Path.Combine(
            folder,
            $"plantilla_estudiante_{identifier}.pdf"
        );

        string teacherFile = Path.Combine(
            folder,
            $"plantilla_profesor_{identifier}.pdf"
        );

        string answersFile = Path.Combine(
            folder,
            $"plantilla_respuestas_{identifier}.xlsx"
        );

        string[] files =
        {
        studentFile,
        teacherFile,
        answersFile
    };

        var existingFiles = files
            .Where(File.Exists)
            .Select(Path.GetFileName)
            .ToArray();

        if (existingFiles.Length > 0)
        {
            var result = MessageBox.Show(
                this,
                "Los siguientes archivos ya existen:\n\n" +
                string.Join("\n", existingFiles) +
                "\n\n¿Desea reemplazarlos?",
                "Confirmar reemplazo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No
            );

            if (result != MessageBoxResult.Yes)
            {
                return;
            }
        }

        try
        {
            // Generar documentos en memoria
            byte[] studentPdf = new Page(
                settings,
                null,
                identifier
            ).Pdf();

            byte[] teacherPdf = new Page(
                settings,
                key,
                identifier
            ).Pdf();

            byte[] answersExcel = ExcelExporter.Generate(
                settings,
                key,
                identifier
            );

            // Guardar documentos
            File.WriteAllBytes(studentFile, studentPdf);
            File.WriteAllBytes(teacherFile, teacherPdf);
            File.WriteAllBytes(answersFile, answersExcel);

            MessageBox.Show(
                this,
                "Los tres documentos se han generado correctamente.\n\n" +
                $"{Path.GetFileName(studentFile)}\n" +
                $"{Path.GetFileName(teacherFile)}\n" +
                $"{Path.GetFileName(answersFile)}",
                "Exportación completada",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"No se pudo completar la exportación.\n\n{ex.Message}",
                "Error de exportación",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        var result = MessageBox.Show(
            this,
            "¿Está seguro de que desea salir?\n\n" +
            "Los cambios no guardados se perderán.",
            "Confirmar salida",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No
        );

        if (result != MessageBoxResult.Yes)
        {
            e.Cancel = true;
        }

        base.OnClosing(e);
    }
}
