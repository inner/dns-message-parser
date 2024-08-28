namespace codecrafters_dns_server;

public record DnsAnswerItem(string DomainName, DnsType DnsType, DnsClass DnsClass, int TimeToLive, string Data);

public class DnsAnswer : DnsMessageBase
{
    protected readonly IList<DnsAnswerItem> DnsAnswers = new List<DnsAnswerItem>();

    public void AddDnsAnswer(DnsAnswerItem dnsAnswerItem)
    {
        DnsAnswers.Add(dnsAnswerItem);
    }

    protected byte[] GetDnsAnswerBytes()
    {
        using var stream = new MemoryStream();

        foreach (var dnsAnswerItem in DnsAnswers)
        {
            var domainNameBytes = GetDomainNameBytes(dnsAnswerItem.DomainName);

            var dnsTypeBytes = BitConverter.GetBytes((ushort)dnsAnswerItem.DnsType);
            var dnsClassBytes = BitConverter.GetBytes((ushort)dnsAnswerItem.DnsClass);
            var ttlBytes = BitConverter.GetBytes(dnsAnswerItem.TimeToLive);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(dnsTypeBytes);
                Array.Reverse(dnsClassBytes);
                Array.Reverse(ttlBytes);
            }

            stream.Write(domainNameBytes, 0, domainNameBytes.Length);
            stream.Write(dnsTypeBytes, 0, dnsTypeBytes.Length);
            stream.Write(dnsClassBytes, 0, dnsClassBytes.Length);
            stream.Write(ttlBytes, 0, ttlBytes.Length);

            var ipAddressParts = dnsAnswerItem.Data.Split('.');
            var rdataBytes = new byte[4];
            for (var i = 0; i < 4; i++)
            {
                rdataBytes[i] = byte.Parse(ipAddressParts[i]);
            }

            var rdLengthBytes = BitConverter.GetBytes((ushort)rdataBytes.Length);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(rdLengthBytes);
            }

            stream.Write(rdLengthBytes, 0, rdLengthBytes.Length);
            stream.Write(rdataBytes, 0, rdataBytes.Length);
        }

        return stream.ToArray();
    }
}