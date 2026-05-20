using System.Text.Json;
using AegisVM.Core;
using AegisVM.Core.Serialization;

namespace AegisVM.Host;

public sealed class VirtualNetworkStore
{
    private readonly AegisPaths _paths;

    public VirtualNetworkStore(AegisPaths paths)
    {
        _paths = paths;
    }

    public async Task<IReadOnlyList<VirtualNetworkDefinition>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        var path = GetPath();
        if (!File.Exists(path))
        {
            var defaults = CreateDefaults();
            await SaveAsync(defaults, cancellationToken);
            return defaults;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<VirtualNetworkDefinition>>(stream, AegisJson.Options, cancellationToken)
            ?? CreateDefaults();
    }

    public async Task SaveAsync(IReadOnlyList<VirtualNetworkDefinition> networks, CancellationToken cancellationToken = default)
    {
        _paths.EnsureCreated();
        await using var stream = File.Create(GetPath());
        await JsonSerializer.SerializeAsync(stream, networks, AegisJson.Options, cancellationToken);
    }

    private string GetPath() => Path.Combine(_paths.NetworkDirectory, "networks.json");

    private static List<VirtualNetworkDefinition> CreateDefaults()
    {
        return
        [
            new VirtualNetworkDefinition
            {
                Name = "Default NAT",
                Kind = VirtualNetworkKind.Nat,
                IsDefault = true,
                SubnetCidr = "10.0.2.0/24",
                HostBindAddress = "127.0.0.1",
                Notes = "QEMU user-mode NAT. DHCP/DNS are provided by QEMU. Port forwarding is supported."
            },
            new VirtualNetworkDefinition
            {
                Name = "Host Only",
                Kind = VirtualNetworkKind.HostOnly,
                SubnetCidr = "10.88.0.0/24",
                Notes = "Research profile. Requires future TAP/host adapter provisioning before QEMU launch."
            },
            new VirtualNetworkDefinition
            {
                Name = "Bridged",
                Kind = VirtualNetworkKind.Bridged,
                SubnetCidr = "external",
                Notes = "Research profile. Requires future bridge/TAP adapter setup and explicit host adapter selection."
            },
            new VirtualNetworkDefinition
            {
                Name = "Isolated Lab",
                Kind = VirtualNetworkKind.IsolatedLab,
                SubnetCidr = "10.77.0.0/24",
                DnsEnabled = false,
                Notes = "Research profile for future isolated lab networks. Not launchable through QEMU backend yet."
            }
        ];
    }
}
