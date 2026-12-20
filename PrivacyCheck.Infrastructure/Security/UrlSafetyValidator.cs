using System.Net;
using System.Net.Sockets;
using PrivacyCheck.Application.Interfaces;

namespace PrivacyCheck.Infrastructure.Security;

public class UrlSafetyValidator : IUrlSafetyValidator
{
    public async Task EnsureAllowedAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("A URL informada e invalida.");

        if (uri.IsLoopback || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Enderecos locais nao sao permitidos.");

        var host = uri.Host;
        if (IPAddress.TryParse(host, out var ip))
        {
            if (IsBlocked(ip)) throw new ArgumentException("Endereco IP nao permitido para analise.");
            return;
        }

        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
        }
        catch
        {
            throw new ArgumentException("Nao foi possivel resolver o dominio informado.");
        }

        if (addresses.Length == 0) throw new ArgumentException("Nao foi possivel resolver o dominio informado.");
        if (addresses.Any(IsBlocked)) throw new ArgumentException("O dominio resolve para um endereco nao permitido.");
    }

    private static bool IsBlocked(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            if (b[0] == 10) return true;
            if (b[0] == 127) return true;
            if (b[0] == 0) return true;
            if (b[0] == 169 && b[1] == 254) return true;
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
            if (b[0] == 192 && b[1] == 168) return true;
            if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return true;
            if (b[0] == 192 && b[1] == 0 && b[2] == 0) return true;
            if (b[0] >= 224) return true;
            return false;
        }
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast) return true;
            var b = ip.GetAddressBytes();
            if ((b[0] & 0xFE) == 0xFC) return true;
            return b.All(x => x == 0) || (b[15] == 1 && b.Take(15).All(x => x == 0));
        }
        return true;
    }
}
