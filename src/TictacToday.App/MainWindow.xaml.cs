using Microsoft.UI.Dispatching;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Windowing;
using TictacToday.Core;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;
using WinRT.Interop;

namespace TictacToday.App;

public sealed partial class MainWindow : Window
{
    private readonly ComputerMovePolicy _computerMovePolicy = new();
    private readonly DispatcherQueueTimer _typingTimer;
    private readonly Button[] _cellButtons;
    private readonly Queue<string> _speechQueue = new();
    private GameState _game = TicTacToeGame.NewGame();
    private SpeechSynthesizer? _speechSynthesizer;
    private MediaPlayer? _mediaPlayer;
    private SpeechSynthesisStream? _activeSpeechStream;
    private string _pendingCommentary = string.Empty;
    private int _visibleCharacterCount;
    private int _gameGeneration;
    private bool _speechQueueRunning;
    private bool _isClosing;

    public MainWindow()
    {
        InitializeComponent();
        Title = "Tic Tac Today";
        SetInitialWindowSize();

        _cellButtons = BoardGrid.Children.OfType<Button>()
            .OrderBy(button => Grid.GetRow(button) * 3 + Grid.GetColumn(button))
            .ToArray();
        _typingTimer = DispatcherQueue.CreateTimer();
        _typingTimer.Interval = TimeSpan.FromMilliseconds(16);
        _typingTimer.Tick += TypingTimer_Tick;

        InitializeSpeech();
        SpeechToggle.Checked += SpeechToggle_Toggled;
        SpeechToggle.Unchecked += SpeechToggle_Toggled;
        RenderBoard();
        ShowCommentary("Ready when you are. Pick any square to start.");
        Closed += MainWindow_Closed;
    }

    private void SetInitialWindowSize()
    {
        var windowHandle = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(windowHandle);
        AppWindow.GetFromWindowId(windowId).Resize(new SizeInt32(1120, 780));
    }

    private void InitializeSpeech()
    {
        try
        {
            var voices = SpeechSynthesizer.AllVoices;
            if (voices.Count == 0 || SpeechSynthesizer.DefaultVoice is null)
            {
                SpeechStatusText.Text = "No Windows speech voice is installed. Written commentary and gameplay are still available.";
                return;
            }

            _speechSynthesizer = new SpeechSynthesizer
            {
                Voice = SpeechSynthesizer.DefaultVoice
            };
            _mediaPlayer = new MediaPlayer();
            SpeechToggle.IsEnabled = true;
            SpeechToggle.IsChecked = true;
            SpeechStatusText.Text = $"Ready to speak with {SpeechSynthesizer.DefaultVoice.DisplayName}.";
        }
        catch (Exception exception)
        {
            SpeechStatusText.Text = $"Windows speech could not initialize: {exception.Message} Written commentary and gameplay are still available.";
        }
    }

    private async void CellButton_Click(object sender, RoutedEventArgs args)
    {
        if (sender is not Button button ||
            _game.CurrentPlayer != Player.Human ||
            _game.Outcome != GameOutcome.InProgress)
        {
            return;
        }

        var cellIndex = Grid.GetRow(button) * 3 + Grid.GetColumn(button);
        _game = TicTacToeGame.Play(_game, cellIndex, Player.Human);
        var gameGeneration = _gameGeneration;
        RenderBoard();
        ShowCommentary(CommentaryComposer.ForMove(_game, cellIndex, Player.Human));

        if (_game.Outcome != GameOutcome.InProgress)
        {
            return;
        }

        TurnStatusText.Text = "The computer is thinking...";
        var commentaryDuration = _pendingCommentary.Length * _typingTimer.Interval.TotalMilliseconds + 150;
        await Task.Delay(TimeSpan.FromMilliseconds(commentaryDuration));
        if (gameGeneration != _gameGeneration ||
            _game.Outcome != GameOutcome.InProgress ||
            _game.CurrentPlayer != Player.Computer)
        {
            return;
        }

        var decision = _computerMovePolicy.ChooseMove(_game);
        _game = TicTacToeGame.Play(_game, decision.CellIndex, Player.Computer);
        RenderBoard();
        ShowCommentary(CommentaryComposer.ForMove(
            _game,
            decision.CellIndex,
            Player.Computer,
            decision.AttemptedIntentionalBlunder));
    }

    private void NewGameButton_Click(object sender, RoutedEventArgs args)
    {
        _gameGeneration++;
        _game = TicTacToeGame.NewGame();
        RenderBoard();
        ShowCommentary("New board, same friendly rivalry. Your move!");
    }

    private void SpeechToggle_Toggled(object sender, RoutedEventArgs args)
    {
        if (SpeechToggle.IsChecked != true)
        {
            _mediaPlayer?.Pause();
            return;
        }

        if (_mediaPlayer?.PlaybackSession.PlaybackState == MediaPlaybackState.Paused)
        {
            _mediaPlayer.Play();
        }
        else if (_speechQueue.Count > 0)
        {
            _ = ProcessSpeechQueueAsync();
        }
    }

    private void RenderBoard()
    {
        for (var index = 0; index < _cellButtons.Length; index++)
        {
            var mark = _game.Cells[index];
            _cellButtons[index].Content = mark switch
            {
                Mark.X => "X",
                Mark.O => "O",
                _ => string.Empty
            };
            AutomationProperties.SetName(
                _cellButtons[index],
                mark == Mark.Empty ? $"Square {index + 1}, empty" : $"Square {index + 1}, {mark}");
            _cellButtons[index].IsEnabled =
                mark == Mark.Empty &&
                _game.Outcome == GameOutcome.InProgress &&
                _game.CurrentPlayer == Player.Human;
        }

        TurnStatusText.Text = _game.Outcome switch
        {
            GameOutcome.HumanWon => "You win! Great game.",
            GameOutcome.ComputerWon => "The computer wins this round.",
            GameOutcome.Draw => "It's a draw. Nicely matched.",
            _ when _game.CurrentPlayer == Player.Human => "Your turn - you're X.",
            _ => "The computer is thinking..."
        };
    }

    private void ShowCommentary(string commentary)
    {
        _typingTimer.Stop();
        _pendingCommentary = commentary;
        _visibleCharacterCount = 0;
        CommentaryText.Text = string.Empty;
        _typingTimer.Start();
    }

    private async void TypingTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        if (_visibleCharacterCount < _pendingCommentary.Length)
        {
            _visibleCharacterCount++;
            CommentaryText.Text = _pendingCommentary[.._visibleCharacterCount];
            return;
        }

        _typingTimer.Stop();
        if (SpeechToggle.IsChecked == true)
        {
            _speechQueue.Enqueue(_pendingCommentary);
            await ProcessSpeechQueueAsync();
        }
    }

    private async Task ProcessSpeechQueueAsync()
    {
        if (_speechQueueRunning ||
            _isClosing ||
            _speechSynthesizer is null ||
            _mediaPlayer is null)
        {
            return;
        }

        _speechQueueRunning = true;
        try
        {
            while (_speechQueue.Count > 0 && !_isClosing && SpeechToggle.IsChecked == true)
            {
                var commentary = _speechQueue.Dequeue();
                var stream = await _speechSynthesizer.SynthesizeTextToStreamAsync(commentary);
                if (_isClosing || SpeechToggle.IsChecked != true)
                {
                    stream.Dispose();
                    if (!_isClosing)
                    {
                        _speechQueue.Enqueue(commentary);
                    }

                    break;
                }

                _activeSpeechStream = stream;
                _mediaPlayer.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
                var playbackFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                TypedEventHandler<MediaPlayer, object> mediaEnded = (_, _) => playbackFinished.TrySetResult();
                TypedEventHandler<MediaPlayer, MediaPlayerFailedEventArgs> mediaFailed =
                    (_, args) => playbackFinished.TrySetException(
                        new InvalidOperationException(args.ErrorMessage));
                _mediaPlayer.MediaEnded += mediaEnded;
                _mediaPlayer.MediaFailed += mediaFailed;

                try
                {
                    _mediaPlayer.Play();
                    await playbackFinished.Task;
                }
                finally
                {
                    _mediaPlayer.MediaEnded -= mediaEnded;
                    _mediaPlayer.MediaFailed -= mediaFailed;
                    _mediaPlayer.Source = null;
                    _activeSpeechStream.Dispose();
                    _activeSpeechStream = null;
                }
            }
        }
        catch (Exception exception)
        {
            _speechQueue.Clear();
            if (!_isClosing)
            {
                SpeechToggle.IsChecked = false;
                SpeechToggle.IsEnabled = false;
                SpeechStatusText.Text = $"Windows speech stopped: {exception.Message} Written commentary and gameplay are still available.";
            }
        }
        finally
        {
            _speechQueueRunning = false;
            if (!_isClosing && SpeechToggle.IsChecked == true && _speechQueue.Count > 0)
            {
                _ = ProcessSpeechQueueAsync();
            }
        }
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        _isClosing = true;
        _speechQueue.Clear();
        _typingTimer.Stop();
        _mediaPlayer?.Pause();
        _mediaPlayer?.Dispose();
        _activeSpeechStream?.Dispose();
        _speechSynthesizer?.Dispose();
    }
}
