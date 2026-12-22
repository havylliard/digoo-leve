using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using LibreHardwareMonitor.Hardware;

[assembly: AssemblyTitle("Digoo - by @Havylliard")]
[assembly: AssemblyDescription("Leitor leve de temperatura para display de water cooler - by @Havylliard")]
[assembly: AssemblyProduct("Digoo - by @Havylliard")]
[assembly: AssemblyCompany("@Havylliard")]
[assembly: AssemblyCopyright("Copyright (c) @Havylliard")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

// Digoo - by @Havylliard (8bits.tec.br)
// Leitor leve de temperatura para o display digital de water coolers
// com controlador USB HID VID_5131&PID_2007.
//
// O aplicativo original da plataforma usa gigabytes de RAM para mostrar
// dois digitos. Este leitor le o sensor da CPU, suaviza a leitura e envia
// o numero ao display a cada 200 ms, usando poucos MB.
class DigooLeve
{
    // Controlador do display testado. Outros modelos da mesma plataforma
    // usam codigos e formatos diferentes e ainda nao sao suportados.
    const string DeviceId = "vid_5131&pid_2007";
    const ushort VendorUsagePage = 0xFF00;
    const int ReportLength = 65;
    const int SendIntervalMs = 200;
    const float SmoothingFactor = 0.12f;
    const long MaxLogBytes = 1024 * 1024;

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, int f);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr d, IntPtr i, ref Guid g, int idx, ref SPDI data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr d, ref SPDI data, IntPtr detail, int size, out int req, IntPtr info);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr d);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string p, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tpl);
    [DllImport("kernel32.dll")] static extern bool WriteFile(IntPtr h, byte[] buf, int len, out int written, IntPtr ov);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr pp);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr pp, byte[] caps);
    [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_SetOutputReport(IntPtr h, byte[] buf, int len);

    [StructLayout(LayoutKind.Sequential)]
    struct SPDI { public int cbSize; public Guid g; public int flags; public IntPtr reserved; }

    static readonly string LogPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DigooLeve.log");

    static void Log(string msg)
    {
        try
        {
            // O log nao pode crescer para sempre: ao passar de 1 MB, recomeca.
            var info = new FileInfo(LogPath);
            if (info.Exists && info.Length > MaxLogBytes) File.Delete(LogPath);
            File.AppendAllText(LogPath,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ", CultureInfo.InvariantCulture) + msg + Environment.NewLine);
        }
        catch { }
    }

    static IntPtr deviceHandle = IntPtr.Zero;
    static volatile int currentTemp = 0;

    static void CloseDevice()
    {
        if (deviceHandle != IntPtr.Zero) CloseHandle(deviceHandle);
        deviceHandle = IntPtr.Zero;
    }

    static bool OpenDevice()
    {
        Guid guid;
        HidD_GetHidGuid(out guid);
        IntPtr devs = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (devs == IntPtr.Zero || devs == new IntPtr(-1)) return false;

        try
        {
            for (int i = 0; ; i++)
            {
                var data = new SPDI();
                data.cbSize = Marshal.SizeOf(typeof(SPDI));
                if (!SetupDiEnumDeviceInterfaces(devs, IntPtr.Zero, ref guid, i, ref data)) break;

                int req;
                SetupDiGetDeviceInterfaceDetail(devs, ref data, IntPtr.Zero, 0, out req, IntPtr.Zero);
                if (req <= 0) continue;

                IntPtr buf = Marshal.AllocHGlobal(req);
                string path;
                try
                {
                    Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetail(devs, ref data, buf, req, out req, IntPtr.Zero)) continue;
                    path = Marshal.PtrToStringUni(buf + 4);
                }
                finally { Marshal.FreeHGlobal(buf); }

                if (path == null || path.ToLowerInvariant().IndexOf(DeviceId) < 0) continue;

                IntPtr h = CreateFile(path, 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h == IntPtr.Zero || h == new IntPtr(-1)) continue;

                ushort usagePage = 0;
                int outLen = 0;
                IntPtr pp;
                if (HidD_GetPreparsedData(h, out pp))
                {
                    byte[] caps = new byte[64];
                    HidP_GetCaps(pp, caps);
                    usagePage = BitConverter.ToUInt16(caps, 2);
                    outLen = BitConverter.ToUInt16(caps, 6);
                    HidD_FreePreparsedData(pp);
                }

                // A interface util e a do fornecedor (usage page 0xFF00),
                // com relatorio de saida de 65 bytes.
                if (usagePage == VendorUsagePage && outLen >= ReportLength)
                {
                    deviceHandle = h;
                    return true;
                }
                CloseHandle(h);
            }
            return false;
        }
        finally { SetupDiDestroyDeviceInfoList(devs); }
    }

    // Envia a temperatura no formato padrao da plataforma:
    // [1, 0, 1, 2, temperatura inteira, decimais, ...]
    // Os campos de GPU e memoria recebem o mesmo valor para o display
    // nao apagar caso o firmware alterne a fonte exibida.
    static bool Send(int temp)
    {
        if (temp < 0) temp = 0;
        if (temp > 99) temp = 99; // o firmware limita o display a 99

        if (deviceHandle == IntPtr.Zero && !OpenDevice()) return false;

        byte[] rep = new byte[ReportLength];
        DateTime now = DateTime.Now;
        rep[0] = 1;
        rep[2] = 1;
        rep[3] = 2;
        rep[4] = (byte)temp;   // CPU
        rep[14] = (byte)temp;  // GPU
        rep[26] = (byte)(now.Year / 100);
        rep[27] = (byte)(now.Year % 100);
        rep[28] = (byte)now.Month;
        rep[29] = (byte)now.Day;
        rep[30] = (byte)now.Hour;
        rep[31] = (byte)now.Minute;
        rep[32] = (byte)now.Second;
        rep[33] = (byte)now.DayOfWeek;
        rep[38] = 0;  // sem alternancia: mostrar sempre a temperatura da CPU
        rep[40] = 1;  // valor padrao do aplicativo original
        rep[43] = (byte)temp;  // memoria

        int written;
        // Nao exigir written == rep.Length: alguns controladores HID
        // reportam menos bytes mesmo aceitando o relatorio, e fechar a
        // conexao nesse caso faz o display apagar e religar.
        bool ok = WriteFile(deviceHandle, rep, rep.Length, out written, IntPtr.Zero);
        if (!ok) ok = HidD_SetOutputReport(deviceHandle, rep, rep.Length);
        if (!ok) CloseDevice(); // reabre na proxima tentativa
        return ok;
    }

    static float? ReadCpuTemp(Computer computer, bool logSensors)
    {
        float? preferred = null;
        float? fallback = null;

        foreach (IHardware hw in computer.Hardware)
        {
            if (hw.HardwareType != HardwareType.Cpu) continue;
            hw.Update();

            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType != SensorType.Temperature || !s.Value.HasValue) continue;

                float value = s.Value.Value;
                string name = s.Name ?? "";
                if (logSensors)
                    Log("Sensor: " + name + " = " + value.ToString("0.0", CultureInfo.InvariantCulture));

                // "Distance to TjMAX" nao e a temperatura: e quanto falta
                // para o limite. Usar esse valor mostraria um numero errado.
                if (name.IndexOf("Distance", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("TjMAX", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                if (value < 0 || value > 120) continue; // leitura fora da realidade

                if (name.IndexOf("Tctl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("Package", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!preferred.HasValue) preferred = value;
                }
                else if (!fallback.HasValue || value > fallback.Value)
                {
                    fallback = value;
                }
            }
        }
        return preferred.HasValue ? preferred : fallback;
    }

    static void Main()
    {
        bool created;
        using (var mutex = new Mutex(true, "DigooLeveMutex", out created))
        {
            if (!created) return; // ja existe um leitor rodando

            Log("Iniciando v1.0.0 - Digoo by @Havylliard");

            // Envio em thread propria, sem pausa: se o display ficar
            // algum tempo sem receber pacote, ele apaga. A leitura do
            // sensor nao pode atrasar o envio.
            var sender = new Thread(delegate()
            {
                while (true)
                {
                    try { Send(currentTemp); }
                    catch { CloseDevice(); }
                    Thread.Sleep(SendIntervalMs);
                }
            });
            sender.IsBackground = true;
            sender.Start();

            var computer = new Computer { IsCpuEnabled = true };
            computer.Open();

            float smoothed = -1;
            int displayed = -1;
            int pending = -1;
            int pendingCount = 0;
            int lastShown = -1;
            int missedReadings = 0;
            bool firstRead = true;
            string lastError = null;

            while (true)
            {
                try
                {
                    float? t = ReadCpuTemp(computer, firstRead);
                    if (t.HasValue) firstRead = false;

                    if (t.HasValue)
                    {
                        missedReadings = 0;
                        smoothed = smoothed < 0
                            ? t.Value
                            : smoothed + (t.Value - smoothed) * SmoothingFactor;
                    }
                    else if (++missedReadings >= 10)
                    {
                        // Sensor sumiu: nao ficar mostrando temperatura velha.
                        smoothed = -1;
                        displayed = -1;
                        pending = -1;
                        pendingCount = 0;
                    }

                    if (smoothed >= 0)
                    {
                        int candidate = (int)Math.Round(smoothed);
                        if (displayed < 0)
                        {
                            displayed = candidate;
                        }
                        else
                        {
                            int diff = candidate - displayed;
                            // O numero so muda se a media se afastar 2% ou mais
                            // do que esta no painel, confirmado por 3 leituras.
                            // Salto de 5 graus ou mais muda na hora.
                            int threshold = Math.Max(1, (int)Math.Round(displayed * 0.02));
                            if (Math.Abs(diff) >= 5)
                            {
                                displayed = candidate;
                                pending = -1;
                                pendingCount = 0;
                            }
                            else if (Math.Abs(diff) >= threshold)
                            {
                                if (pending == candidate) pendingCount++;
                                else { pending = candidate; pendingCount = 1; }

                                if (pendingCount >= 3)
                                {
                                    displayed = candidate;
                                    pending = -1;
                                    pendingCount = 0;
                                }
                            }
                            else
                            {
                                pending = -1;
                                pendingCount = 0;
                            }
                        }
                    }

                    int show = displayed < 0 ? 0 : displayed;
                    currentTemp = show;
                    Thread.Sleep(1000);

                    if (show != lastShown)
                    {
                        Log("CPU exibida " + show + " C");
                        lastShown = show;
                    }
                    lastError = null;
                }
                catch (Exception ex)
                {
                    // Registra cada erro uma vez, sem encher o log.
                    if (ex.Message != lastError)
                    {
                        Log("Erro: " + ex.Message);
                        lastError = ex.Message;
                    }
                    CloseDevice();
                    Thread.Sleep(1000);
                }
            }
        }
    }
}
