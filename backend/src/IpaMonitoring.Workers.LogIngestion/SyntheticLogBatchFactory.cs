namespace IpaMonitoring.Workers.LogIngestion;

public sealed class SyntheticLogBatchFactory
{
    private static readonly string[] Templates =
    [
        "[INFO] DHCP lease issued for host-{0}",
        "[INFO] VRF routing table synced in {0} ms",
        "[WARN] DNS response latency above SLA for node-{0}",
        "[WARN] High utilization on subnet 10.10.{0}.0/24",
        "[ERROR] Interface xe-0/{0}/0 is flapping",
        "[CRITICAL] Control plane session lost for spine-{0}",
        "[DEBUG] Telemetry heartbeat accepted for sensor-{0}"
    ];

    public IReadOnlyCollection<string> CreateBatch(int batchSize, DateTimeOffset timestamp)
    {
        var lines = new List<string>(batchSize);

        for (var i = 0; i < batchSize; i++)
        {
            var template = Templates[Random.Shared.Next(Templates.Length)];
            lines.Add($"{timestamp:O} {string.Format(template, Random.Shared.Next(1, 250))}");
        }

        return lines;
    }
}
