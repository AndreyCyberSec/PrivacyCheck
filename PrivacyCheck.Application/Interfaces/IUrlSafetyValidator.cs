using System.Net;
using System.Net.Sockets;

namespace PrivacyCheck.Application.Interfaces;

public interface IUrlSafetyValidator
{
    Task EnsureAllowedAsync(string url, CancellationToken cancellationToken = default);
}
