namespace codecrafters_dns_server;

public record DnsAnswerItem(string DomainName, DnsType DnsType, DnsClass DnsClass, uint TimeToLive, string Data);

public class DnsAnswer(byte[] udpPacket) : DnsMessageBase
{
    public readonly List<DnsAnswerItem> DnsAnswers = ParseDnsAnswers(udpPacket);

    public void AddDnsAnswer(DnsAnswerItem dnsAnswerItem)
    {
        DnsAnswers.Add(dnsAnswerItem);
    }

    protected byte[] GetDnsAnswerBytes()
    {
        using var stream = new MemoryStream();

        foreach (var dnsAnswerItem in DnsAnswers)
        {
            var domainNameBytes = dnsAnswerItem.DomainName.GetDomainNameBytes();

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
    
    static List<DnsAnswerItem> ParseDnsAnswers(byte[] udpPacket)
    {
        var dnsAnswers = new List<DnsAnswerItem>();
    
        var position = 12;
        position = udpPacket.QuestionSectionSkippedPosition(position);
        
        var answerCount = (udpPacket[6] << 8) | udpPacket[7];
        for (var i = 0; i < answerCount; i++)
        {
            // Read domain name (can be compressed)
            var domainName = udpPacket.ReadDomainName(ref position);

            // Read DNS Type (2 bytes)
            position += 2;
            // Read DNS Class (2 bytes)
            position += 2;
            // Read TTL (4 bytes)
            var ttl = (uint)((udpPacket[position] << 24) | (udpPacket[position + 1] << 16) |
                             (udpPacket[position + 2] << 8) | udpPacket[position + 3]);
            position += 4;

            // Read data length (2 bytes)
            var dataLength = (ushort)((udpPacket[position] << 8) | udpPacket[position + 1]);
            position += 2;

            var ipAddress =
                $"{udpPacket[position]}.{udpPacket[position + 1]}.{udpPacket[position + 2]}.{udpPacket[position + 3]}";

            dnsAnswers.Add(new DnsAnswerItem(domainName, DnsType.A, DnsClass.In, ttl, ipAddress));
            position += dataLength;
        }

        return dnsAnswers;
    }
}