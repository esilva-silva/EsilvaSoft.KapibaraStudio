using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


internal sealed class WindowsCredentialManagerNative : IWindowsCredentialManagerNative
{
    private const uint GenericCredentialType = 1;
    private const uint LocalMachinePersistence = 2;
    private const int ErrorInvalidData = 13;
    private const int ErrorNotFound = 1168;
    private const int MaximumCredentialBlobBytes = 5 * 512;

    public int Read(string targetName, out byte[]? secret)
    {
        secret = null;
        if (!CredReadW(targetName, GenericCredentialType, 0, out var credentialPointer))
        {
            return Marshal.GetLastWin32Error();
        }

        WindowsNativeCredential credential = default;
        var credentialRead = false;
        try
        {
            credential = Marshal.PtrToStructure<WindowsNativeCredential>(credentialPointer);
            credentialRead = true;
            if (credential.Type != GenericCredentialType || credential.CredentialBlobSize > MaximumCredentialBlobBytes ||
                (credential.CredentialBlobSize > 0 && credential.CredentialBlob == IntPtr.Zero))
            {
                return ErrorInvalidData;
            }

            var bytes = new byte[checked((int)credential.CredentialBlobSize)];
            try
            {
                if (bytes.Length > 0)
                {
                    Marshal.Copy(credential.CredentialBlob, bytes, 0, bytes.Length);
                }

                secret = bytes;
                return 0;
            }
            catch
            {
                CryptographicOperations.ZeroMemory(bytes);
                throw;
            }
        }
        finally
        {
            if (credentialRead && credential.CredentialBlob != IntPtr.Zero &&
                credential.CredentialBlobSize <= MaximumCredentialBlobBytes)
            {
                ZeroNativeBuffer(credential.CredentialBlob, (int)credential.CredentialBlobSize);
            }

            if (credentialPointer != IntPtr.Zero)
            {
                CredFree(credentialPointer);
            }
        }
    }

    public int Write(string targetName, byte[] secret)
    {
        IntPtr targetPointer = IntPtr.Zero;
        IntPtr blobPointer = IntPtr.Zero;
        try
        {
            targetPointer = Marshal.StringToHGlobalUni(targetName);
            if (secret.Length > 0)
            {
                blobPointer = Marshal.AllocHGlobal(secret.Length);
                Marshal.Copy(secret, 0, blobPointer, secret.Length);
            }

            var credential = new WindowsNativeCredential
            {
                Type = GenericCredentialType,
                TargetName = targetPointer,
                CredentialBlobSize = checked((uint)secret.Length),
                CredentialBlob = blobPointer,
                Persist = LocalMachinePersistence
            };

            return CredWriteW(ref credential, 0) ? 0 : Marshal.GetLastWin32Error();
        }
        finally
        {
            ZeroAndFree(blobPointer, secret.Length);
            if (targetPointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(targetPointer);
            }
        }
    }

    public int Delete(string targetName) => CredDeleteW(targetName, GenericCredentialType, 0)
        ? 0
        : Marshal.GetLastWin32Error();

    private static void ZeroAndFree(IntPtr pointer, int length)
    {
        if (pointer == IntPtr.Zero)
        {
            return;
        }

        ZeroNativeBuffer(pointer, length);
        Marshal.FreeHGlobal(pointer);
    }

    private static void ZeroNativeBuffer(IntPtr pointer, int length)
    {
        for (var index = 0; index < length; index++)
        {
            Marshal.WriteByte(pointer, index, 0);
        }
    }

    [DllImport("Advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredReadW(string targetName, uint type, uint flags, out IntPtr credential);

    [DllImport("Advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredWriteW(ref WindowsNativeCredential credential, uint flags);

    [DllImport("Advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredDeleteW(string targetName, uint type, uint flags);

    [DllImport("Advapi32.dll", EntryPoint = "CredFree")]
    private static extern void CredFree(IntPtr buffer);
}
