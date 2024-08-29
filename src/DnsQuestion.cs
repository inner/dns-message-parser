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
            var domainNameParts = new List<string>();
            while (udpPacket[offset] != 0)
            {
                var domainNamePartLength = udpPacket[offset];
                if (domainNamePartLength == 0xC0)
                {
                    Console.WriteLine("0xC0");
                }
                offset++;
                domainNameParts.Add(Encoding.ASCII.GetString(udpPacket, offset, domainNamePartLength));
                offset += domainNamePartLength;
            }

            var domainName = string.Join(".", domainNameParts);
            Console.WriteLine($"Extracted domain name: {domainName}");
            offset++;

            var dnsTypeValue = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;
            var dnsType = (DnsType)dnsTypeValue;
            Console.WriteLine($"Extracted dns type: {dnsType}");

            var dnsClassValue = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;
            var dnsClass = (DnsClass)dnsClassValue;
            Console.WriteLine($"Extracted dns class: {dnsClass}");
            questions.Add(new DnsQuestionItem(domainName, dnsType, dnsClass));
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