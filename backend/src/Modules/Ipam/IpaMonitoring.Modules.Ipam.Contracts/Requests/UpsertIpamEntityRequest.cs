using System.Text.Json;

namespace IpaMonitoring.Modules.Ipam.Contracts.Requests;

public sealed record UpsertIpamEntityRequest(string Resource, JsonElement Data);
