using System.Text;

namespace codecrafters_dns_server;

public class DnsMessageBase
{
    protected static IList<string> GetDomainNameParts(byte[] udpPacket, int index = 12)
    {
        var labels = new List<string>();
        while (true)
        {
            if (udpPacket[index] == 0)
            {
                break;
            }

            int length = udpPacket[index];
            var labelStartIndex = index + 1;
            labels.Add(Encoding.ASCII.GetString(udpPacket, labelStartIndex, length));
            index = labelStartIndex + length;
        }
        
        return labels;
    }
}