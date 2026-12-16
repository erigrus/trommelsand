global using System;
global using System.IO;
global using System.Linq;
global using System.Runtime.InteropServices;
global using static System.MathF;
global using V = System.Numerics.Vector3;
global using Q = System.Numerics.Vector4;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
unsafe partial class Film
{
    [DllImport("user32")] static extern nint GetDC(nint win);
    [DllImport("gdi32")] static extern int ChoosePixelFormat(nint dc, byte* desc);
    [DllImport("gdi32")] static extern int SetPixelFormat(nint dc, int fmt, byte* desc);
    [DllImport("opengl32")] static extern nint wglCreateContext(nint dc);
    [DllImport("opengl32")] static extern int wglMakeCurrent(nint dc, nint ctx);
    [DllImport("opengl32")] static extern nint wglGetProcAddress(string name);
    static nint lib = NativeLibrary.Load("opengl32.dll");
    static nint Proc(string n) { var p = wglGetProcAddress(n); return p == 0 ? NativeLibrary.GetExport(lib, n) : p; }
    static delegate* unmanaged[Stdcall]<int, nint> GetString;
    static delegate* unmanaged[Stdcall]<int> CreateProgram;
    static delegate* unmanaged[Stdcall]<int, int> CreateShader;
    static delegate* unmanaged[Stdcall]<int, int, nint, nint, void> ShaderSource;
    static delegate* unmanaged[Stdcall]<int, void> CompileShader;
    static delegate* unmanaged[Stdcall]<int, int, void> AttachShader;
    static delegate* unmanaged[Stdcall]<int, int, nint, void> GetShaderiv;
    static delegate* unmanaged[Stdcall]<int, int, nint, nint, void> GetShaderInfoLog;
    static delegate* unmanaged[Stdcall]<int, void> LinkProgram;
    static delegate* unmanaged[Stdcall]<int, int, nint, void> GetProgramiv;
    static delegate* unmanaged[Stdcall]<int, int, nint, nint, void> GetProgramInfoLog;
    static delegate* unmanaged[Stdcall]<int, void> UseProgram;
    static delegate* unmanaged[Stdcall]<int, nint, int> GetUniformLocation;
    static delegate* unmanaged[Stdcall]<int, int, nint, void> Uniform4fv;
    static delegate* unmanaged[Stdcall]<int, int, void> Uniform1i;
    static delegate* unmanaged[Stdcall]<int, nint, void> GenTextures;
    static delegate* unmanaged[Stdcall]<int, void> ActiveTexture;
    static delegate* unmanaged[Stdcall]<int, int, void> BindTexture;
    static delegate* unmanaged[Stdcall]<int, int, int, void> TexParameteri;
    static delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, nint, void> TexImage2D;
    static delegate* unmanaged[Stdcall]<int, void> GenerateMipmap;
    static delegate* unmanaged[Stdcall]<int, nint, void> GenFramebuffers;
    static delegate* unmanaged[Stdcall]<int, int, void> BindFramebuffer;
    static delegate* unmanaged[Stdcall]<int, int, int, int, int, void> FramebufferTexture2D;
    static delegate* unmanaged[Stdcall]<int, int> CheckFramebufferStatus;
    static delegate* unmanaged[Stdcall]<int, void> ReadBuffer;
    static delegate* unmanaged[Stdcall]<int, void> DrawBuffer;
    static delegate* unmanaged[Stdcall]<int, int, int, int, void> Viewport;
    static delegate* unmanaged[Stdcall]<int, void> Clear;
    static delegate* unmanaged[Stdcall]<int, void> Enable;
    static delegate* unmanaged[Stdcall]<int, void> Disable;
    static delegate* unmanaged[Stdcall]<int, void> DepthMask;
    static delegate* unmanaged[Stdcall]<int, int, void> BlendFunc;
    static delegate* unmanaged[Stdcall]<int, int, int, int, int, int, nint, void> ReadPixels;
    static delegate* unmanaged[Stdcall]<int, nint, void> GenBuffers;
    static delegate* unmanaged[Stdcall]<int, int, void> BindBuffer;
    static delegate* unmanaged[Stdcall]<int, nint, nint, int, void> BufferData;
    static delegate* unmanaged[Stdcall]<int, int, int, int, int, nint, void> VertexAttribPointer;
    static delegate* unmanaged[Stdcall]<int, void> EnableVertexAttribArray;
    static delegate* unmanaged[Stdcall]<int, void> DisableVertexAttribArray;
    static delegate* unmanaged[Stdcall]<int, int, int, void> DrawArrays;
    static delegate* unmanaged[Stdcall]<int, int, int, nint, void> DrawElements;

    static NativeWindow win = new();
    static void Init()
    {
        win.CreateHandle(new CreateParams() { Width = 32, Height = 32 });
        var dc = GetDC(win.Handle);
        byte* desc = stackalloc byte[40]; desc[0] = 40; desc[2] = 1; desc[4] = 36; desc[9] = 32; desc[23] = 24;
        if (SetPixelFormat(dc, ChoosePixelFormat(dc, desc), desc) == 0 || wglMakeCurrent(dc, wglCreateContext(dc)) == 0) throw new Exception("WGL");
        GetString = (delegate* unmanaged[Stdcall]<int, nint>)Proc("glGetString");
        CreateProgram = (delegate* unmanaged[Stdcall]<int>)Proc("glCreateProgram");
        CreateShader = (delegate* unmanaged[Stdcall]<int, int>)Proc("glCreateShader");
        ShaderSource = (delegate* unmanaged[Stdcall]<int, int, nint, nint, void>)Proc("glShaderSource");
        CompileShader = (delegate* unmanaged[Stdcall]<int, void>)Proc("glCompileShader");
        AttachShader = (delegate* unmanaged[Stdcall]<int, int, void>)Proc("glAttachShader");
        GetShaderiv = (delegate* unmanaged[Stdcall]<int, int, nint, void>)Proc("glGetShaderiv");
        GetShaderInfoLog = (delegate* unmanaged[Stdcall]<int, int, nint, nint, void>)Proc("glGetShaderInfoLog");
        LinkProgram = (delegate* unmanaged[Stdcall]<int, void>)Proc("glLinkProgram");
        GetProgramiv = (delegate* unmanaged[Stdcall]<int, int, nint, void>)Proc("glGetProgramiv");
        GetProgramInfoLog = (delegate* unmanaged[Stdcall]<int, int, nint, nint, void>)Proc("glGetProgramInfoLog");
        UseProgram = (delegate* unmanaged[Stdcall]<int, void>)Proc("glUseProgram");
        GetUniformLocation = (delegate* unmanaged[Stdcall]<int, nint, int>)Proc("glGetUniformLocation");
        Uniform4fv = (delegate* unmanaged[Stdcall]<int, int, nint, void>)Proc("glUniform4fv");
        Uniform1i = (delegate* unmanaged[Stdcall]<int, int, void>)Proc("glUniform1i");
        GenTextures = (delegate* unmanaged[Stdcall]<int, nint, void>)Proc("glGenTextures");
        ActiveTexture = (delegate* unmanaged[Stdcall]<int, void>)Proc("glActiveTexture");
        BindTexture = (delegate* unmanaged[Stdcall]<int, int, void>)Proc("glBindTexture");
        TexParameteri = (delegate* unmanaged[Stdcall]<int, int, int, void>)Proc("glTexParameteri");
        TexImage2D = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, nint, void>)Proc("glTexImage2D");
        GenerateMipmap = (delegate* unmanaged[Stdcall]<int, void>)Proc("glGenerateMipmap");
        GenFramebuffers = (delegate* unmanaged[Stdcall]<int, nint, void>)Proc("glGenFramebuffers");
        BindFramebuffer = (delegate* unmanaged[Stdcall]<int, int, void>)Proc("glBindFramebuffer");
        FramebufferTexture2D = (delegate* unmanaged[Stdcall]<int, int, int, int, int, void>)Proc("glFramebufferTexture2D");
        CheckFramebufferStatus = (delegate* unmanaged[Stdcall]<int, int>)Proc("glCheckFramebufferStatus");
        ReadBuffer = (delegate* unmanaged[Stdcall]<int, void>)Proc("glReadBuffer");
        DrawBuffer = (delegate* unmanaged[Stdcall]<int, void>)Proc("glDrawBuffer");
        Viewport = (delegate* unmanaged[Stdcall]<int, int, int, int, void>)Proc("glViewport");
        Clear = (delegate* unmanaged[Stdcall]<int, void>)Proc("glClear");
        Enable = (delegate* unmanaged[Stdcall]<int, void>)Proc("glEnable");
        Disable = (delegate* unmanaged[Stdcall]<int, void>)Proc("glDisable");
        DepthMask = (delegate* unmanaged[Stdcall]<int, void>)Proc("glDepthMask");
        BlendFunc = (delegate* unmanaged[Stdcall]<int, int, void>)Proc("glBlendFunc");
        ReadPixels = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, nint, void>)Proc("glReadPixels");
        GenBuffers = (delegate* unmanaged[Stdcall]<int, nint, void>)Proc("glGenBuffers");
        BindBuffer = (delegate* unmanaged[Stdcall]<int, int, void>)Proc("glBindBuffer");
        BufferData = (delegate* unmanaged[Stdcall]<int, nint, nint, int, void>)Proc("glBufferData");
        VertexAttribPointer = (delegate* unmanaged[Stdcall]<int, int, int, int, int, nint, void>)Proc("glVertexAttribPointer");
        EnableVertexAttribArray = (delegate* unmanaged[Stdcall]<int, void>)Proc("glEnableVertexAttribArray");
        DisableVertexAttribArray = (delegate* unmanaged[Stdcall]<int, void>)Proc("glDisableVertexAttribArray");
        DrawArrays = (delegate* unmanaged[Stdcall]<int, int, int, void>)Proc("glDrawArrays");
        DrawElements = (delegate* unmanaged[Stdcall]<int, int, int, nint, void>)Proc("glDrawElements");

        Console.WriteLine(Marshal.PtrToStringAnsi(GetString(7937)));
    }
    static int Program(string vert, string frag)
    {
        int pr = CreateProgram(), ok; byte* err = stackalloc byte[8192];
        void Shader(string source, int type)
        {
            int sh = CreateShader(type);
            nint p = Marshal.StringToHGlobalAnsi("#version 450 core\n" + File.ReadAllText("shaders/world.glsl") + "\n" + source);
            ShaderSource(sh, 1, (nint)(&p), 0); Marshal.FreeHGlobal(p); CompileShader(sh);
            int good; GetShaderiv(sh, 35713, (nint)(&good));
            if (good == 0) { GetShaderInfoLog(sh, 8192, 0, (nint)err); throw new Exception(Marshal.PtrToStringAnsi((nint)err)); }
            AttachShader(pr, sh);
        }
        Shader(File.ReadAllText("shaders/" + vert + ".vert"), 35633);
        string prefix = frag == "post" ? File.ReadAllText("shaders/optics.glsl") + "\n" : "";
        Shader(frag == "depth" ? "void main(){}" : prefix + File.ReadAllText("shaders/" + frag + ".frag"), 35632);
        LinkProgram(pr); GetProgramiv(pr, 35714, (nint)(&ok));
        if (ok == 0) { GetProgramInfoLog(pr, 8192, 0, (nint)err); throw new Exception(Marshal.PtrToStringAnsi((nint)err)); }
        return pr;
    }
    const int tex = 3553, fb = 36160, depth = 33190, color = 36064, dep = 36096, ab = 34962, eb = 34963;
    static int W, H, S = 2048;
    static int Texture(int slot, int w, int h, int fmt, nint data = 0)
    {
        int id; GenTextures(1, (nint)(&id)); ActiveTexture(33984 + slot); BindTexture(tex, id);
        TexImage2D(tex, 0, fmt, w, h, 0, fmt == depth ? 6402 : 32993, 5121, data);
        TexParameteri(tex, 10241, slot == 0 ? 9987 : 9729); TexParameteri(tex, 10240, 9729);
        TexParameteri(tex, 10242, 33071); TexParameteri(tex, 10243, 33071);
        if (slot == 1 || slot == 5) TexParameteri(tex, 34892, 34894);
        return id;
    }
    static int Framebuffer(int col, int z)
    {
        int f; GenFramebuffers(1, (nint)(&f)); BindFramebuffer(fb, f);
        if (col > 0) FramebufferTexture2D(fb, color, tex, col, 0); else { DrawBuffer(0); ReadBuffer(0); }
        if (z > 0) FramebufferTexture2D(fb, dep, tex, z, 0);
        if (CheckFramebufferStatus(fb) != 36053) throw new Exception("FBO"); return f;
    }
    static void Titles()
    {
        using var bmp = new Bitmap(3840, 720);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Black); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        void Word(string s, float y, float size, float spacing, string family)
        {
            using var font = new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel);
            using var format = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < s.Length; i++) g.DrawString(s[i].ToString(), font, Brushes.White, 1920 + (i - (s.Length - 1) * .5f) * spacing, y, format);
        }
        Word("FUZZAN", 111, 62, 107, "Segoe UI Semibold"); Word("TROMMELSAND", 314, 192, 226, "Segoe UI Light");
        g.FillRectangle(Brushes.White, 1350, 114, 163, 3); g.FillRectangle(Brushes.White, 2327, 114, 163, 3);
        Word("FUZZAN · TROMMELSAND", 580, 76, 108, "Segoe UI Semilight");
        var bits = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        Texture(2, 3840, 720, 32856, bits.Scan0); bmp.UnlockBits(bits);
    }
    static Q[] u = new Q[78];
    static void Use(int program) { UseProgram(program); fixed (Q* q = u) Uniform4fv(0, u.Length, (nint)q); }
    static int grid = 928, count;
    static void Main(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("still" or "preview" or "render") ||
            (args[0] == "preview" && args.Length != 3) || (args[0] == "still" && args.Length < 2) ||
            (args[0] == "render" && args.Length != 1))
        {
            Console.Error.WriteLine("Usage: dotnet run -c Release -- preview START_SECONDS DURATION_SECONDS | still SECONDS [...] | render");
            Environment.ExitCode = 2;
            return;
        }
        if (!File.Exists("out/edit.json") || !File.Exists("out/bands.bin"))
        {
            Console.Error.WriteLine("Run node scripts/analyse.cjs in video-opengl first.");
            Environment.ExitCode = 2;
            return;
        }
        ReadMusic();
        bool still = args[0] == "still", preview = args[0] == "preview";
        int Frame(string seconds)
        {
            if (!float.TryParse(seconds, out float value) || !float.IsFinite(value) || value < 0 || value > music.frames / 25f)
                throw new ArgumentException("Time outside the song: " + seconds);
            return (int)Round(value * 25);
        }
        int start = preview ? Frame(args[1]) : 0;
        int length = preview ? Math.Min(Frame(args[2]), music.frames - start) : music.frames;
        var frames = still ? args.Skip(1).Select(Frame).ToArray() : Enumerable.Range(start, length).ToArray();
        if (frames.Length == 0 || frames.Any(n => n >= music.frames))
            throw new ArgumentException("Choose at least one frame inside the song.");
        W = preview ? 960 : still ? 1280 : 1920;
        H = W * 9 / 16;
        Init();
        if (W < 1000) { S = 1024; grid = 384; }
        // Resolve a 2x2 subpixel grid per shutter sample in the post pass.
        int scene = Framebuffer(Texture(0, 2 * W, 2 * H, 34842), Texture(3, 2 * W, 2 * H, depth));
        int farShadow = Framebuffer(0, Texture(5, S, S, depth));
        int clouds = Framebuffer(Texture(6, W / 2, H / 2, 34842), 0);
        int shadow = Framebuffer(0, Texture(1, S, S, depth)), output = Framebuffer(Texture(4, W, H, 32856), 0);
        Titles(); ActiveTexture(33984);
        int land = Program("land", "lit"), obj = Program("obj", "lit"), sky = Program("screen", "sky"), post = Program("screen", "post"), particles = Program("dust", "dust"), occlude = Program("obj", "depth"), hill = Program("land", "depth");
        int lettering = Program("lettering", "dust");
        int stormVolume = Program("screen", "storm"), blowingSand = Program("streak", "streak");
        int vbo, ibo; GenBuffers(1, (nint)(&vbo)); GenBuffers(1, (nint)(&ibo)); BindBuffer(ab, vbo); BindBuffer(eb, ibo);
        var indices = new int[grid * grid * 6];
        for (int j = 0, k = 0; j < grid; j++) for (int i = 0; i < grid; i++) { int a = j * (grid + 1) + i, b = a + grid + 1; indices[k++] = a; indices[k++] = b; indices[k++] = a + 1; indices[k++] = a + 1; indices[k++] = b; indices[k++] = b + 1; }
        fixed (int* p = indices) BufferData(eb, indices.Length * 4, (nint)p, 35044);
        VertexAttribPointer(0, 4, 5126, 0, 16, 0); Enable(34370); Enable(34913); BlendFunc(770, 771);
        byte[] frame = new byte[W * H * 4];
        // Trim the audio input to the same 25 fps boundaries as the requested frames.
        string trim = preview ? $"-ss {start / 25.0:F2} -t {length / 25.0:F2} " : "";
        string outputFile = preview ? "out/preview.mp4" : "out/Trommelsand.mp4";
        string codec = Environment.GetEnvironmentVariable("FILM_ENCODER") == "libx264"
            ? "libx264 -preset fast -crf 16"
            : "h264_nvenc -preset p6 -tune hq -rc vbr -cq 16 -b:v 18M -maxrate 42M -bufsize 60M";
        string enc = still ? $"-frames:v {frames.Length} -q:v 2 out/still%03d.jpg"
            : trim + "-i ../audio/trommelsand.mp3 -vf scale=out_color_matrix=bt709 -map 0:v -map 1:a " +
              $"-c:v {codec} -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 " +
              $"-c:a aac -b:a 320k -movflags +faststart {outputFile}";
        using var ff = Process.Start(new ProcessStartInfo("ffmpeg", $"-loglevel error -y -f rawvideo -pixel_format bgra -video_size {W}x{H} -framerate 25 -i pipe:0 " + enc) { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
        var stream = ff.StandardInput.BaseStream; var timer = Stopwatch.StartNew(); int done = 0;
        foreach (int f in frames)
        {
            // Keep the shutter within this frame. Fast travel gets a longer exposure
            // and more temporal samples. Never blend across an edit or the blackout.
            int sceneIndex = music.cuts.Last(c => c.frame <= f).i;
            bool fast = sceneIndex is 9 or 12 or 17 or >= 36 and <= 40 or >= 42 and <= 48 or 50 or 53 or 54 or 55;
            int samples = still ? 1 : preview ? 2 : fast ? 5 : 3;
            float shutter = fast ? .60f : .45f;
            for (int sample = 0; sample < samples; sample++)
            {
                count = 0; Array.Clear(u); Stage(f, shutter * sample / samples);
                u[45].W = 1f / (sample + 1);
                u[63] = new Q(W, H, grid, S);
                fixed (Q* p = mesh) BufferData(ab, count * 16, (nint)p, 35040);
                void Draw(int l, int m)
                {
                    Use(l); DrawElements(4, indices.Length, 5125, 0);
                    if (count > 0) { EnableVertexAttribArray(0); Use(m); DrawArrays(4, 0, count); DisableVertexAttribArray(0); }
                }
                Viewport(0, 0, S, S);
                Enable(2929);
                BindFramebuffer(fb, farShadow); Clear(256); u[9].W = 2; Draw(hill, occlude);
                BindFramebuffer(fb, shadow); Clear(256); u[9].W = 1; Draw(hill, occlude);
                BindFramebuffer(fb, scene); Viewport(0, 0, 2 * W, 2 * H); Clear(256); Disable(2929); u[9].W = 0; Use(sky); DrawArrays(4, 0, 3);
                Enable(2929); Draw(land, obj);
                Enable(3042); DepthMask(0); Use(particles);
                // Fixed particle budget per wave keeps existing trajectories stable as new beats land.
                DrawArrays(0, 0, 34500 + 4096 * (int)u[13].X);
                bool inStorm = shot >= 43 && shot <= 48;
                if (inStorm) { Use(blowingSand); DrawArrays(4, 0, 6 * 14000); }
                Disable(2929);
                if (f >= 8 * 25 && f < 435)
                {
                    Use(lettering);
                    DrawArrays(0, 0, 3840 * 450);
                }
                DepthMask(1); Disable(3042);
                if (inStorm)
                {
                    BindFramebuffer(fb, clouds); Viewport(0, 0, W / 2, H / 2);
                    Use(stormVolume); DrawArrays(4, 0, 3);
                }
                Viewport(0, 0, W, H);
                BindFramebuffer(fb, output); GenerateMipmap(tex); if (sample > 0) Enable(3042); Use(post); DrawArrays(4, 0, 3); Disable(3042);
            }
            fixed (byte* data = frame) ReadPixels(0, 0, W, H, 32993, 5121, (nint)data);
            stream.Write(frame); done++;
            if (done % 200 == 0 || done == frames.Length || done == 20) Console.WriteLine($"{done}/{frames.Length}  {timer.Elapsed.TotalSeconds:F1}s  {done / timer.Elapsed.TotalSeconds:F1} fps");
        }
        stream.Close(); ff.WaitForExit(); Environment.ExitCode = ff.ExitCode;
    }
}
