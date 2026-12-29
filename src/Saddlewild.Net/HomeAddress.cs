using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
namespace Saddlewild.Net;

/// <summary>This computer's own addresses, asked of the computer and nobody else.</summary>
public static class HomeAddress
{
    /// <summary>The address others on the home network use, or null without a network.</summary>
    public static IPAddress? Local() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).Select(n => n.GetIPProperties())
        .OrderByDescending(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))          // the one that leads to the router
        .SelectMany(p => p.UnicastAddresses).Select(a => a.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) && a.GetAddressBytes() is not [169, 254, ..]);

    /// <summary>Whether friends elsewhere could reach it. False for home networks, and for providers that put many homes behind one address.</summary>
    public static bool IsPublic(IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork && a.GetAddressBytes() is not ([0 or 10 or 127 or >= 224, ..] or [100, >= 64 and < 128, ..] or [169, 254, ..] or [172, >= 16 and < 32, ..] or [192, 168, ..]);
}
