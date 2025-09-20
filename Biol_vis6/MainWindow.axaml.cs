using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Biol_vis6
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
#if DEBUG
            this.AttachDevTools();
#endif
        }

        private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

        private void StartButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            try
            {
                var gameData = new GameData
                {
                    Rows = (int)(this.FindControl<NumericUpDown>("RowsNumericUpDown")?.Value ?? 0),
                    Columns = (int)(this.FindControl<NumericUpDown>("ColumnsNumericUpDown")?.Value ?? 0),
                    Time = (int)(this.FindControl<NumericUpDown>("TimeNumericUpDown")?.Value ?? 0),
                    DydelfCount = (int)(this.FindControl<NumericUpDown>("DydelfNumericUpDown")?.Value ?? 0),
                    SzopCount = (int)(this.FindControl<NumericUpDown>("SzopNumericUpDown")?.Value ?? 0),
                    KrokodylCount = (int)(this.FindControl<NumericUpDown>("KrokodylNumericUpDown")?.Value ?? 0)
                };

                new GameWindow(gameData).Show();
                Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void ExitButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Close();
    }

    public class GameData
    {
        public int Rows { get; set; }
        public int Columns { get; set; }
        public int Time { get; set; }
        public int DydelfCount { get; set; }
        public int SzopCount { get; set; }
        public int KrokodylCount { get; set; }
    }
}