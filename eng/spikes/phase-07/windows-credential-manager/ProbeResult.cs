using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace KapibaraStudio.Spikes.WindowsCredentials
{
    public sealed class ProbeResult
    {
        public string Scenario { get; set; }
        public string SyntheticTarget { get; set; }
        public string Status { get; set; } = "NotStarted";
        public int NativeError { get; set; }
        public bool Written { get; set; }
        public bool ReadBackMatches { get; set; }
        public bool MetadataMatches { get; set; }
        public bool Deleted { get; set; }
        public bool ConfirmedAbsent { get; set; }
        public int AbsenceNativeError { get; set; }
        public string CleanupStatus { get; set; } = "NotRequired";
        public int CleanupNativeError { get; set; }
    }
}
