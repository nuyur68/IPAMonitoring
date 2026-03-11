namespace IpaMonitoring.Workers.LogIngestion;

public sealed class SyntheticLogBatchFactory
{
    private static readonly string[] Templates =
    [
        "<134>%LINK-3-UPDOWN: Interface GigabitEthernet0/{0}, changed state to down",
        "<132>%BGP-5-ADJCHANGE: neighbor 10.10.{0}.1 Down BGP Notification sent",
        "<131>%ASA-4-106023: Deny tcp src inside:10.50.{0}.10/{1} dst outside:8.8.8.8/53 by access-group \"outside_access_in\"",
        "<190>date=2026-03-10 time=12:{0}:03 devname=\"FGT-DC1\" type=\"traffic\" subtype=\"forward\" srcip=\"10.10.{0}.14\" dstip=\"172.16.10.10\" action=\"deny\"",
        "<188>date=2026-03-10 time=12:{0}:13 devname=\"FGT-DC1\" type=\"event\" subtype=\"system\" action=\"login\" status=\"failed\" user=\"admin\" msg=\"Administrator login failed\"",
        "<165>1 2026-03-10T12:{0}:45Z pa-fw-01 - - - 1,2026/03/10 12:{0}:45,TRAFFIC,end,2561,2026/03/10 12:{0}:45,10.10.20.3,172.16.22.5,0.0.0.0,0.0.0.0,allow",
        "<166>1 2026-03-10T12:{0}:48Z pa-fw-01 - - - 1,2026/03/10 12:{0}:48,THREAT,vulnerability,2561,2026/03/10 12:{0}:48,10.10.20.31,172.16.22.105,0.0.0.0,0.0.0.0,alert",
        "<142>RT_FLOW: RT_FLOW_SESSION_CREATE: session created for src 10.20.{0}.2 dst 8.8.8.8 proto 6",
        "<141>RT_FLOW: RT_FLOW_SESSION_DENY: session denied for src 10.21.{0}.21 dst 172.16.1.15 proto 6 by policy",
        "<158>%%01IFPDT/4/IF_STATE(l)[{0}]: Interface GE0/0/{0} state down",
        "<157>%%01BGP/4/BGP_STATE_CHANGE(l)[{0}]: BGP peer 10.30.{0}.2 changed from Established to Idle",
        "Mar 10 12:{0}:31 linux-gw-{0} sshd[3102]: Failed password for invalid user admin from 172.16.{0}.18 port {1} ssh2",
        "Mar 10 12:{0}:40 linux-srv-{0} sudo: ops : TTY=pts/0 ; PWD=/root ; USER=root ; COMMAND=/usr/bin/systemctl restart nginx",
        "2026-03-10T12:{0}:50Z WinEventLog: Security EventID=4625 Level=Warning Computer=win-dc-01 SourceNetworkAddress=10.40.{0}.10 AccountName=administrator",
        "2026-03-10T12:{0}:57Z CEF:0|Cisco|ASA|9.18|106023|Deny tcp|8|src=10.50.{0}.15 dst=8.8.8.8 spt={1} dpt=53 dvchost=asa-edge-01",
        "{{\"@timestamp\":\"2026-03-10T12:{0}:59Z\",\"vendor\":\"Huawei\",\"parser\":\"stream-json\",\"event_code\":\"BFD:BFD_SESSION_DOWN\",\"severity\":\"warning\",\"hostname\":\"ce-switch-{0}\",\"source_ip\":\"10.60.{0}.5\",\"message\":\"BFD session down with peer 10.60.{0}.1\"}}",
        "[WARN] DNS response latency above SLA for node-{0}",
        "[ERROR] Interface xe-0/{0}/0 is flapping"
    ];

    public IReadOnlyCollection<string> CreateBatch(int batchSize, DateTimeOffset timestamp)
    {
        var lines = new List<string>(batchSize);

        for (var i = 0; i < batchSize; i++)
        {
            var template = Templates[Random.Shared.Next(Templates.Length)];
            lines.Add($"{timestamp:O} {string.Format(template, Random.Shared.Next(1, 250), Random.Shared.Next(1024, 65535))}");
        }

        return lines;
    }
}
