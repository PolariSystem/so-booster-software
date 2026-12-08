using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace DaBeasto.Storage;

public sealed record StorageVolume(string Root, DriveType Type, string? Label, string? FileSystem, long? AvailableBytes, bool IsReady);

internal readonly record struct StorageItemSnapshot(
    ulong VolumeSerial, ulong IdLow, ulong IdHigh, long Creation, long LastWrite, long LastAccess,
    long ChangeTime, long Length, long Allocation, uint LinkCount, FileAttributes Attributes)
{
    internal bool IsDirectory => (Attributes & FileAttributes.Directory) != 0;
    internal long? AllocatedBytes => LinkCount == 1 && Allocation >= 0 ? Allocation : null;
    internal bool HasActivityAfter(DateTimeOffset date) =>
        Creation > date.ToFileTime() || LastWrite > date.ToFileTime() || LastAccess > date.ToFileTime();
    internal bool Matches(StorageItemSnapshot other) => this with { LastAccess = other.LastAccess } == other;
}

public static class WindowsStorage
{
    public static IEnumerable<StorageVolume> GetVolumes()
    {
        EnsureWindows();
        foreach (var drive in DriveInfo.GetDrives())
        {
            var type = GetDriveType(drive.Name);
            if (IsSupported(type))
                yield return Describe(drive, type);
        }
    }

    internal static string GetVolumeId(string root)
    {
        if (!IsSupported(GetDriveType(root)))
            throw new IOException("Select a mounted local disk or removable volume.");

        var path = new StringBuilder(256);
        if (!GetVolumeNameForVolumeMountPoint(root, path, (uint)path.Capacity))
            throw new IOException("The selected volume could not be identified.", new Win32Exception(Marshal.GetLastWin32Error()));
        return path.ToString();
    }

    internal static StorageItemSnapshot? Inspect(string path, FileAttributes excludedAttributes)
    {
        using var handle = OpenItem(path, 0, FileShare.ReadWrite | FileShare.Delete);
        return ReadSnapshot(handle, excludedAttributes);
    }

    internal static (StorageItemSnapshot? Snapshot, StorageCandidateStatus Status) InspectFileForCleanup(
        string path, FileAttributes excludedAttributes)
    {
        // Probe the same access and sharing mode used for deletion without setting any delete disposition.
        using var handle = OpenItem(path, DeleteAccess, FileShare.None);
        if (handle.IsInvalid)
            return (null, IsSharingConflict(Marshal.GetLastPInvokeError())
                ? StorageCandidateStatus.InUse
                : StorageCandidateStatus.Unverified);

        var snapshot = ReadSnapshot(handle, excludedAttributes | FileAttributes.ReadOnly);
        return (snapshot, snapshot.HasValue ? StorageCandidateStatus.Eligible : StorageCandidateStatus.Unverified);
    }

    internal static bool IsSharingConflict(int error) => error is
        32 or // ERROR_SHARING_VIOLATION
        33 or // ERROR_LOCK_VIOLATION
        303 or // ERROR_DELETE_PENDING
        1224; // ERROR_USER_MAPPED_FILE

    internal static StorageItemSnapshot? ReadSnapshot(SafeFileHandle handle, FileAttributes excludedAttributes)
    {
        if (handle.IsInvalid || !GetBasicInformation(handle, 0, out var basic, (uint)Marshal.SizeOf<FileBasicInfo>()) ||
            ((FileAttributes)basic.Attributes & excludedAttributes) != 0 ||
            !GetStandardInformation(handle, 1, out var info, (uint)Marshal.SizeOf<FileStandardInfo>()) ||
            info.DeletePending != 0)
            return null;

        if (!GetIdInformation(handle, 18, out var id, (uint)Marshal.SizeOf<FileIdInfo>()) ||
            (id.Low == 0 && id.High == 0))
        {
            if (!GetFileInformationByHandle(handle, out var legacy) ||
                (legacy.IdLow == 0 && legacy.IdHigh == 0))
                return null;
            id = new FileIdInfo { VolumeSerial = legacy.VolumeSerial, Low = ((ulong)legacy.IdHigh << 32) | legacy.IdLow };
        }

        return new(id.VolumeSerial, id.Low, id.High, basic.CreationTime, basic.LastWriteTime, basic.LastAccessTime,
            basic.ChangeTime, info.EndOfFile, info.AllocationSize, info.NumberOfLinks, (FileAttributes)basic.Attributes);
    }

    internal static SafeFileHandle OpenItem(string path, uint access, FileShare sharing) =>
        CreateFile(path, access, sharing, IntPtr.Zero, FileMode.Open, OpenReparsePoint | BackupSemantics, IntPtr.Zero);

    internal static bool MatchesPath(SafeFileHandle handle, string expected)
    {
        if (handle.IsInvalid)
            return false;
        var path = new StringBuilder(512);
        var length = GetFinalPathNameByHandle(handle, path, (uint)path.Capacity, 1);
        if (length >= path.Capacity)
        {
            path.EnsureCapacity(checked((int)length + 1));
            length = GetFinalPathNameByHandle(handle, path, (uint)path.Capacity, 1);
        }
        return length > 0 && length < path.Capacity &&
            StringComparer.OrdinalIgnoreCase.Equals(path.ToString(), expected);
    }

    internal static void DeleteByHandle(SafeFileHandle handle)
    {
        byte delete = 1;
        if (!SetFileInformationByHandle(handle, 4, ref delete, 1))
            throw new IOException("Windows could not remove the verified item.", new Win32Exception(Marshal.GetLastWin32Error()));
    }

    internal static long? ReadFreeSpace(string root) => Describe(new DriveInfo(root), GetDriveType(root)).AvailableBytes;

    internal static void EnsureWindows()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Storage inspection requires Windows.");
    }

    private static StorageVolume Describe(DriveInfo drive, DriveType type)
    {
        try
        {
            if (drive.IsReady)
                return new(drive.Name, type, drive.VolumeLabel, drive.DriveFormat, drive.AvailableFreeSpace, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The volume may disappear while Windows is reading its properties.
        }
        return new(drive.Name, type, null, null, null, false);
    }

    private static bool IsSupported(DriveType type) => type is DriveType.Fixed or DriveType.Removable;

    private const uint OpenReparsePoint = 0x00200000;
    private const uint BackupSemantics = 0x02000000;
    internal const uint DeleteAccess = 0x00010000;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileBasicInfo
    {
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public long ChangeTime;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileStandardInfo
    {
        public long AllocationSize;
        public long EndOfFile;
        public uint NumberOfLinks;
        public byte DeletePending;
        public byte Directory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileIdInfo
    {
        public ulong VolumeSerial;
        public ulong Low;
        public ulong High;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LegacyFileInfo
    {
        public uint Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Creation;
        public System.Runtime.InteropServices.ComTypes.FILETIME Access;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWrite;
        public uint VolumeSerial;
        public uint SizeHigh;
        public uint SizeLow;
        public uint Links;
        public uint IdHigh;
        public uint IdLow;
    }

    [DllImport("kernel32.dll", EntryPoint = "GetDriveTypeW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern DriveType GetDriveType(string root);

    [DllImport("kernel32.dll", EntryPoint = "GetVolumeNameForVolumeMountPointW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeNameForVolumeMountPoint(string root, StringBuilder volumeName, uint size);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, FileShare sharing,
        IntPtr securityAttributes, FileMode mode, uint flags, IntPtr template);

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetBasicInformation(SafeFileHandle handle, int informationClass, out FileBasicInfo info, uint size);

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetStandardInformation(SafeFileHandle handle, int informationClass, out FileStandardInfo info, uint size);

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetIdInformation(SafeFileHandle handle, int informationClass, out FileIdInfo info, uint size);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out LegacyFileInfo info);

    [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path, uint capacity, uint flags);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int informationClass, ref byte disposition, uint size);

}
