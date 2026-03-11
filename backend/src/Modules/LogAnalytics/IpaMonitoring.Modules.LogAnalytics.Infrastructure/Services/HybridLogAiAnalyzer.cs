using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;

public sealed class HybridLogAiAnalyzer(
    IHttpClientFactory httpClientFactory,
    IOptions<LogAiOptions> optionsAccessor,
    ILogger<HybridLogAiAnalyzer> logger) : ILogAiAnalyzer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyDictionary<string, InsightTemplate> CiscoTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["LINK:UPDOWN"] = new("network-connectivity", "Cisco interface state changed", "Run: show interface <if>; inspect optics/cable and check peer port.", 0.90),
            ["LINEPROTO:UPDOWN"] = new("network-connectivity", "Cisco line protocol state changed", "Run: show interface <if>; verify keepalive, encapsulation and adjacency.", 0.89),
            ["ETHPORT:IF_DOWN_LINK_FAILURE"] = new("network-connectivity", "NX-OS port down due to link failure", "Run: show interface transceiver details; validate optic and fiber budget.", 0.93),
            ["BGP:ADJCHANGE"] = new("routing", "Cisco BGP adjacency changed", "Run: show ip bgp summary; verify peer reachability, AS settings, timers and route policy.", 0.94),
            ["OSPF:ADJCHG"] = new("routing", "Cisco OSPF adjacency changed", "Run: show ip ospf neighbor; check area/auth/MTU/network-type mismatch.", 0.93),
            ["SYS:CONFIG_I"] = new("configuration", "Cisco configuration changed", "Validate change source and correlate with maintenance/change request window.", 0.84),
            ["SEC_LOGIN:LOGIN_SUCCESS"] = new("authentication", "Cisco privileged login success", "Verify origin host and operator identity via AAA logs.", 0.79),
            ["SEC_LOGIN:LOGIN_FAILED"] = new("authentication", "Cisco login failed", "Check brute-force indicators and AAA health.", 0.88),
            ["ASA-106023"] = new("security", "ASA denied packet by ACL", "Run: show access-list hitcnt; verify policy intent for source/destination.", 0.96),
            ["ASA-302013"] = new("security", "ASA built connection", "Validate whether traffic is expected and mapped to approved policy.", 0.85),
            ["ASA-302014"] = new("security", "ASA connection teardown", "Check teardown reason and session duration for anomalies.", 0.81),
            ["ASA-113019"] = new("authentication", "ASA user authentication event", "Correlate with AAA source and expected access timeline.", 0.86)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> HuaweiTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["IFPDT:IF_STATE"] = new("network-connectivity", "Huawei interface state changed", "Run: display interface <if>; check transceiver and physical path.", 0.92),
            ["IFNET:LINK_DOWN"] = new("network-connectivity", "Huawei link down event", "Run: display interface brief; verify peer link and optics.", 0.91),
            ["L2IF:PORT_STATE"] = new("network-connectivity", "Huawei L2 port state changed", "Validate STP state, port-security and physical status.", 0.90),
            ["BGP:BGP_STATE_CHANGE"] = new("routing", "Huawei BGP peer state changed", "Run: display bgp peer; check peer authentication and transport stability.", 0.94),
            ["OSPF:OSPF_NEIGHBOR_STATE_CHANGE"] = new("routing", "Huawei OSPF neighbor changed", "Run: display ospf peer; validate area and authentication consistency.", 0.93),
            ["BFD:BFD_SESSION_DOWN"] = new("routing", "Huawei BFD session down", "Check underlay path loss and BFD timer aggressiveness.", 0.94),
            ["AAA:USER_LOGIN_FAIL"] = new("authentication", "Huawei AAA login failure", "Review user source and failed auth count for brute-force.", 0.90),
            ["SEC:ATTACK_DETECT"] = new("security", "Huawei attack detection event", "Inspect policy hit counters and apply mitigation for attacker source.", 0.91)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> FortinetTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["TRAFFIC:FORWARD:DENY"] = new("security", "Fortinet denied traffic", "Check firewall policy order, objects and source reputation.", 0.94),
            ["TRAFFIC:FORWARD:ACCEPT"] = new("network-connectivity", "Fortinet allowed traffic session", "Correlate with expected app flow and session duration.", 0.77),
            ["UTM:VIRUS:BLOCK"] = new("security", "Fortinet UTM blocked malware/virus", "Quarantine source host and review endpoint telemetry.", 0.95),
            ["EVENT:SYSTEM:LOGIN_FAILED"] = new("authentication", "Fortinet admin login failed", "Validate admin source and enforce MFA/lockout policy.", 0.90),
            ["VPN:IPSEC:NEGOTIATION_FAILURE"] = new("vpn", "Fortinet IPsec negotiation failed", "Check phase1/phase2 params, PSK/certs and peer reachability.", 0.93)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> PaloTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["THREAT:VULNERABILITY:ALERT"] = new("security", "Palo Alto vulnerability threat detected", "Inspect threat signature, affected host and containment scope.", 0.95),
            ["THREAT:SPYWARE:RESET-BOTH"] = new("security", "Palo Alto spyware event with session reset", "Validate destination reputation and affected endpoints.", 0.95),
            ["TRAFFIC:END:DENY"] = new("security", "Palo Alto traffic denied", "Review security rule and zone/app-based policy intent.", 0.92),
            ["SYSTEM:SYSTEM:CONFIG"] = new("configuration", "Palo Alto system configuration event", "Check committed candidate config and admin audit trail.", 0.86),
            ["GLOBALPROTECT:LOGIN:SUCCESS"] = new("authentication", "GlobalProtect user login success", "Verify user, device posture and source geolocation.", 0.82)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> JuniperTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["RT_FLOW_SESSION_DENY"] = new("security", "Juniper denied session by policy", "Run: show security policies hit-count; validate src/dst/app intent.", 0.94),
            ["RT_FLOW_SESSION_CREATE"] = new("network-connectivity", "Juniper created session", "Correlate with expected business traffic and baseline.", 0.78),
            ["RT_FLOW_SESSION_CLOSE"] = new("network-connectivity", "Juniper closed session", "Check close reason and session abnormality indicators.", 0.74),
            ["UI_LOGIN_EVENT"] = new("authentication", "Juniper management login event", "Verify management source IP and user role assignment.", 0.86),
            ["RPD_BGP_NEIGHBOR_STATE_CHANGED"] = new("routing", "Juniper BGP neighbor state changed", "Run: show bgp neighbor; verify timers and route policy updates.", 0.93)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> MikroTikTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["FIREWALL:INFO"] = new("security", "MikroTik firewall event", "Review filter/NAT rules and verify expected source behavior.", 0.80),
            ["FIREWALL:WARNING"] = new("security", "MikroTik firewall warning", "Check repeated drops and potential scanning source.", 0.86),
            ["IPSEC:ERROR"] = new("vpn", "MikroTik IPsec error", "Validate phase proposals, keying and peer connectivity.", 0.89),
            ["ROUTING:INFO"] = new("routing", "MikroTik routing update", "Inspect route convergence and upstream stability.", 0.78),
            ["SYSTEM:ERROR"] = new("system", "MikroTik system error", "Check device resources and recent configuration changes.", 0.82)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> LinuxTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["SSHD:FAILED_PASSWORD"] = new("authentication", "Linux SSH authentication failed", "Validate source host and brute-force threshold.", 0.92),
            ["SSHD:LOGIN_SUCCESS"] = new("authentication", "Linux SSH login success", "Confirm user and source against expected admin activity.", 0.80),
            ["SUDO:COMMAND_EXECUTION"] = new("privilege", "Linux privileged command execution", "Review command intent and user authorization scope.", 0.86),
            ["KERNEL:LINK_DOWN"] = new("network-connectivity", "Linux kernel reported link down", "Check NIC, cable and switch-side state.", 0.88)
        };

    private static readonly IReadOnlyDictionary<string, InsightTemplate> WindowsTemplates =
        new Dictionary<string, InsightTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["EVENTLOG:4625"] = new("authentication", "Windows failed logon", "Check account lockout policy, source endpoint and attack pattern.", 0.93),
            ["EVENTLOG:4624"] = new("authentication", "Windows successful logon", "Validate user/context against expected baseline.", 0.79),
            ["EVENTLOG:4688"] = new("execution", "Windows process creation", "Review command line and parent-child process chain.", 0.86),
            ["EVENTLOG:4720"] = new("identity", "Windows user account created", "Validate IAM request and privileged approvals.", 0.92),
            ["EVENTLOG:1102"] = new("security", "Windows security log cleared", "Treat as suspicious; verify operator and incident context immediately.", 0.97)
        };

    private static readonly IReadOnlyDictionary<string, string> VendorKnowledge =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Cisco"] = "Platforms: IOS, IOS-XE, IOS-XR, NX-OS, ASA, FTD. Key areas: interface/link, routing (BGP/OSPF), ACL/VPN/AAA.",
            ["Huawei"] = "Platforms: VRP, CloudEngine, AR, USG. Key areas: IFPDT/IFNET, BGP/OSPF/BFD, security and VPN events.",
            ["Fortinet"] = "Platforms: FortiGate/FortiOS. Key areas: traffic/session, UTM, VPN, admin events, policy actions.",
            ["Palo Alto"] = "Platforms: PAN-OS, GlobalProtect. Key areas: threat/traffic/system/config and user access events.",
            ["Juniper"] = "Platforms: Junos/SRX. Key areas: RT_FLOW security sessions, RPD routing state, UI auth events.",
            ["MikroTik"] = "Platforms: RouterOS. Key areas: firewall, routing, IPsec, wireless/system notifications.",
            ["Windows"] = "Security events: 4624/4625/4688/4720/1102 and provider/channel context.",
            ["Linux"] = "Auth/system events: sshd, sudo, kernel link state, systemd service lifecycle."
        };

    public async Task<LogAiInsightDto> AnalyzeAsync(
        LogAiAnalyzeInputDto input,
        CancellationToken cancellationToken = default)
    {
        var playbookInsight = AnalyzeByPlaybook(input);
        var fallbackInsight = AnalyzeHeuristically(input);
        var baselineInsight = ChooseByConfidence(playbookInsight, fallbackInsight);

        var options = optionsAccessor.Value;
        if (!options.Enabled)
        {
            return baselineInsight;
        }

        if (baselineInsight.Confidence >= 0.96)
        {
            return baselineInsight;
        }

        if (!options.Provider.Equals("openai-compatible", StringComparison.OrdinalIgnoreCase)
            && !options.Provider.Equals("hybrid", StringComparison.OrdinalIgnoreCase))
        {
            return baselineInsight;
        }

        var modelResult = await TryAnalyzeByModelAsync(input, options, cancellationToken);
        if (modelResult is null)
        {
            return baselineInsight;
        }

        return modelResult.Confidence >= baselineInsight.Confidence + 0.05
            ? modelResult
            : baselineInsight with
            {
                Model = $"{baselineInsight.Model}+{modelResult.Model}",
                Summary = string.IsNullOrWhiteSpace(baselineInsight.Summary) ? modelResult.Summary : baselineInsight.Summary
            };
    }

    private static LogAiInsightDto AnalyzeByPlaybook(LogAiAnalyzeInputDto input)
    {
        var templateSet = GetTemplateSet(input.Vendor);
        if (templateSet is null)
        {
            return new LogAiInsightDto("unknown", string.Empty, string.Empty, 0.0, "playbook-none");
        }

        var result = MatchTemplate(templateSet, input.EventCode);
        if (result is null)
        {
            return new LogAiInsightDto("unknown", string.Empty, string.Empty, 0.0, "playbook-none");
        }

        return ToInsight(result, input, $"playbook-{NormalizeVendor(input.Vendor)}-v2");
    }

    private async Task<LogAiInsightDto?> TryAnalyzeByModelAsync(
        LogAiAnalyzeInputDto input,
        LogAiOptions options,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.Endpoint))
        {
            return null;
        }

        try
        {
            var client = httpClientFactory.CreateClient("logs-ai");
            var request = new HttpRequestMessage(HttpMethod.Post, options.Endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

            var prompt = BuildPrompt(input);
            var payload = new
            {
                model = options.Model,
                temperature = options.Temperature,
                max_tokens = options.MaxTokens,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = "You are a SOC/NOC network log analyst. Return strict JSON only." },
                    new { role = "user", content = prompt }
                }
            };

            request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("AI model response status {StatusCode}", response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var envelope = JsonDocument.Parse(body);
            var content = envelope.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            using var parsed = JsonDocument.Parse(content);
            var root = parsed.RootElement;

            var category = root.TryGetProperty("category", out var categoryElement)
                ? categoryElement.GetString() ?? "unknown"
                : "unknown";
            var summary = root.TryGetProperty("summary", out var summaryElement)
                ? summaryElement.GetString() ?? input.Message
                : input.Message;
            var recommendation = root.TryGetProperty("recommended_action", out var recommendationElement)
                ? recommendationElement.GetString() ?? "Review event in the device and topology context."
                : "Review event in the device and topology context.";
            var confidence = root.TryGetProperty("confidence", out var confidenceElement) && confidenceElement.TryGetDouble(out var value)
                ? Math.Clamp(value, 0.1, 1.0)
                : 0.64;

            return new LogAiInsightDto(
                category,
                summary,
                recommendation,
                confidence,
                $"ai:{options.Model}");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "AI provider unavailable, fallback to local analyzer");
            return null;
        }
    }

    private static string BuildPrompt(LogAiAnalyzeInputDto input)
    {
        var knowledge = BuildVendorKnowledge(input.Vendor);
        return $"""
        Analyze a network/security log and return strict JSON with fields:
        category (string),
        summary (string),
        recommended_action (string),
        confidence (number 0..1).

        Vendor context:
        {knowledge}

        Event context:
        source: {input.Source}
        vendor: {input.Vendor}
        parser: {input.Parser}
        event_code: {input.EventCode}
        severity: {input.Severity}
        hostname: {input.Hostname ?? "N/A"}
        device_ip: {input.DeviceIp ?? "N/A"}
        message: {input.Message}

        Keep output short, operational, and focused on root-cause triage.
        """;
    }

    private static LogAiInsightDto AnalyzeHeuristically(LogAiAnalyzeInputDto input)
    {
        var signal = $"{input.EventCode} {input.Parser} {input.Message}".ToUpperInvariant();
        var category = "system";
        var recommendation = "Review event details, related devices and dependency graph impact.";
        var confidence = 0.56;

        if (ContainsAny(signal, "DENY", "DROP", "THREAT", "MALWARE", "ACL", "INTRUSION", "ATTACK", "RT_FLOW_SESSION_DENY", "EVENTLOG:1102"))
        {
            category = "security";
            recommendation = "Validate policy hit, source/destination context and possible incident timeline.";
            confidence = 0.84;
        }
        else if (ContainsAny(signal, "BGP", "OSPF", "BFD", "ROUTE", "RPD_", "VRF", "RIB"))
        {
            category = "routing";
            recommendation = "Check neighbor state, route convergence and control-plane policy/timer consistency.";
            confidence = 0.81;
        }
        else if (ContainsAny(signal, "VPN", "IPSEC", "IKE", "TUNNEL", "GLOBALPROTECT"))
        {
            category = "vpn";
            recommendation = "Verify tunnel phase negotiation, crypto profile and peer availability.";
            confidence = 0.83;
        }
        else if (ContainsAny(signal, "INTERFACE", "LINK", "UPDOWN", "FLAP", "CRC", "PORT", "IF_STATE", "IFNET"))
        {
            category = "network-connectivity";
            recommendation = "Check physical path, optics, counters and peer-side state.";
            confidence = 0.79;
        }
        else if (ContainsAny(signal, "4625", "LOGIN_FAILED", "AUTH", "AAA", "RADIUS", "TACACS", "SSHD:FAILED_PASSWORD"))
        {
            category = "authentication";
            recommendation = "Check auth backend health, user context and suspicious login frequency.";
            confidence = 0.80;
        }
        else if (ContainsAny(signal, "CONFIG", "COMMIT", "SYS:CONFIG_I"))
        {
            category = "configuration";
            recommendation = "Correlate event with approved change and config diff.";
            confidence = 0.74;
        }
        else if (ContainsAny(signal, "CPU", "MEMORY", "LATENCY", "UTILIZATION", "QUEUE"))
        {
            category = "performance";
            recommendation = "Inspect resource utilization trend and traffic peak correlation.";
            confidence = 0.73;
        }

        var summary = $"{input.Vendor}/{input.Parser}/{input.EventCode}: {Truncate(input.Message, 220)}";

        return new LogAiInsightDto(
            category,
            summary,
            recommendation,
            confidence,
            "heuristic-v3");
    }

    private static LogAiInsightDto ChooseByConfidence(LogAiInsightDto left, LogAiInsightDto right)
    {
        return left.Confidence >= right.Confidence ? left : right;
    }

    private static InsightTemplate? MatchTemplate(IReadOnlyDictionary<string, InsightTemplate> templates, string eventCode)
    {
        if (templates.TryGetValue(eventCode, out var exact))
        {
            return exact;
        }

        foreach (var (key, template) in templates)
        {
            if (eventCode.StartsWith(key, StringComparison.OrdinalIgnoreCase)
                || key.StartsWith(eventCode, StringComparison.OrdinalIgnoreCase)
                || eventCode.Contains(key, StringComparison.OrdinalIgnoreCase)
                || key.Contains(eventCode, StringComparison.OrdinalIgnoreCase))
            {
                return template;
            }
        }

        return null;
    }

    private static LogAiInsightDto ToInsight(InsightTemplate template, LogAiAnalyzeInputDto input, string model)
    {
        var summary = $"{template.Summary}: {Truncate(input.Message, 180)}";
        return new LogAiInsightDto(
            template.Category,
            summary,
            template.Action,
            template.Confidence,
            model);
    }

    private static IReadOnlyDictionary<string, InsightTemplate>? GetTemplateSet(string vendor)
    {
        return vendor.Trim() switch
        {
            var v when v.Equals("Cisco", StringComparison.OrdinalIgnoreCase) => CiscoTemplates,
            var v when v.Equals("Huawei", StringComparison.OrdinalIgnoreCase) => HuaweiTemplates,
            var v when v.Equals("Fortinet", StringComparison.OrdinalIgnoreCase) => FortinetTemplates,
            var v when v.Equals("Palo Alto", StringComparison.OrdinalIgnoreCase) => PaloTemplates,
            var v when v.Equals("Juniper", StringComparison.OrdinalIgnoreCase) => JuniperTemplates,
            var v when v.Equals("MikroTik", StringComparison.OrdinalIgnoreCase) => MikroTikTemplates,
            var v when v.Equals("Linux", StringComparison.OrdinalIgnoreCase) => LinuxTemplates,
            var v when v.Equals("Windows", StringComparison.OrdinalIgnoreCase) => WindowsTemplates,
            _ => null
        };
    }

    private static string BuildVendorKnowledge(string vendor)
    {
        if (VendorKnowledge.TryGetValue(vendor.Trim(), out var knowledge))
        {
            return knowledge;
        }

        return "Use generic NOC/SOC interpretation with routing/security/interface/authentication dimensions.";
    }

    private static string NormalizeVendor(string vendor)
    {
        if (string.IsNullOrWhiteSpace(vendor))
        {
            return "generic";
        }

        var normalized = vendor.ToLowerInvariant();
        return normalized
            .Replace(" ", "-", StringComparison.Ordinal)
            .Replace("_", "-", StringComparison.Ordinal);
    }

    private static bool ContainsAny(string value, params string[] parts)
    {
        return parts.Any(value.Contains);
    }

    private static string Truncate(string value, int length)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= length)
        {
            return value;
        }

        return $"{value[..length]}...";
    }

    private sealed record InsightTemplate(string Category, string Summary, string Action, double Confidence);
}
