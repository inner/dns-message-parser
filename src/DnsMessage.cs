using System.Text;

namespace codecrafters_dns_server;

public class DnsMessage(byte[] udpPacket)
    : DnsHeader(udpPacket)
{
    public byte[] GetBytes()
    {
        return GetHeaderBytes();
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Packet Identifier: {PacketIdentifier}");
        sb.AppendLine($"Query Response: {QueryResponse}");
        sb.AppendLine($"Operation Code: {OperationCode}");
        sb.AppendLine($"Authoritative Answer: {AuthoritativeAnswer}");
        sb.AppendLine($"Truncation: {Truncation}");
        sb.AppendLine($"Recursion Desired: {RecursionDesired}");
        sb.AppendLine($"Recursion Available: {RecursionAvailable}");
        sb.AppendLine($"Response Code: {ResponseCode}");
        sb.AppendLine($"Question Count: {QuestionCount}");
        sb.AppendLine($"Answer Record Count: {AnswerRecordCount}");
        sb.AppendLine($"Authority Record Count: {AuthorityRecordCount}");
        sb.AppendLine($"Additional Record Count: {AdditionalRecordCount}");
        return sb.ToString();
    }
}