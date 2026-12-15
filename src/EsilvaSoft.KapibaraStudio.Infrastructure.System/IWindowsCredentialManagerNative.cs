using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


internal interface IWindowsCredentialManagerNative
{
    int Read(string targetName, out byte[]? secret);
    int Write(string targetName, byte[] secret);
    int Delete(string targetName);
}
