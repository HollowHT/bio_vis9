using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;

namespace Biol_vis6
{
    public partial class GameWindow : Window
    {
        private enum CellType { Empty, Dydelf, Szop, Krokodyl }

        private class Cell
        {
            public CellType Type { get; init; }
            public bool IsRevealed { get; set; }
            public Button Button { get; set; }
        }

        private readonly Cell[,] _cells;
        private readonly GameData _data;
        private int _dydelfsFound;
        private int _timeLeft;
        private Timer? _timer;
        private TextBlock? _timerText;

        public GameWindow(GameData data)
        {
            InitializeComponent();
            DataContext = data;

            _data = data;
            _cells = new Cell[data.Rows, data.Columns];
            _timeLeft = data.Time;

            SetupGameParameters();
            SetupTimerDisplay();
            SetupBoard();

            StartTimer();
        }

        private void SetupGameParameters()
        {
            var info = this.FindControl<TextBlock>("GameParametersTextBlock");
            if (info != null)
            {
                info.Text =
                    $"Plansza: {_data.Rows} x {_data.Columns}\n" +
                    $"Czas: {_data.Time} sekund\n" +
                    $"Dydelfy: {_data.DydelfCount}\n" +
                    $"Szopy: {_data.SzopCount}\n" +
                    $"Krokodyle: {_data.KrokodylCount}";
            }
        }

        private void SetupTimerDisplay()
        {
            _timerText = this.FindControl<TextBlock>("TimerTextBlock");
            UpdateTimerDisplay();
        }

        private void SetupBoard()
        {
            var board = this.FindControl<UniformGrid>("GameBoard");
            board.Columns = _data.Columns;
            board.Rows = _data.Rows;

            var indices = Enumerable.Range(0, _data.Rows * _data.Columns).ToList();
            Shuffle(indices, new Random());

            PlaceEntities(CellType.Dydelf, _data.DydelfCount, indices);
            PlaceEntities(CellType.Szop, _data.SzopCount, indices);
            PlaceEntities(CellType.Krokodyl, _data.KrokodylCount, indices);

            foreach (var idx in indices)
            {
                int r = idx / _data.Columns;
                int c = idx % _data.Columns;
                _cells[r, c] = new Cell { Type = CellType.Empty };
            }

            for (int r = 0; r < _data.Rows; r++)
            {
                for (int c = 0; c < _data.Columns; c++)
                {
                    var btn = new Button
                    {
                        Content = string.Empty,
                        Padding = new Thickness(8),
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        HorizontalContentAlignment = HorizontalAlignment.Center,
                        VerticalContentAlignment = VerticalAlignment.Center
                    };
                    int rr = r, cc = c;
                    btn.Click += async (_, _) => await RevealCell(rr, cc);
                    _cells[r, c].Button = btn;
                    board.Children.Add(btn);
                }
            }
        }

        private void PlaceEntities(CellType type, int count, List<int> pool)
        {
            for (int i = 0; i < count; i++)
            {
                int idx = pool[i];
                int r = idx / _data.Columns;
                int c = idx % _data.Columns;
                _cells[r, c] = new Cell { Type = type };
            }
            pool.RemoveRange(0, count);
        }

        private void StartTimer()
        {
            _timer = new Timer(1000);
            _timer.Elapsed += (_, _) => OnTick();
            _timer.AutoReset = true;
            _timer.Start();
        }

        private void StopTimer()
        {
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
        }

        private async void OnTick()
        {
            _timeLeft--;

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                UpdateTimerDisplay();
                if (_timeLeft <= 0)
                {
                    StopTimer();
                    ShowEndMessage("Czas minął! Nie znalazłeś wszystkich dydelfów. Zagrać ponownie?");
                }
            });
        }

        private void UpdateTimerDisplay()
        {
            if (_timerText != null)
            {
                var formatted = TimeSpan.FromSeconds(_timeLeft).ToString(@"mm\:ss");
                _timerText.Text = $"Pozostały czas: {formatted}";
            }
        }

        private async Task RevealCell(int r, int c)
        {
            if (_timeLeft <= 0) return;

            var cell = _cells[r, c];
            if (cell.IsRevealed) return;

            cell.IsRevealed = true;
            cell.Button.Content = cell.Type.ToString();

            switch (cell.Type)
            {
                case CellType.Dydelf:
                    cell.Button.Content = "opossum";
                    _dydelfsFound++;
                    if (_dydelfsFound == _data.DydelfCount)
                    {
                        StopTimer();
                        await ShowEndMessage($"Wygrana! Wszystkie dydelfy znalezione w {_data.Time - _timeLeft} sekund.");
                    }
                    break;

                case CellType.Szop:
                    cell.Button.Content = "szope";
                    await Task.Delay(2000);
                    ResetSzopAndNeighbours(r, c);
                    break;

                case CellType.Krokodyl:
                    await HandleKrokodyl(cell);
                    break;
            }
        }

        private void ResetSzopAndNeighbours(int r, int c)
        {
            _cells[r, c].Button.Content = string.Empty;
            _cells[r, c].IsRevealed = false;

            foreach (var (rr, cc) in GetNeighbours(r, c))
            {
                if (_cells[rr, cc].Type == CellType.Dydelf && _cells[rr, cc].IsRevealed)
                {
                    _dydelfsFound--;
                }
                _cells[rr, cc].IsRevealed = false;
                _cells[rr, cc].Button.Content = string.Empty;
            }
        }

        private async Task HandleKrokodyl(Cell cell)
        {
            cell.Button.Content = "chomp";
            bool escaped = false;

            void RetryClick(object? s, EventArgs e)
            {
                escaped = true;
                cell.Button.Content = "un-chomp";
                cell.Button.Click -= RetryClick;
            }

            cell.Button.Click += RetryClick;
            await Task.Delay(2000);
            cell.Button.Click -= RetryClick;

            if (!escaped)
            {
                StopTimer();
                await ShowEndMessage("Krokodyl Cię dorwał! Zagrać ponownie?");
            }
        }

        private IEnumerable<(int, int)> GetNeighbours(int r, int c)
        {
            for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int rr = r + dr, cc = c + dc;
                if (rr >= 0 && rr < _data.Rows && cc >= 0 && cc < _data.Columns)
                    yield return (rr, cc);
            }
        }

        private async Task ShowEndMessage(string text)
        {
            StopTimer();
            bool again = await MessageBoxCustom.ShowAsync(this, "Koniec gry", text);
            if (again)
            {
                new MainWindow().Show();
                Close();
            }
            else Close();
        }

        private static void Shuffle<T>(IList<T> list, Random rnd)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

        protected override void OnClosed(EventArgs e)
        {
            StopTimer();
            base.OnClosed(e);
        }
    }

    public static class MessageBoxCustom
    {
        public static async Task<bool> ShowAsync(Window owner, string title, string message)
        {
            var dialog = new Window
            {
                Title = title,
                Width = 300,
                Height = 150,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = new StackPanel
                {
                    Margin = new Thickness(10),
                    Children =
                    {
                        new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,10) },
                        new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Children =
                            {
                                new Button { Content = "Tak", Width = 60, Margin = new Thickness(5), IsDefault = true },
                                new Button { Content = "Nie", Width = 60, Margin = new Thickness(5), IsCancel = true }
                            }
                        }
                    }
                }
            };

            bool result = false;
            var buttons = ((dialog.Content as StackPanel).Children[1] as StackPanel).Children;
            buttons[0].AddHandler(Button.ClickEvent, (_, _) => { result = true; dialog.Close(); });
            buttons[1].AddHandler(Button.ClickEvent, (_, _) => { dialog.Close(); });

            await dialog.ShowDialog(owner);
            return result;
        }
    }
}