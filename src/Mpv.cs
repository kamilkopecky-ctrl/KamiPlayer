using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;

namespace KamiPlayer
{
    /// <summary>Volání knihovny libmpv-2.dll (jádro přehrávače mpv).</summary>
    static class MpvNative
    {
        const string Dll = "libmpv-2.dll";
        const CallingConvention C = CallingConvention.Cdecl;

        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr mpv_create();
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_initialize(IntPtr h);
        [DllImport(Dll, CallingConvention = C)] public static extern void mpv_terminate_destroy(IntPtr h);
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_set_option_string(IntPtr h, byte[] name, byte[] value);
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_set_option(IntPtr h, byte[] name, int format, ref long data);
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_set_property_string(IntPtr h, byte[] name, byte[] value);
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr mpv_get_property_string(IntPtr h, byte[] name);
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_get_property(IntPtr h, byte[] name, int format, out double data);
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_command(IntPtr h, IntPtr[] args);
        [DllImport(Dll, CallingConvention = C)] public static extern int mpv_observe_property(IntPtr h, ulong userdata, byte[] name, int format);
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr mpv_wait_event(IntPtr h, double timeout);
        [DllImport(Dll, CallingConvention = C)] public static extern void mpv_free(IntPtr data);
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr mpv_error_string(int error);
    }

    class Track
    {
        public long Id;
        public string Type, Title, Lang, Codec;
        public bool Selected, External;
    }

    /// <summary>Jedna instance přehrávače mpv vykreslující do zadaného okna.</summary>
    class MpvPlayer
    {
        public const int FmtString = 1, FmtFlag = 3, FmtInt64 = 4, FmtDouble = 5;
        const int EvShutdown = 1, EvEndFile = 7, EvFileLoaded = 8, EvClientMessage = 16, EvPropertyChange = 22;

        IntPtr h;
        Thread loop;
        Dispatcher ui;
        volatile bool closed;

        public event Action<string, object> PropertyChanged;
        public event Action<string[]> ClientMessage;
        public event Action FileLoaded;
        /// <summary>Konec souboru: důvod (0 konec, 2 zastaveno, 4 chyba) a text chyby.</summary>
        public event Action<int, string> EndFile;

        public MpvPlayer()
        {
            h = MpvNative.mpv_create();
            if (h == IntPtr.Zero) throw new Exception(L.T("Jádro mpv se nepodařilo spustit.", "The mpv engine could not be started."));
        }

        static byte[] U(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }

        static string FromU(IntPtr p)
        {
            if (p == IntPtr.Zero) return null;
            int n = 0;
            while (Marshal.ReadByte(p, n) != 0) n++;
            byte[] b = new byte[n];
            Marshal.Copy(p, b, 0, n);
            return Encoding.UTF8.GetString(b);
        }

        public static string ErrorText(int code) { return FromU(MpvNative.mpv_error_string(code)); }

        public int SetOption(string name, string value)
        {
            return MpvNative.mpv_set_option_string(h, U(name), U(value));
        }

        public void SetWindow(IntPtr hwnd)
        {
            long wid = hwnd.ToInt64();
            MpvNative.mpv_set_option(h, U("wid"), FmtInt64, ref wid);
        }

        public void Initialize()
        {
            int r = MpvNative.mpv_initialize(h);
            if (r < 0) throw new Exception(L.T("Jádro mpv se nepodařilo spustit: ", "The mpv engine could not be started: ") + ErrorText(r));
        }

        public int Command(params string[] args)
        {
            if (closed) return -1;
            return RawCommand(args);
        }

        int RawCommand(string[] args)
        {
            IntPtr[] arr = new IntPtr[args.Length + 1];
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    byte[] b = U(args[i]);
                    arr[i] = Marshal.AllocHGlobal(b.Length);
                    Marshal.Copy(b, 0, arr[i], b.Length);
                }
                return MpvNative.mpv_command(h, arr);
            }
            finally
            {
                foreach (IntPtr p in arr) if (p != IntPtr.Zero) Marshal.FreeHGlobal(p);
            }
        }

        public int Set(string name, string value)
        {
            if (closed) return -1;
            return MpvNative.mpv_set_property_string(h, U(name), U(value));
        }

        public int Set(string name, double value)
        {
            return Set(name, value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        public string Get(string name)
        {
            if (closed) return null;
            IntPtr p = MpvNative.mpv_get_property_string(h, U(name));
            if (p == IntPtr.Zero) return null;
            string s = FromU(p);
            MpvNative.mpv_free(p);
            return s;
        }

        public double GetDouble(string name, double def)
        {
            if (closed) return def;
            double d;
            return MpvNative.mpv_get_property(h, U(name), FmtDouble, out d) >= 0 ? d : def;
        }

        public bool GetFlag(string name) { return Get(name) == "yes"; }

        public void Observe(string name, int format)
        {
            MpvNative.mpv_observe_property(h, 0, U(name), format);
        }

        public List<Track> Tracks(string type)
        {
            var list = new List<Track>();
            double count = GetDouble("track-list/count", 0);
            for (int i = 0; i < count; i++)
            {
                string p = "track-list/" + i + "/";
                if (Get(p + "type") != type) continue;
                long id;
                long.TryParse(Get(p + "id"), out id);
                list.Add(new Track
                {
                    Id = id, Type = type, Title = Get(p + "title"), Lang = Get(p + "lang"), Codec = Get(p + "codec"),
                    Selected = Get(p + "selected") == "yes", External = Get(p + "external") == "yes"
                });
            }
            return list;
        }

        /// <summary>Spustí vlákno, které čte události jádra a předává je oknu.</summary>
        public void Start(Dispatcher dispatcher)
        {
            ui = dispatcher;
            loop = new Thread(Loop) { IsBackground = true, Name = "mpv-udalosti" };
            loop.Start();
        }

        void Post(Action a) { ui.BeginInvoke(new Action(() => { if (!closed) a(); })); }

        void Loop()
        {
            while (true)
            {
                IntPtr ev = MpvNative.mpv_wait_event(h, -1);
                int id = Marshal.ReadInt32(ev, 0);
                if (id == EvShutdown) break;
                IntPtr data = Marshal.ReadIntPtr(ev, 16);
                if (id == EvPropertyChange && data != IntPtr.Zero)
                {
                    string name = FromU(Marshal.ReadIntPtr(data, 0));
                    int fmt = Marshal.ReadInt32(data, 8);
                    IntPtr vp = Marshal.ReadIntPtr(data, 16);
                    object val = null;
                    if (vp != IntPtr.Zero)
                    {
                        if (fmt == FmtString) val = FromU(Marshal.ReadIntPtr(vp));
                        else if (fmt == FmtFlag) val = Marshal.ReadInt32(vp) != 0;
                        else if (fmt == FmtInt64) val = Marshal.ReadInt64(vp);
                        else if (fmt == FmtDouble) val = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(vp));
                    }
                    var handler = PropertyChanged;
                    if (handler != null) Post(() => handler(name, val));
                }
                else if (id == EvClientMessage && data != IntPtr.Zero)
                {
                    int n = Marshal.ReadInt32(data, 0);
                    IntPtr args = Marshal.ReadIntPtr(data, 8);
                    string[] a = new string[n];
                    for (int i = 0; i < n; i++) a[i] = FromU(Marshal.ReadIntPtr(args, i * IntPtr.Size));
                    var handler = ClientMessage;
                    if (handler != null) Post(() => handler(a));
                }
                else if (id == EvFileLoaded)
                {
                    var handler = FileLoaded;
                    if (handler != null) Post(() => handler());
                }
                else if (id == EvEndFile && data != IntPtr.Zero)
                {
                    int reason = Marshal.ReadInt32(data, 0);
                    int err = Marshal.ReadInt32(data, 4);
                    string text = reason == 4 ? ErrorText(err) : null;
                    var handler = EndFile;
                    if (handler != null) Post(() => handler(reason, text));
                }
            }
            MpvNative.mpv_terminate_destroy(h);
        }

        /// <summary>Ukončí jádro a počká, až skončí (volat při zavírání okna).</summary>
        public void Shutdown()
        {
            if (closed) return;
            closed = true;
            RawCommand(new[] { "quit" });
            if (loop != null) loop.Join(4000);
        }
    }
}
