using System;
using System.Collections.Generic;
using UnityEngine;
#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !GAMECAGE_SIM
using System.Runtime.InteropServices;
#endif

// Escolha do dispositivo de som. O Unity só toca no padrão do sistema, então, quando o jogador
// escolhe outro, a mistura final é pega aqui e enviada pelo próprio Windows. No padrão nada muda.
public class AudioOutput : MonoBehaviour
{
    public const string Default = "Padrão do sistema";

#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !GAMECAGE_SIM
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Caps
    {
        public ushort manufacturer, product;
        public uint version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name;
        public uint formats;
        public ushort channels, reserved;
        public uint support;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Format
    {
        public ushort tag, channels;
        public uint rate, bytesPerSecond;
        public ushort align, bits, extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public IntPtr data;
        public uint length, recorded;
        public IntPtr user;
        public uint flags, loops;
        public IntPtr next, reserved;
    }

    [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int waveOutGetDevCapsW(UIntPtr id, out Caps caps, int size);
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr handle, uint id, ref Format format, IntPtr callback, IntPtr instance, uint flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr handle, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr handle, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr handle, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr handle);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr handle);

    const int Buffers = 8, Capacity = 16384;
    const uint Prepared = 2, InQueue = 16;

    readonly object gate = new object(); // o áudio roda em outra linha de execução
    IntPtr handle;
    readonly IntPtr[] headers = new IntPtr[Buffers], blocks = new IntPtr[Buffers];
    short[] samples = new short[Capacity / 2];
    string opened = Default;
    int rate;

    public static List<string> Devices()
    {
        var list = new List<string> { Default };
        try
        {
            for (uint i = 0; i < waveOutGetNumDevs(); i++)
                if (waveOutGetDevCapsW((UIntPtr)i, out var caps, Marshal.SizeOf<Caps>()) == 0) list.Add(caps.name);
        }
        catch (Exception e) { Debug.LogWarning("Não deu para listar as saídas de som: " + e.Message); }
        return list;
    }

    void Update()
    {
        string wanted = Settings.S.audioDevice;
        if (string.IsNullOrEmpty(wanted)) wanted = Default;
        if (wanted == opened) return;
        Close();
        opened = wanted;
        if (wanted == Default) return;
        int index = Devices().IndexOf(wanted) - 1;
        if (index < 0) return; // aparelho desconectado: fica no padrão
        rate = AudioSettings.outputSampleRate;
        var format = new Format { tag = 1, channels = 2, rate = (uint)rate, bits = 16, align = 4, bytesPerSecond = (uint)rate * 4 };
        lock (gate)
        {
            if (waveOutOpen(out var opening, (uint)index, ref format, IntPtr.Zero, IntPtr.Zero, 0) != 0) return;
            for (int i = 0; i < Buffers; i++)
            {
                blocks[i] = Marshal.AllocHGlobal(Capacity);
                headers[i] = Marshal.AllocHGlobal(Marshal.SizeOf<Header>());
                Marshal.StructureToPtr(new Header { data = blocks[i], length = Capacity }, headers[i], false);
                waveOutPrepareHeader(opening, headers[i], Marshal.SizeOf<Header>());
            }
            handle = opening;
        }
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        lock (gate)
        {
            if (handle == IntPtr.Zero) return;
            int frames = Math.Min(data.Length / channels, Capacity / 4);
            for (int i = 0; i < frames; i++)
                for (int side = 0; side < 2; side++)
                {
                    float value = data[i * channels + Math.Min(side, channels - 1)];
                    samples[i * 2 + side] = (short)(Math.Max(-1f, Math.Min(1f, value)) * 32767);
                }
            Array.Clear(data, 0, data.Length); // cala a saída padrão
            for (int b = 0; b < Buffers; b++)
            {
                var header = Marshal.PtrToStructure<Header>(headers[b]);
                if ((header.flags & InQueue) != 0) continue;
                Marshal.Copy(samples, 0, blocks[b], frames * 2);
                header.length = (uint)(frames * 4);
                header.flags = Prepared;
                Marshal.StructureToPtr(header, headers[b], false);
                waveOutWrite(handle, headers[b], Marshal.SizeOf<Header>());
                return;
            }
        }
    }

    void Close()
    {
        lock (gate)
        {
            if (handle == IntPtr.Zero) return;
            waveOutReset(handle);
            for (int i = 0; i < Buffers; i++)
            {
                waveOutUnprepareHeader(handle, headers[i], Marshal.SizeOf<Header>());
                Marshal.FreeHGlobal(headers[i]);
                Marshal.FreeHGlobal(blocks[i]);
            }
            waveOutClose(handle);
            handle = IntPtr.Zero;
        }
    }

    void OnDestroy() => Close();
#else
    public static List<string> Devices() => new List<string> { Default };
#endif
}
