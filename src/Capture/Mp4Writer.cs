// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

class Mp4Writer : IFrameWriter
{
    static readonly Guid MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    static readonly Guid Subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    static readonly Guid AverageBitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    static readonly Guid InterlaceMode = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    static readonly Guid FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
    static readonly Guid FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    static readonly Guid PixelAspectRatio = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    static readonly Guid Video = new Guid("73646976-0000-0010-8000-00aa00389b71");
    static readonly Guid H264 = new Guid("34363248-0000-0010-8000-00aa00389b71");
    static readonly Guid Rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71");

    readonly int width;
    readonly int height;
    readonly long frameTicks;
    MediaFoundation.IMFSinkWriter writer;
    int stream;
    long lastTicks = -1;
    bool started;

    public Mp4Writer(string path, Size size, int fps)
    {
        width = size.Width;
        height = size.Height;
        frameTicks = TimeSpan.TicksPerSecond / fps;
        if (width > 4096 || height > 4096) throw new InvalidOperationException("範圍太大了，MP4 最大支援 4096 × 4096。請框小一點，或改用「錄影 gif」。");
        try
        {
            MediaFoundation.MFStartup(0x20070, 0);
        }
        catch (DllNotFoundException)
        {
            throw new InvalidOperationException("這台電腦缺少 Windows 的媒體功能（Media Feature Pack），沒辦法存成 MP4。可以改用「錄影 gif」。");
        }
        started = true;
        try
        {
            MediaFoundation.MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out writer);
            MediaFoundation.IMFMediaType output = MediaType(H264, fps);
            MediaFoundation.IMFMediaType input = MediaType(Rgb32, fps);
            try
            {
                output.SetUINT32(AverageBitrate, (int)Math.Max(1000000L, Math.Min(20000000L, (long)width * height * fps / 6)));
                writer.AddStream(output, out stream);
                writer.SetInputMediaType(stream, input, IntPtr.Zero);
                writer.BeginWriting();
            }
            finally
            {
                Release(output);
                Release(input);
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Write(Bitmap frame, TimeSpan time)
    {
        long ticks = time.Ticks;
        if (ticks <= lastTicks) return;
        int stride = width * 4;
        MediaFoundation.IMFMediaBuffer buffer = null;
        MediaFoundation.IMFSample sample = null;
        try
        {
            MediaFoundation.MFCreateMemoryBuffer(stride * height, out buffer);
            IntPtr target;
            int maxLength, currentLength;
            buffer.Lock(out target, out maxLength, out currentLength);
            BitmapData data = frame.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try
            {
                MediaFoundation.MFCopyImage(target, stride, data.Scan0 + (height - 1) * data.Stride, -data.Stride, stride, height);
            }
            finally
            {
                frame.UnlockBits(data);
                buffer.Unlock();
            }
            buffer.SetCurrentLength(stride * height);
            MediaFoundation.MFCreateSample(out sample);
            sample.AddBuffer(buffer);
            sample.SetSampleTime(ticks);
            sample.SetSampleDuration(frameTicks);
            writer.WriteSample(stream, sample);
            lastTicks = ticks;
        }
        finally
        {
            Release(sample);
            Release(buffer);
        }
    }

    public void Finish(TimeSpan end)
    {
        writer.Complete();
    }

    public void Dispose()
    {
        Release(writer);
        writer = null;
        if (started) MediaFoundation.MFShutdown();
        started = false;
    }

    MediaFoundation.IMFMediaType MediaType(Guid format, int fps)
    {
        MediaFoundation.IMFMediaType type;
        MediaFoundation.MFCreateMediaType(out type);
        type.SetGUID(MajorType, Video);
        type.SetGUID(Subtype, format);
        type.SetUINT32(InterlaceMode, 2);
        type.SetUINT64(FrameSize, ((long)width << 32) | (uint)height);
        type.SetUINT64(FrameRate, ((long)fps << 32) | 1);
        type.SetUINT64(PixelAspectRatio, (1L << 32) | 1);
        return type;
    }

    static void Release(object com)
    {
        if (com != null) Marshal.ReleaseComObject(com);
    }
}

static class MediaFoundation
{
    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFMediaType
    {
        void GetItem();
        void GetItemType();
        void CompareItem();
        void Compare();
        void GetUINT32();
        void GetUINT64();
        void GetDouble();
        void GetGUID();
        void GetStringLength();
        void GetString();
        void GetAllocatedString();
        void GetBlobSize();
        void GetBlob();
        void GetAllocatedBlob();
        void GetUnknown();
        void SetItem();
        void DeleteItem();
        void DeleteAllItems();
        void SetUINT32([In, MarshalAs(UnmanagedType.LPStruct)] Guid key, int value);
        void SetUINT64([In, MarshalAs(UnmanagedType.LPStruct)] Guid key, long value);
        void SetDouble();
        void SetGUID([In, MarshalAs(UnmanagedType.LPStruct)] Guid key, [In, MarshalAs(UnmanagedType.LPStruct)] Guid value);
    }

    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFSample
    {
        void GetItem();
        void GetItemType();
        void CompareItem();
        void Compare();
        void GetUINT32();
        void GetUINT64();
        void GetDouble();
        void GetGUID();
        void GetStringLength();
        void GetString();
        void GetAllocatedString();
        void GetBlobSize();
        void GetBlob();
        void GetAllocatedBlob();
        void GetUnknown();
        void SetItem();
        void DeleteItem();
        void DeleteAllItems();
        void SetUINT32();
        void SetUINT64();
        void SetDouble();
        void SetGUID();
        void SetString();
        void SetBlob();
        void SetUnknown();
        void LockStore();
        void UnlockStore();
        void GetCount();
        void GetItemByIndex();
        void CopyAllItems();
        void GetSampleFlags();
        void SetSampleFlags();
        void GetSampleTime();
        void SetSampleTime(long time);
        void GetSampleDuration();
        void SetSampleDuration(long duration);
        void GetBufferCount();
        void GetBufferByIndex();
        void ConvertToContiguousBuffer();
        void AddBuffer(IMFMediaBuffer buffer);
    }

    [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFMediaBuffer
    {
        void Lock(out IntPtr buffer, out int maxLength, out int currentLength);
        void Unlock();
        void GetCurrentLength();
        void SetCurrentLength(int length);
    }

    [ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFSinkWriter
    {
        void AddStream(IMFMediaType type, out int index);
        void SetInputMediaType(int index, IMFMediaType type, IntPtr encodingParameters);
        void BeginWriting();
        void WriteSample(int index, IMFSample sample);
        void SendStreamTick();
        void PlaceMarker();
        void NotifyEndOfSegment();
        void Flush();
        void Complete();
    }

    [DllImport("mfplat.dll", PreserveSig = false)] public static extern void MFStartup(int version, int flags);
    [DllImport("mfplat.dll", PreserveSig = false)] public static extern void MFShutdown();
    [DllImport("mfplat.dll", PreserveSig = false)] public static extern void MFCreateMediaType(out IMFMediaType type);
    [DllImport("mfplat.dll", PreserveSig = false)] public static extern void MFCreateSample(out IMFSample sample);
    [DllImport("mfplat.dll", PreserveSig = false)] public static extern void MFCreateMemoryBuffer(int maxLength, out IMFMediaBuffer buffer);
    [DllImport("mfplat.dll", PreserveSig = false)] public static extern void MFCopyImage(IntPtr destination, int destinationStride, IntPtr source, int sourceStride, int widthInBytes, int lines);
    [DllImport("mfreadwrite.dll", PreserveSig = false)] public static extern void MFCreateSinkWriterFromURL([MarshalAs(UnmanagedType.LPWStr)] string url, IntPtr byteStream, IntPtr attributes, out IMFSinkWriter writer);
}
