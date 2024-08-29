namespace codecrafters_dns_server;

public class DnsMessage(byte[] udpPacket)
    : DnsHeader(udpPacket)
{
    public byte[] GetBytes()
    {
        return GetHeaderBytes();
    }
}