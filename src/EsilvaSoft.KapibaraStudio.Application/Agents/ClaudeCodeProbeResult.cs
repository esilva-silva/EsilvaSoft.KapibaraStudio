namespace EsilvaSoft.KapibaraStudio.Application.Agents;

public readonly record struct ClaudeCodeProbeResult(bool TimedOut, bool Overflow, int? ExitCode, string Output);
