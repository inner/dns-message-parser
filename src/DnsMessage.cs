using System.Text;

namespace codecrafters_dns_server;

public class DnsHeader(byte[] udpPacket)
{
    private ushort Id { get; } = (ushort)((udpPacket[0] << 8) | udpPacket[1]);
    private bool IsQuery { get; set; } = (udpPacket[2] & 0x80) == 0;
    private int OpCode { get; } = (udpPacket[2] >> 3) & 0xF;
    private bool AuthoritativeAnswer { get; } = (udpPacket[2] & 0x4) == 1;
    private bool Truncation { get; } = (udpPacket[2] & 0x2) == 1;
    private bool RecursionDesired { get; } = (udpPacket[2] & 0x1) == 1;
    private bool RecursionAvailable { get; } = (udpPacket[3] & 0x80) == 1;
    private int ResponseCode { get; } = udpPacket[3] & 0xF;
    private int QuestionCount { get; } = (ushort)((udpPacket[4] << 8) | udpPacket[5]);
    private int AnswerRecordCount { get; } = (ushort)((udpPacket[6] << 8) | udpPacket[7]);
    private int AuthorityRecordCount { get; } = (ushort)((udpPacket[8] << 8) | udpPacket[9]);
    private int AdditionalRecordCount { get; } = (ushort)((udpPacket[10] << 8) | udpPacket[11]);

    public byte[] GetHeaderResponse()
    {
        var response = new byte[12];

        response[0] = (byte)(Id >> 8);
        response[1] = (byte)(Id & 0xFF);

        IsQuery = false;

        response[2] = (byte)((IsQuery ? 0 : 1) << 7 | (OpCode & 0xF) << 3 |
                             (AuthoritativeAnswer ? 1 : 0) << 2 |
                             (Truncation ? 1 : 0) << 1 | (RecursionDesired ? 1 : 0));
        response[3] =
            (byte)((RecursionAvailable ? 1 : 0) << 7 | (ResponseCode & 0xF));

        response[4] = (byte)(QuestionCount >> 8);
        response[5] = (byte)(QuestionCount & 0xFF);
        response[6] = (byte)(AnswerRecordCount >> 8);
        response[7] = (byte)(AnswerRecordCount & 0xFF);
        response[8] = (byte)(AuthorityRecordCount >> 8);
        response[9] = (byte)(AuthorityRecordCount & 0xFF);
        response[10] = (byte)(AdditionalRecordCount >> 8);
        response[11] = (byte)(AdditionalRecordCount & 0xFF);

        return response;
    }

    public sealed override string ToString()
    {
        return $"DnsHeader:\n" +
               $"  Id: {Id}\n" +
               $"  IsQuery: {IsQuery}\n" +
               $"  OpCode: {OpCode}\n" +
               $"  AuthoritativeAnswer: {AuthoritativeAnswer}\n" +
               $"  Truncation: {Truncation}\n" +
               $"  RecursionDesired: {RecursionDesired}\n" +
               $"  RecursionAvailable: {RecursionAvailable}\n" +
               $"  ResponseCode: {ResponseCode}\n" +
               $"  QuestionCount: {QuestionCount}\n" +
               $"  AnswerRecordCount: {AnswerRecordCount}\n" +
               $"  AuthorityRecordCount: {AuthorityRecordCount}\n" +
               $"  AdditionalRecordCount: {AdditionalRecordCount}";
    }
}

public class DnsQuestion(byte[] udpPacket)
{
    private const int DnsQuestionSectionStartIndex = 12;
    private string Label => GetLabel(udpPacket);

    private string GetLabel(byte[] udpPacketBytes)
    {
        var labels = new List<string>();
        var startIndex = DnsQuestionSectionStartIndex;

        while (true)
        {
            if (udpPacketBytes[startIndex] == 0)
            {
                break;
            }

            int length = udpPacketBytes[startIndex];
            var labelStartIndex = startIndex + 1;
            labels.Add(Encoding.ASCII.GetString(udpPacketBytes, labelStartIndex, length));
            startIndex = labelStartIndex + length;
        }

        var domain = string.Join(".", labels);
        var bytes = ConvertDomainToBytes(domain);
        bytes.PrintBytesAsHex();

        return domain;
    }

    private static byte[] ConvertDomainToBytes(string domain)
    {
        // Split the domain by dots
        var parts = domain.Split('.');
        // Use a MemoryStream to build the byte array dynamically
        using var stream = new MemoryStream();
        foreach (var part in parts)
        {
            // Write the length of the part as a single byte
            stream.WriteByte((byte)part.Length);
            // Write the ASCII bytes of the part
            var partBytes = Encoding.ASCII.GetBytes(part);
            stream.Write(partBytes, 0, partBytes.Length);
        }

        // Write the null byte at the end
        stream.WriteByte(0);

        // Return the byte array
        return stream.ToArray();
    }

    public override string ToString()
    {
        return "DnsQuestion:\n" +
               $"  Label: {Label}\n";
    }
}

public class DnsMessage(byte[] udpPacket)
{
    public DnsHeader DnsHeader { get; } = new(udpPacket);
    public DnsQuestion DnsQuestion { get; } = new(udpPacket);
}