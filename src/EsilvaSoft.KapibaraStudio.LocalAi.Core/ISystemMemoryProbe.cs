namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Physical memory still available to new allocations on this machine.</summary>
public interface ISystemMemoryProbe
{
    /// <summary>Available physical memory in bytes; null when the platform cannot report it.</summary>
    long? GetAvailablePhysicalBytes();
}
