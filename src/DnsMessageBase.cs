using System.Text;

namespace codecrafters_dns_server;

public class DnsMessageBase
{
    protected static byte[] GetDomainNameBytes(string domainName)
    {
        var parts = domainName.Split('.');

        using var stream = new MemoryStream();
        foreach (var part in parts)
        {
            stream.WriteByte((byte)part.Length);
            var partBytes = Encoding.ASCII.GetBytes(part);
            stream.Write(partBytes, 0, partBytes.Length);
        }

        stream.WriteByte(0);
        return stream.ToArray();
    }
}