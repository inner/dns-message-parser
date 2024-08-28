using System.Text;

namespace codecrafters_dns_server;

public record DnsQuestionItem(string Name, DnsType DnsType, DnsClass DnsClass);

public class DnsQuestion
{
    protected readonly IList<DnsQuestionItem> DnsQuestions = new List<DnsQuestionItem>();

    public void AddDnsQuestion(DnsQuestionItem dnsQuestionItem)
    {
        DnsQuestions.Add(dnsQuestionItem);
    }

    protected byte[] GetDnsQuestionBytes()
    {
        using var stream = new MemoryStream();
        
        foreach (var dnsQuestionItem in DnsQuestions)
        {
            var nameBytes = GetDomainBytes(dnsQuestionItem.Name);

            var dnsTypeBytes = BitConverter.GetBytes((ushort)dnsQuestionItem.DnsType);
            var dnsClassBytes = BitConverter.GetBytes((ushort)dnsQuestionItem.DnsClass);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(dnsTypeBytes);
                Array.Reverse(dnsClassBytes);
            }

            stream.Write(nameBytes, 0, nameBytes.Length);
            stream.Write(dnsTypeBytes, 0, dnsTypeBytes.Length);
            stream.Write(dnsClassBytes, 0, dnsClassBytes.Length);
        }

        return stream.ToArray();
    }

    private static byte[] GetDomainBytes(string domain)
    {
        var parts = domain.Split('.');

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