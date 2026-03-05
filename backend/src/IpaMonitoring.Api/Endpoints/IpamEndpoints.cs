using IpaMonitoring.Modules.Ipam.Application.Dtos;
using IpaMonitoring.Modules.Ipam.Application.Interfaces;
using IpaMonitoring.Modules.Ipam.Contracts.Responses;

namespace IpaMonitoring.Api.Endpoints;

public static class IpamEndpoints
{
    public static RouteGroupBuilder MapIpamEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/ipam").WithTags("IPAM");

        group.MapGet("/snapshot", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var snapshot = await readService.GetSnapshotAsync(cancellationToken);
            return Results.Ok(ToSnapshotResponse(snapshot));
        });

        group.MapGet("/regions", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var regions = await readService.GetRegionsAsync(cancellationToken);
            return Results.Ok(regions.Select(ToRegionResponse).ToArray());
        });

        group.MapGet("/cables", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var cables = await readService.GetCablesAsync(cancellationToken);
            return Results.Ok(cables.Select(ToCableResponse).ToArray());
        });

        group.MapGet("/racks", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var racks = await readService.GetRacksAsync(cancellationToken);
            return Results.Ok(racks.Select(ToRackResponse).ToArray());
        });

        group.MapGet("/rentals", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var rentals = await readService.GetRentalsAsync(cancellationToken);
            return Results.Ok(rentals.Select(ToRentalResponse).ToArray());
        });

        group.MapGet("/devices", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var devices = await readService.GetDevicesAsync(cancellationToken);
            return Results.Ok(devices.Select(ToNetworkDeviceResponse).ToArray());
        });

        group.MapGet("/device-interfaces", async (Guid? deviceId, IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var interfaces = await readService.GetDeviceInterfacesAsync(deviceId, cancellationToken);
            return Results.Ok(interfaces.Select(ToDeviceInterfaceResponse).ToArray());
        });

        group.MapGet("/device-power", async (Guid? deviceId, IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var powerFeeds = await readService.GetDevicePowerFeedsAsync(deviceId, cancellationToken);
            return Results.Ok(powerFeeds.Select(ToDevicePowerFeedResponse).ToArray());
        });

        group.MapGet("/vrfs", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var vrfs = await readService.GetVrfsAsync(cancellationToken);
            return Results.Ok(vrfs.Select(ToVrfResponse).ToArray());
        });

        group.MapGet("/vlans", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var vlans = await readService.GetVlansAsync(cancellationToken);
            return Results.Ok(vlans.Select(ToVlanResponse).ToArray());
        });

        group.MapGet("/prefixes", async (Guid? vrfId, IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var prefixes = await readService.GetPrefixesAsync(vrfId, cancellationToken);
            return Results.Ok(prefixes.Select(ToPrefixResponse).ToArray());
        });

        group.MapGet("/ips", async (Guid? prefixId, Guid? vrfId, IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var ipAddresses = await readService.GetIpAddressesAsync(prefixId, vrfId, cancellationToken);
            return Results.Ok(ipAddresses.Select(ToIpAddressResponse).ToArray());
        });

        group.MapGet("/vpn", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var vpns = await readService.GetVpnConnectionsAsync(cancellationToken);
            return Results.Ok(vpns.Select(ToVpnResponse).ToArray());
        });

        group.MapGet("/wifi", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var wifiNetworks = await readService.GetWifiNetworksAsync(cancellationToken);
            return Results.Ok(wifiNetworks.Select(ToWifiResponse).ToArray());
        });

        group.MapGet("/providers", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var providers = await readService.GetProvidersAsync(cancellationToken);
            return Results.Ok(providers.Select(ToProviderResponse).ToArray());
        });

        group.MapGet("/vms", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var vms = await readService.GetVirtualMachinesAsync(cancellationToken);
            return Results.Ok(vms.Select(ToVirtualMachineResponse).ToArray());
        });

        group.MapGet("/segments", async (IIpamReadService readService, CancellationToken cancellationToken) =>
        {
            var segments = await readService.GetSegmentsAsync(cancellationToken);
            return Results.Ok(segments.Select(ToNetworkSegmentResponse).ToArray());
        });

        return group;
    }

    private static IpamSnapshotResponse ToSnapshotResponse(IpamSnapshotDto snapshot)
    {
        return new IpamSnapshotResponse(
            snapshot.Regions.Select(ToRegionResponse).ToArray(),
            snapshot.Cables.Select(ToCableResponse).ToArray(),
            snapshot.Racks.Select(ToRackResponse).ToArray(),
            snapshot.Rentals.Select(ToRentalResponse).ToArray(),
            snapshot.Devices.Select(ToNetworkDeviceResponse).ToArray(),
            snapshot.DeviceInterfaces.Select(ToDeviceInterfaceResponse).ToArray(),
            snapshot.DevicePowerFeeds.Select(ToDevicePowerFeedResponse).ToArray(),
            snapshot.Prefixes.Select(ToPrefixResponse).ToArray(),
            snapshot.IpAddresses.Select(ToIpAddressResponse).ToArray(),
            snapshot.VpnConnections.Select(ToVpnResponse).ToArray(),
            snapshot.WifiNetworks.Select(ToWifiResponse).ToArray(),
            snapshot.Vlans.Select(ToVlanResponse).ToArray(),
            snapshot.Vrfs.Select(ToVrfResponse).ToArray(),
            snapshot.Providers.Select(ToProviderResponse).ToArray(),
            snapshot.VirtualMachines.Select(ToVirtualMachineResponse).ToArray(),
            snapshot.Segments.Select(ToNetworkSegmentResponse).ToArray());
    }

    private static RegionResponse ToRegionResponse(RegionDto region)
    {
        return new RegionResponse(
            region.Id,
            region.Name,
            region.Code,
            region.Country,
            region.City,
            region.Address,
            region.ParentRegionId,
            region.ParentRegionName);
    }

    private static CableResponse ToCableResponse(CableDto cable)
    {
        return new CableResponse(
            cable.Id,
            cable.Label,
            cable.SourceDevice,
            cable.SourcePort,
            cable.TargetDevice,
            cable.TargetPort,
            cable.Medium,
            cable.LengthMeters,
            cable.Status);
    }

    private static RackResponse ToRackResponse(RackDto rack)
    {
        return new RackResponse(
            rack.Id,
            rack.Name,
            rack.RegionId,
            rack.RegionName,
            rack.Row,
            rack.CapacityUnits,
            rack.OccupiedUnits,
            rack.FreeUnits);
    }

    private static RentalServiceResponse ToRentalResponse(RentalServiceDto rental)
    {
        return new RentalServiceResponse(
            rental.Id,
            rental.ServiceName,
            rental.ProviderId,
            rental.ProviderName,
            rental.RegionId,
            rental.RegionName,
            rental.ContractNumber,
            rental.MonthlyCost,
            rental.Currency,
            rental.ContractDueDate);
    }

    private static NetworkDeviceResponse ToNetworkDeviceResponse(NetworkDeviceDto device)
    {
        return new NetworkDeviceResponse(
            device.Id,
            device.Name,
            device.Category,
            device.Vendor,
            device.Model,
            device.RegionId,
            device.RegionName,
            device.RackId,
            device.RackName,
            device.ManagementIp,
            device.Status);
    }

    private static DeviceInterfaceResponse ToDeviceInterfaceResponse(DeviceInterfaceDto deviceInterface)
    {
        return new DeviceInterfaceResponse(
            deviceInterface.Id,
            deviceInterface.DeviceId,
            deviceInterface.DeviceName,
            deviceInterface.Name,
            deviceInterface.InterfaceType,
            deviceInterface.SpeedMbps,
            deviceInterface.IsUp,
            deviceInterface.ConnectedTo);
    }

    private static DevicePowerFeedResponse ToDevicePowerFeedResponse(DevicePowerFeedDto powerFeed)
    {
        return new DevicePowerFeedResponse(
            powerFeed.Id,
            powerFeed.DeviceId,
            powerFeed.DeviceName,
            powerFeed.FeedName,
            powerFeed.Source,
            powerFeed.Voltage,
            powerFeed.PowerWatts,
            powerFeed.IsRedundant);
    }

    private static NetworkSegmentResponse ToNetworkSegmentResponse(NetworkSegmentDto segment)
    {
        return new NetworkSegmentResponse(
            segment.Id,
            segment.Cidr,
            segment.Vrf,
            segment.Site,
            segment.Tenant,
            segment.UsedAddresses,
            segment.FreeAddresses,
            segment.TotalAddresses,
            segment.UtilizationPercent);
    }

    private static VrfResponse ToVrfResponse(VrfDto vrf)
    {
        return new VrfResponse(vrf.Id, vrf.Name, vrf.RouteDistinguisher, vrf.Description);
    }

    private static VlanResponse ToVlanResponse(VlanDto vlan)
    {
        return new VlanResponse(vlan.Id, vlan.Number, vlan.Name, vlan.Site, vlan.VrfId, vlan.VrfName, vlan.Description);
    }

    private static PrefixResponse ToPrefixResponse(PrefixDto prefix)
    {
        return new PrefixResponse(
            prefix.Id,
            prefix.Cidr,
            prefix.VrfId,
            prefix.VrfName,
            prefix.VlanId,
            prefix.VlanNumber,
            prefix.Site,
            prefix.Tenant,
            prefix.Status,
            prefix.UsedAddresses,
            prefix.FreeAddresses,
            prefix.TotalAddresses,
            prefix.UtilizationPercent);
    }

    private static IpAddressResponse ToIpAddressResponse(IpAddressDto ipAddress)
    {
        return new IpAddressResponse(
            ipAddress.Id,
            ipAddress.Address,
            ipAddress.PrefixId,
            ipAddress.PrefixCidr,
            ipAddress.VrfId,
            ipAddress.VrfName,
            ipAddress.Role,
            ipAddress.Status,
            ipAddress.DnsName,
            ipAddress.Description);
    }

    private static VpnConnectionResponse ToVpnResponse(VpnConnectionDto vpn)
    {
        return new VpnConnectionResponse(
            vpn.Id,
            vpn.Name,
            vpn.VpnType,
            vpn.LocalEndpoint,
            vpn.RemoteEndpoint,
            vpn.Status,
            vpn.RegionId,
            vpn.RegionName);
    }

    private static WifiNetworkResponse ToWifiResponse(WifiNetworkDto wifi)
    {
        return new WifiNetworkResponse(
            wifi.Id,
            wifi.Ssid,
            wifi.RegionId,
            wifi.RegionName,
            wifi.Security,
            wifi.VlanId,
            wifi.VlanNumber,
            wifi.Controller,
            wifi.CoverageZone);
    }

    private static ProviderResponse ToProviderResponse(ProviderDto provider)
    {
        return new ProviderResponse(provider.Id, provider.Name, provider.ServiceType, provider.ContactEmail, provider.Phone);
    }

    private static VirtualMachineResponse ToVirtualMachineResponse(VirtualMachineDto vm)
    {
        return new VirtualMachineResponse(
            vm.Id,
            vm.Name,
            vm.Cluster,
            vm.RegionId,
            vm.RegionName,
            vm.Cpu,
            vm.MemoryGb,
            vm.Status,
            vm.ProviderId,
            vm.ProviderName,
            vm.PrimaryIpId,
            vm.PrimaryIpAddress);
    }
}
