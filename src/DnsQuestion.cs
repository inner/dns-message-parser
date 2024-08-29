using System.Text;

namespace codecrafters_dns_server;

public record DnsQuestionItem(string DomainName, DnsType DnsType, DnsClass DnsClass);

public class DnsQuestion(byte[] udpPacket) : DnsAnswer
{
    public IList<DnsQuestionItem> DnsQuestions => ParseDnsQuestions(udpPacket);

    public void AddDnsQuestion(DnsQuestionItem dnsQuestionItem)
    {
        DnsQuestions.Add(dnsQuestionItem);
    }

    private static IList<DnsQuestionItem> ParseDnsQuestions(byte[] udpPacket)
    {
        var questions = new List<DnsQuestionItem>();
        var offset = 12;
        // Read Question Count from bytes 4-5 of the header (big-endian)
        int questionCount = (udpPacket[4] << 8) | udpPacket[5];

        for (int i = 0; i < questionCount; i++)
        {
            // Parse QNAME
            var domainName = new StringBuilder();
            while (udpPacket[offset] != 0)
            {
                int length = udpPacket[offset];
                offset++;
                domainName.Append(Encoding.ASCII.GetString(udpPacket, offset, length));
                offset += length;
                if (udpPacket[offset] != 0)
                {
                    domainName.Append(".");
                }
            }
            offset++; // Move past the null byte at the end of QNAME

            // Parse QTYPE
            ushort qtype = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;

            // Parse QCLASS
            ushort qclass = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;

            Console.WriteLine($"Domain Name: {domainName}, Type: {qtype}, Class: {qclass}");
        }

        return questions;
    }

    protected byte[] GetDnsQuestionBytes()
    {
        using var stream = new MemoryStream();

        foreach (var dnsQuestionItem in DnsQuestions)
        {
            var domainNameBytes = GetDomainNameBytes(dnsQuestionItem.DomainName);

            var dnsTypeBytes = BitConverter.GetBytes((ushort)dnsQuestionItem.DnsType);
            var dnsClassBytes = BitConverter.GetBytes((ushort)dnsQuestionItem.DnsClass);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(dnsTypeBytes);
                Array.Reverse(dnsClassBytes);
            }

            stream.Write(domainNameBytes, 0, domainNameBytes.Length);
            stream.Write(dnsTypeBytes, 0, dnsTypeBytes.Length);
            stream.Write(dnsClassBytes, 0, dnsClassBytes.Length);
        }

        return stream.ToArray();
    }
}