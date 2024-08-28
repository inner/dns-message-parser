namespace codecrafters_dns_server;

public class DnsMessage(byte[] udpPacket) : DnsHeader(udpPacket)
{
    public DnsMessage()
        : this(new byte[12])
    { }

    public byte[] GetBytes()
    {
        return GetHeaderBytes();
    }
}