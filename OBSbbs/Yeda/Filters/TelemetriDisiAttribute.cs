using System;

namespace OBSbbs.Yeda.Filters
{
    /// <summary>
    /// Isaretleyici (marker) attribute: uzerine konuldugu controller veya action
    /// YEDA telemetrisine yazilmaz. Hicbir davranisi yoktur, yalnizca
    /// <see cref="TelemetryAttribute"/> tarafindan varligi kontrol edilir.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method,
                    AllowMultiple = false, Inherited = true)]
    public class TelemetriDisiAttribute : Attribute
    {
    }
}
