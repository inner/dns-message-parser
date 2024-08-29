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
        var questionCount = (udpPacket[4] << 8) | udpPacket[5];
        Console.WriteLine($"Number of dns questions will be processed: {questionCount}");

        for (var i = 0; i < questionCount; i++)
        {
            var domainName = ParseDomainName(udpPacket, ref offset);

            offset++; // Move past the null byte or pointer

            var dnsTypeValue = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;
            var dnsType = (DnsType)dnsTypeValue;

            var dnsClassValue = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;
            var dnsClass = (DnsClass)dnsClassValue;

            var dnsQuestionItem = new DnsQuestionItem(domainName, dnsType, dnsClass);
            Console.WriteLine(dnsQuestionItem);
            questions.Add(dnsQuestionItem);
        }

        return questions;
    }
    
    private static string ParseDomainName(byte[] udpPacket, ref int offset)
    {
        var domainNameParts = new List<string>();
        bool jumped = false;
        int originalOffset = offset;

        while (offset < udpPacket.Length)
        {
            byte length = udpPacket[offset];

            // Check if it's a pointer
            if ((length & 0xC0) == 0xC0)
            {
                // Pointer detected, read the offset
                if (offset + 1 >= udpPacket.Length)
                    throw new ArgumentOutOfRangeException(nameof(udpPacket), "Pointer offset exceeds packet length.");

                int pointerOffset = ((length & 0x3F) << 8) | udpPacket[offset + 1];
                offset += 2;

                if (!jumped)
                {
                    originalOffset = offset;
                }

                offset = pointerOffset;
                jumped = true;
            }
            else
            {
                offset++;
                if (length == 0)
                    break;

                if (offset + length > udpPacket.Length)
                    throw new ArgumentOutOfRangeException(nameof(udpPacket), "Invalid domain name length, exceeds packet boundary.");

                domainNameParts.Add(Encoding.ASCII.GetString(udpPacket, offset, length));
                offset += length;
            }
        }

        if (!jumped)
        {
            offset = originalOffset;
        }

        return string.Join(".", domainNameParts);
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