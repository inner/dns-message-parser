namespace codecrafters_dns_server;

public record DnsQuestionItem(string DomainName, DnsType DnsType, DnsClass DnsClass);

public class DnsQuestion : DnsAnswer
{
    public List<DnsQuestionItem> DnsQuestions { get; } = [];
    
    protected DnsQuestion(byte[] udpPacket)
        : base(udpPacket)
    {
        if (udpPacket.Length > 12)
        {
            DnsQuestions.AddRange(ParseDnsQuestions(udpPacket));
        }
    }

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
}