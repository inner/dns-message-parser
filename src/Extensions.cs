using System.Text;

namespace codecrafters_dns_server;

public static class Extensions
{
    public static int QuestionSectionSkippedPosition(this byte[] udpPacket, int initialPositionOffset = 12)
    {
        if (initialPositionOffset >= udpPacket.Length)
        {
            return initialPositionOffset;
        }

        // Skip the domain name (variable length)
        while (udpPacket[initialPositionOffset] != 0)
        {
            // Check if the domain name is compressed
            if ((udpPacket[initialPositionOffset] & 0xC0) == 0xC0)
            {
                // Skip the pointer (2 bytes total) and break
                initialPositionOffset += 2;
                break;
            }

            initialPositionOffset += udpPacket[initialPositionOffset] + 1;

            if (initialPositionOffset >= udpPacket.Length)
            {
                throw new IndexOutOfRangeException("Domain name parsing went out of bounds.");
            }
        }

        // Skip the null terminator of the domain name (0x00)
        initialPositionOffset++;
        if (initialPositionOffset + 4 > udpPacket.Length)
        {
            throw new IndexOutOfRangeException("Not enough data for type and class in the DNS question.");
        }

        // Skip query type (2 bytes) and class (2 bytes)
        return initialPositionOffset + 4;
    }
    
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