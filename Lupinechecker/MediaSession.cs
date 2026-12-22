using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Lupinechecker
{
    public sealed class MediaSession
    {
        private const int TimeoutMilliseconds = 3000;
        private const int MaxCoverBytes = 8 * 1024 * 1024;
        private const string ManagerClass = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";

        private static readonly Guid ManagerStatics = new Guid("2050c4ee-11a0-57de-aed7-c97c70338245");
        private static readonly Guid AsyncInfo = new Guid("00000036-0000-0000-c000-000000000046");
        private static readonly Guid RandomAccessStream = new Guid("905a0fe1-bc53-11df-8c49-001e4fc686da");
        private static readonly Guid ClassicStream = new Guid("0000000c-0000-0000-c000-000000000046");

        private MediaSession(string artist, string title, byte[]? cover)
        {
            Artist = artist;
            Title = title;
            Cover = cover;
        }

        public string Artist { get; }
        public string Title { get; }

        public byte[]? Cover { get; }

        public static MediaSession? Read(string appName, MediaSession? known = null)
        {
            RoInitialize(1);
            Check(WindowsCreateString(ManagerClass, ManagerClass.Length, out IntPtr className));
            Guid id = ManagerStatics;
            int result = RoGetActivationFactory(className, ref id, out IntPtr factory);
            WindowsDeleteString(className);
            Check(result);

            using (var statics = new ComObject(factory))
            using (ComObject manager = statics.GetAsync(6))
            using (ComObject sessions = manager.Get(7))
            {
                for (uint i = 0; i < sessions.GetNumber(7); i++)
                {
                    using (ComObject session = sessions.GetAt(6, i))
                    {
                        if (session.GetString(6).IndexOf(appName, StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        using (ComObject properties = session.GetAsync(7))
                        {
                            string artist = properties.GetString(9), title = properties.GetString(6);
                            bool same = known != null && known.Artist == artist && known.Title == title;
                            return same ? known : new MediaSession(artist, title, ReadCover(properties));
                        }
                    }
                }
            }

            return null;
        }

        private static byte[]? ReadCover(ComObject properties)
        {
            using (ComObject thumbnail = properties.Get(15))
            {
                if (thumbnail.IsNull)
                    return null;

                using (ComObject opened = thumbnail.GetAsync(6))
                using (ComObject random = opened.As(RandomAccessStream))
                {
                    long size = random.GetSize(6);
                    if (size <= 0 || size > MaxCoverBytes)
                        return null;

                    Guid id = ClassicStream;
                    Check(CreateStreamOverRandomAccessStream(random.Pointer, ref id, out IntPtr pointer));
                    using (var stream = new ComObject(pointer))
                        return stream.ReadBytes(3, (int)size);
                }
            }
        }

        private static void Check(int result)
        {
            if (result < 0)
                throw new COMException("Windows media controls failed.", result);
        }

        [DllImport("combase.dll")]
        private static extern int RoInitialize(int type);

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        private static extern int WindowsCreateString(string text, int length, out IntPtr result);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(IntPtr text);

        [DllImport("combase.dll")]
        private static extern IntPtr WindowsGetStringRawBuffer(IntPtr text, out int length);

        [DllImport("combase.dll")]
        private static extern int RoGetActivationFactory(IntPtr className, ref Guid id, out IntPtr factory);

        [DllImport("shcore.dll")]
        private static extern int CreateStreamOverRandomAccessStream(IntPtr stream, ref Guid id, out IntPtr result);

        private sealed class ComObject : IDisposable
        {
            public ComObject(IntPtr pointer) => Pointer = pointer;

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate int QueryInterface(IntPtr self, ref Guid id, out IntPtr result);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate uint ReleaseMethod(IntPtr self);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate int PointerGetter(IntPtr self, out IntPtr result);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate int NumberGetter(IntPtr self, out uint result);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate int SizeGetter(IntPtr self, out long result);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate int ItemGetter(IntPtr self, uint index, out IntPtr result);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            private delegate int StreamRead(IntPtr self, IntPtr buffer, uint count, out uint read);

            public IntPtr Pointer { get; private set; }
            public bool IsNull => Pointer == IntPtr.Zero;

            public ComObject Get(int slot)
            {
                Check(Method<PointerGetter>(slot)(Pointer, out IntPtr result));
                return new ComObject(result);
            }

            public ComObject GetAt(int slot, uint index)
            {
                Check(Method<ItemGetter>(slot)(Pointer, index, out IntPtr result));
                return new ComObject(result);
            }

            public uint GetNumber(int slot)
            {
                Check(Method<NumberGetter>(slot)(Pointer, out uint result));
                return result;
            }

            public long GetSize(int slot)
            {
                Check(Method<SizeGetter>(slot)(Pointer, out long result));
                return result;
            }

            public string GetString(int slot)
            {
                Check(Method<PointerGetter>(slot)(Pointer, out IntPtr text));
                IntPtr characters = WindowsGetStringRawBuffer(text, out int length);
                string result = length == 0 ? "" : Marshal.PtrToStringUni(characters, length);
                WindowsDeleteString(text);
                return result;
            }

            public ComObject As(Guid id)
            {
                Check(Method<QueryInterface>(0)(Pointer, ref id, out IntPtr result));
                return new ComObject(result);
            }

            public ComObject GetAsync(int slot)
            {
                using (ComObject operation = Get(slot))
                using (ComObject info = operation.As(AsyncInfo))
                {
                    const uint started = 0, completed = 1;
                    uint status = started;
                    for (int waited = 0; waited < TimeoutMilliseconds && (status = info.GetNumber(7)) == started; waited += 5)
                        Thread.Sleep(5);
                    if (status != completed)
                        throw new TimeoutException("Windows media controls did not answer.");
                    return operation.Get(8);
                }
            }

            public byte[] ReadBytes(int slot, int count)
            {
                var result = new byte[count];
                IntPtr buffer = Marshal.AllocHGlobal(count);
                try
                {
                    var read = Method<StreamRead>(slot);
                    int total = 0;
                    while (total < count)
                    {
                        Check(read(Pointer, buffer, (uint)(count - total), out uint received));
                        if (received == 0)
                            break;
                        Marshal.Copy(buffer, result, total, (int)received);
                        total += (int)received;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }

                return result;
            }

            public void Dispose()
            {
                if (IsNull)
                    return;

                Method<ReleaseMethod>(2)(Pointer);
                Pointer = IntPtr.Zero;
            }

            private T Method<T>(int slot) where T : Delegate
            {
                if (IsNull)
                    throw new InvalidOperationException("Windows media controls returned nothing.");
                IntPtr table = Marshal.ReadIntPtr(Pointer);
                return Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(table, slot * IntPtr.Size));
            }
        }
    }
}
