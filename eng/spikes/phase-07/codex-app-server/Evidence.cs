public sealed class Evidence
    {
        public string PlatformFamily { get; set; }
        public string PlatformOs { get; set; }
        public bool CodexHomeMatchesScratch { get; set; }
        public int ResponseBytes { get; set; }
        public int TrailingStdoutBytes { get; set; }
        public int StderrBytes { get; set; }
        public int ExitCode { get; set; }
    }
