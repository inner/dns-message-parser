using System.Text;

namespace codecrafters_dns_server;

public static class Extensions
{
    public static string ReadDomainName(this byte[] udpPacket, ref int position)
    {
        var domainName = new StringBuilder();

        while (udpPacket[position] != 0)
        {
            int labelLength = udpPacket[position];
            position++;
        
            // check if compressed
            if ((labelLength & 0xC0) == 0xC0)
            {
                // Handle the offset, which is encoded using the lower 14 bits
                var offset = ((labelLength & 0x3F) << 8) | udpPacket[position];
                position++;

                // Recursively resolve the compressed domain name
                return ReadDomainName(udpPacket, ref offset);
            }

            // Read the domain name label and append it to the string
            domainName.Append(Encoding.UTF8.GetString(udpPacket, position, labelLength));
            position += labelLength;

            if (udpPacket[position] != 0)
            {
                domainName.Append('.');
            }
        }

        position++;
        return domainName.ToString();
    }
}