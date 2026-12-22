using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Lupinechecker
{
    public enum SpotifyState
    {
        NotRunning,
        Paused,
        Playing
    }

    public sealed class Spotify
    {
        private const string WindowClassPrefix = "Chrome_WidgetWin_";
        private const uint AppCommandMessage = 0x0319;
        private const float PollSeconds = 0.5f;

        private const int CoverRereads = 4;

        private readonly string _executable;
        private readonly string _appName;
        private float _nextPoll;
        private volatile Snapshot _latest = new Snapshot(IntPtr.Zero, "");
        private volatile bool _polling;
        private volatile MediaSession? _session;
        private volatile string? _coverProblem;
        private int _coverRereads;

        public Spotify(string executable = "Spotify.exe", string appName = "Spotify")
        {
            _executable = executable;
            _appName = appName;
        }

        public enum Command
        {
            Next = 11,
            Previous = 12,
            PlayPause = 14
        }

        public SpotifyState State
        {
            get
            {
                Snapshot latest = _latest;
                return latest.Window == IntPtr.Zero ? SpotifyState.NotRunning
                    : IsPaused(latest.Title) ? SpotifyState.Paused
                    : SpotifyState.Playing;
            }
        }

        public string Artist { get; private set; } = "";
        public string Song { get; private set; } = "";

        public byte[]? Cover => _session?.Cover;

        public string? CoverProblem => _coverProblem;

        public void Poll(float time)
        {
            Snapshot latest = _latest;
            MediaSession? session = _session;
            if (session != null && session.Title.Length > 0)
                (Artist, Song) = (session.Artist, session.Title);
            else if (latest.Window != IntPtr.Zero && !IsPaused(latest.Title))
                (Artist, Song) = ParseTitle(latest.Title);

            if (_polling || time < _nextPoll)
                return;

            _nextPoll = time + PollSeconds;
            _polling = true;
            Task.Run(() =>
            {
                try
                {
                    Snapshot found = Find(_executable);
                    _session = found.Window == IntPtr.Zero ? null : ReadSession();
                    _latest = found;
                }
                finally
                {
                    _polling = false;
                }
            });
        }

        private MediaSession? ReadSession()
        {
            if (_coverProblem != null)
                return null;

            try
            {
                MediaSession? old = _session;
                MediaSession? current = MediaSession.Read(_appName, _coverRereads > 0 ? null : old);
                if (old == null || current == null || old.Title != current.Title || old.Artist != current.Artist)
                    _coverRereads = CoverRereads;
                else if (_coverRereads > 0)
                    _coverRereads--;
                return current;
            }
            catch (TimeoutException)
            {
                return null;
            }
            catch (Exception e)
            {
                _coverProblem = e.Message;
                return null;
            }
        }

        public void Send(Command command)
        {
            Snapshot target = _latest;
            if (target.Window != IntPtr.Zero)
                PostMessage(target.Window, AppCommandMessage, target.Window, (IntPtr)((int)command << 16));
            _nextPoll = 0f;
        }

        public static bool IsPaused(string title) =>
            title.StartsWith("Spotify", StringComparison.Ordinal) && !title.Contains(" - ");

        public static (string Artist, string Song) ParseTitle(string title)
        {
            int separator = title.IndexOf(" - ", StringComparison.Ordinal);
            return separator < 0 ? ("", title) : (title.Substring(0, separator), title.Substring(separator + 3));
        }

        public static Snapshot Find(string executable)
        {
            var idle = new Snapshot(IntPtr.Zero, "");
            IntPtr window = IntPtr.Zero;
            while ((window = FindWindowEx(IntPtr.Zero, window, null, null)) != IntPtr.Zero)
            {
                var text = new StringBuilder(512);
                GetClassName(window, text, text.Capacity);
                if (!text.ToString().StartsWith(WindowClassPrefix, StringComparison.Ordinal))
                    continue;

                text.Clear();
                GetWindowText(window, text, text.Capacity);
                string title = text.ToString();
                if (title.Length == 0 || !BelongsTo(window, executable))
                    continue;

                if (!IsPaused(title))
                    return new Snapshot(window, title);
                idle = new Snapshot(window, title);
            }

            return idle;
        }

        private static bool BelongsTo(IntPtr window, string executable)
        {
            GetWindowThreadProcessId(window, out uint processId);
            IntPtr process = OpenProcess(0x1000, false, processId);
            if (process == IntPtr.Zero)
                return false;

            try
            {
                var path = new StringBuilder(1024);
                int length = path.Capacity;
                return QueryFullProcessImageName(process, 0, path, ref length) &&
                       string.Equals(Path.GetFileName(path.ToString()), executable, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                CloseHandle(process);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? className, string? title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder text, int capacity);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(uint access, bool inherit, uint processId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int length);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        public sealed class Snapshot
        {
            public Snapshot(IntPtr window, string title)
            {
                Window = window;
                Title = title;
            }

            public IntPtr Window { get; }
            public string Title { get; }
        }
    }
}
