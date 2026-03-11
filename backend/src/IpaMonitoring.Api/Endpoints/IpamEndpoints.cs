using System.Security.Claims;
using IpaMonitoring.Modules.Ipam.Application.Dtos;
using IpaMonitoring.Modules.Ipam.Application.Interfaces;
using IpaMonitoring.Modules.Ipam.Contracts.Requests;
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

        group.MapGet("/change-journal", async (
            string? userLogin,
            int? take,
            IIpamReadService readService,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var entries = await readService.GetChangeJournalAsync(userLogin, take ?? 200, cancellationToken);
                return Results.Ok(entries.Select(ToChangeJournalResponse).ToArray());
            }
            catch (Exception exception)
            {
                var logger = loggerFactory.CreateLogger("IpamChangeJournal");
                logger.LogError(exception, "Failed to load IPAM change journal.");
                return Results.Ok(Array.Empty<ChangeJournalEntryResponse>());
            }
        });

        group.MapPost("/bulk-delete", async (
            BulkDeleteIpamRequest request,
            HttpContext httpContext,
            IIpamWriteService writeService,
            CancellationToken cancellationToken) =>
        {
            if (request.Ids is null || request.Ids.Count == 0)
            {
                return Results.BadRequest("Нужно передать хотя бы один идентификатор для удаления.");
            }

            var actor = ResolveActor(httpContext);
            var deleted = await writeService.BulkDeleteAsync(
                request.Resource,
                request.Ids,
                actor.Login,
                actor.FullName,
                cancellationToken);
            return Results.Ok(new BulkDeleteIpamResponse(request.Resource, deleted));
        });

        group.MapPost("/quick-add", async (
            QuickAddIpamRequest request,
            HttpContext httpContext,
            IIpamWriteService writeService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Resource))
            {
                return Results.BadRequest("Нужно указать ресурс для добавления.");
            }

            var actor = ResolveActor(httpContext);
            var createdId = await writeService.QuickAddAsync(
                request.Resource,
                actor.Login,
                actor.FullName,
                cancellationToken);
            return Results.Ok(new QuickAddIpamResponse(request.Resource, createdId));
        });

        group.MapPost("/entity", async (
            UpsertIpamEntityRequest request,
            HttpContext httpContext,
            IIpamWriteService writeService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Resource))
            {
                return Results.BadRequest(new UpsertIpamEntityResponse("", null, false, "Нужно указать ресурс."));
            }

            var actor = ResolveActor(httpContext);
            Guid? createdId;
            try
            {
                createdId = await writeService.CreateEntityAsync(
                    request.Resource,
                    request.Data,
                    actor.Login,
                    actor.FullName,
                    cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return Results.BadRequest(new UpsertIpamEntityResponse(request.Resource, null, false, exception.Message));
            }

            return createdId is not null
                ? Results.Ok(new UpsertIpamEntityResponse(request.Resource, createdId, true, "Элемент добавлен."))
                : Results.BadRequest(new UpsertIpamEntityResponse(request.Resource, null, false, "Не удалось добавить элемент."));
        });

        group.MapPut("/entity/{id:guid}", async (
            Guid id,
            UpsertIpamEntityRequest request,
            HttpContext httpContext,
            IIpamWriteService writeService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Resource))
            {
                return Results.BadRequest(new UpsertIpamEntityResponse("", null, false, "Нужно указать ресурс."));
            }

            var actor = ResolveActor(httpContext);
            bool updated;
            try
            {
                updated = await writeService.UpdateEntityAsync(
                    request.Resource,
                    id,
                    request.Data,
                    actor.Login,
                    actor.FullName,
                    cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return Results.BadRequest(new UpsertIpamEntityResponse(request.Resource, id, false, exception.Message));
            }

            return updated
                ? Results.Ok(new UpsertIpamEntityResponse(request.Resource, id, true, "Элемент обновлен."))
                : Results.BadRequest(new UpsertIpamEntityResponse(request.Resource, id, false, "Не удалось обновить элемент."));
        });

        group.MapPost("/racks/{rackId:guid}/assign-device", async (
            Guid rackId,
            AssignRackDeviceRequest request,
            HttpContext httpContext,
            IIpamWriteService writeService,
            CancellationToken cancellationToken) =>
        {
            if (request.UnitStart <= 0 || request.UnitSize <= 0)
            {
                return Results.BadRequest(new RackDeviceActionResponse(false, null, "Номер юнита и размер должны быть больше нуля."));
            }

            var actor = ResolveActor(httpContext);
            var assigned = await writeService.AssignDeviceToRackAsync(
                rackId,
                request.DeviceId,
                request.UnitStart,
                request.UnitSize,
                actor.Login,
                actor.FullName,
                cancellationToken);

            return assigned
                ? Results.Ok(new RackDeviceActionResponse(true, request.DeviceId, "Устройство размещено в стойке."))
                : Results.BadRequest(new RackDeviceActionResponse(false, null, "Не удалось разместить устройство в выбранном слоте."));
        });

        group.MapPost("/racks/{rackId:guid}/create-device", async (
            Guid rackId,
            CreateRackDeviceRequest request,
            HttpContext httpContext,
            IIpamWriteService writeService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Category))
            {
                return Results.BadRequest(new RackDeviceActionResponse(false, null, "Имя и категория устройства обязательны."));
            }

            var actor = ResolveActor(httpContext);
            var createdId = await writeService.CreateDeviceInRackAsync(
                rackId,
                request.Name,
                request.Category,
                request.UnitStart,
                request.UnitSize,
                actor.Login,
                actor.FullName,
                cancellationToken);

            return createdId is not null
                ? Results.Ok(new RackDeviceActionResponse(true, createdId, "Устройство создано и размещено в стойке."))
                : Results.BadRequest(new RackDeviceActionResponse(false, null, "Не удалось создать устройство в выбранном слоте."));
        });

        return group;
    }

    private static (string Login, string FullName) ResolveActor(HttpContext httpContext)
    {
        var login = httpContext.User.FindFirstValue(ClaimTypes.Name)
            ?? httpContext.Request.Headers["X-User-Login"].FirstOrDefault();
        var fullName = httpContext.User.FindFirstValue("full_name")
            ?? httpContext.User.FindFirstValue(ClaimTypes.GivenName)
            ?? httpContext.Request.Headers["X-User-FullName"].FirstOrDefault();

        return (
            string.IsNullOrWhiteSpace(login) ? "netadmin" : login.Trim(),
            string.IsNullOrWhiteSpace(fullName) ? "Иван Орлов" : fullName.Trim());
    }

    private static ChangeJournalEntryResponse ToChangeJournalResponse(ChangeJournalEntryDto entry)
    {
        return new ChangeJournalEntryResponse(
            entry.Id,
            entry.HappenedAt,
            entry.UserLogin,
            entry.UserFullName,
            entry.Action,
            entry.Resource,
            entry.EntityId,
            entry.EntityName);
    }

    private static IpamSnapshotResponse ToSnapshotResponse(IpamSnapshotDto snapshot)
    {
        return new IpamSnapshotResponse(
            snapshot.Regions.Select(ToRegionResponse).ToArray(),
            snapshot.Datacenters.Select(ToDatacenterResponse).ToArray(),
            snapshot.Racks.Select(ToRackResponse).ToArray(),
            snapshot.Devices.Select(ToDeviceResponse).ToArray(),
            snapshot.Cables.Select(ToCableResponse).ToArray(),
            snapshot.DeviceInterfaces.Select(ToInterfaceResponse).ToArray(),
            snapshot.Prefixes.Select(ToPrefixResponse).ToArray(),
            snapshot.IpAddresses.Select(ToIpAddressResponse).ToArray(),
            snapshot.Vlans.Select(ToVlanResponse).ToArray(),
            snapshot.VpnTunnels.Select(ToVpnTunnelResponse).ToArray(),
            snapshot.CorporateVpns.Select(ToCorporateVpnResponse).ToArray(),
            snapshot.VirtualMachines.Select(ToVirtualMachineResponse).ToArray());
    }

    private static RegionResponse ToRegionResponse(RegionDto region)
    {
        return new RegionResponse(region.Id, region.Name, region.Description, region.DatacenterCount);
    }

    private static DatacenterResponse ToDatacenterResponse(DatacenterDto datacenter)
    {
        return new DatacenterResponse(
            datacenter.Id,
            datacenter.Name,
            datacenter.RegionId,
            datacenter.RegionName,
            datacenter.Address,
            datacenter.Description,
            datacenter.RackCount);
    }

    private static RackResponse ToRackResponse(RackDto rack)
    {
        return new RackResponse(
            rack.Id,
            rack.Name,
            rack.RegionId,
            rack.RegionName,
            rack.DatacenterId,
            rack.DatacenterName,
            rack.Identifier,
            rack.UnitCount,
            rack.DeviceCount,
            rack.Description);
    }

    private static NetworkDeviceResponse ToDeviceResponse(NetworkDeviceDto device)
    {
        return new NetworkDeviceResponse(
            device.Id,
            device.Name,
            device.RegionId,
            device.RegionName,
            device.DatacenterId,
            device.DatacenterName,
            device.RackId,
            device.RackName,
            device.RackUnitStart,
            device.RackUnitSize,
            device.Category,
            device.Description,
            device.InterfaceCount);
    }

    private static CableResponse ToCableResponse(CableDto cable)
    {
        return new CableResponse(
            cable.Id,
            cable.Name,
            cable.DeviceId,
            cable.DeviceName,
            cable.InterfaceId,
            cable.InterfaceName,
            cable.CableType,
            cable.Note);
    }

    private static DeviceInterfaceResponse ToInterfaceResponse(DeviceInterfaceDto deviceInterface)
    {
        return new DeviceInterfaceResponse(
            deviceInterface.Id,
            deviceInterface.Name,
            deviceInterface.DeviceId,
            deviceInterface.DeviceName,
            deviceInterface.InterfaceType,
            deviceInterface.CableId,
            deviceInterface.CableName,
            deviceInterface.Description);
    }

    private static PrefixResponse ToPrefixResponse(PrefixDto prefix)
    {
        return new PrefixResponse(
            prefix.Id,
            prefix.Prefix,
            prefix.ChildCount,
            prefix.RegionId,
            prefix.RegionName,
            prefix.DatacenterId,
            prefix.DatacenterName,
            prefix.Description);
    }

    private static IpAddressResponse ToIpAddressResponse(IpAddressDto ipAddress)
    {
        return new IpAddressResponse(
            ipAddress.Id,
            ipAddress.Address,
            ipAddress.PrefixId,
            ipAddress.Prefix,
            ipAddress.DnsName,
            ipAddress.Vrf,
            ipAddress.Service,
            ipAddress.Description);
    }

    private static VlanResponse ToVlanResponse(VlanDto vlan)
    {
        return new VlanResponse(
            vlan.Id,
            vlan.Number,
            vlan.Name,
            vlan.RegionId,
            vlan.RegionName,
            vlan.DatacenterId,
            vlan.DatacenterName,
            vlan.PrefixId,
            vlan.Prefix,
            vlan.Description);
    }

    private static VpnConnectionResponse ToVpnTunnelResponse(VpnConnectionDto tunnel)
    {
        return new VpnConnectionResponse(
            tunnel.Id,
            tunnel.Name,
            tunnel.DatacenterId,
            tunnel.DatacenterName,
            tunnel.DeviceId,
            tunnel.DeviceName,
            tunnel.VpnType,
            tunnel.Description);
    }

    private static CorporateVpnResponse ToCorporateVpnResponse(CorporateVpnDto corporateVpn)
    {
        return new CorporateVpnResponse(
            corporateVpn.Id,
            corporateVpn.Name,
            corporateVpn.VpnType,
            corporateVpn.DeviceCount,
            corporateVpn.DeviceIdsCsv,
            corporateVpn.DeviceNames);
    }

    private static VirtualMachineResponse ToVirtualMachineResponse(VirtualMachineDto virtualMachine)
    {
        return new VirtualMachineResponse(
            virtualMachine.Id,
            virtualMachine.Name,
            virtualMachine.RegionId,
            virtualMachine.RegionName,
            virtualMachine.DatacenterId,
            virtualMachine.DatacenterName,
            virtualMachine.ClusterName,
            virtualMachine.PrimaryIpAddress,
            virtualMachine.Cpu,
            virtualMachine.MemoryGb,
            virtualMachine.Status,
            virtualMachine.Description);
    }
}


