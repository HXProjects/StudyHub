using System;
using System.Threading.Tasks;

namespace StudyHub.Services
{
    public enum TimerState
    {
        Stopped,
        Running,
        Paused
    }

    public class TimerService : IAsyncDisposable
    {
        private System.Threading.Timer? _timer;
        private TimeSpan _elapsedTime = TimeSpan.Zero;
        private TimerState _state = TimerState.Stopped;
        private const int TickInterval = 100; // milliseconds

        // Event fired when timer ticks (every 100ms)
        public event Func<TimeSpan, Task>? OnTimerTick;
        
        // Event fired when timer state changes
        public event Func<TimerState, Task>? OnStateChanged;

        public TimeSpan ElapsedTime => _elapsedTime;
        public TimerState State => _state;

        public async Task Start()
        {
            if (_state == TimerState.Running) return;

            _state = TimerState.Running;
            if (OnStateChanged != null)
                await OnStateChanged(_state);

            _timer = new System.Threading.Timer(
                async _ => await Tick(),
                null,
                TimeSpan.Zero,
                TimeSpan.FromMilliseconds(TickInterval)
            );
        }

        public async Task Pause()
        {
            if (_state != TimerState.Running) return;

            _state = TimerState.Paused;
            _timer?.Dispose();
            _timer = null;

            if (OnStateChanged != null)
                await OnStateChanged(_state);
        }

        public async Task Resume()
        {
            if (_state != TimerState.Paused) return;

            _state = TimerState.Running;
            if (OnStateChanged != null)
                await OnStateChanged(_state);

            _timer = new System.Threading.Timer(
                async _ => await Tick(),
                null,
                TimeSpan.Zero,
                TimeSpan.FromMilliseconds(TickInterval)
            );
        }

        public async Task Stop()
        {
            if (_state == TimerState.Stopped) return;

            _state = TimerState.Stopped;
            _timer?.Dispose();
            _timer = null;

            if (OnStateChanged != null)
                await OnStateChanged(_state);
        }

        public async Task Reset()
        {
            await Stop();
            _elapsedTime = TimeSpan.Zero;

            if (OnTimerTick != null)
                await OnTimerTick(_elapsedTime);
        }

        public void SetElapsedTime(TimeSpan time)
        {
            _elapsedTime = time;
        }

        private async Task Tick()
        {
            _elapsedTime = _elapsedTime.Add(TimeSpan.FromMilliseconds(TickInterval));

            if (OnTimerTick != null)
                await OnTimerTick(_elapsedTime);
        }

        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            if (_timer != null)
            {
                await _timer.DisposeAsync();
                _timer = null;
            }
        }
    }
}
