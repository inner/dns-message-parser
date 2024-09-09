using System.Text;

namespace codecrafters_dns_server;

public record DnsQuestionItem(string DomainName, DnsType DnsType, DnsClass DnsClass);

public class DnsQuestion : DnsAnswer
{
    protected DnsQuestion(byte[] udpPacket)
        : base(udpPacket)
    {
        if (udpPacket.Length > 12)
        {
            DnsQuestions.AddRange(ParseDnsQuestions(udpPacket));
        }
    }

    public List<DnsQuestionItem> DnsQuestions { get; set; } = [];

    public void AddDnsQuestion(DnsQuestionItem dnsQuestionItem)
    {
        DnsQuestions.Add(dnsQuestionItem);
    }

    private static IList<DnsQuestionItem> ParseDnsQuestions(byte[] udpPacket)
    {
        var questions = new List<DnsQuestionItem>();
        var offset = 12;
        var questionCount = (udpPacket[4] << 8) | udpPacket[5];
        
        for (var i = 0; i < questionCount; i++)
        {
            var domainName = udpPacket.ReadDomainName(ref offset);
            var dnsTypeValue = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;
            var dnsType = (DnsType)dnsTypeValue;

            var dnsClassValue = (ushort)((udpPacket[offset] << 8) | udpPacket[offset + 1]);
            offset += 2;
            var dnsClass = (DnsClass)dnsClassValue;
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