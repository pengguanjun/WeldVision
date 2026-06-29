namespace WeldVision.Domain.Modules;

public interface IQualityMonitoringModule
{
    string Name { get; }

    Task MonitorAsync(CancellationToken cancellationToken);
}
