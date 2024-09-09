namespace codecrafters_dns_server;

public class DnsHeader : DnsQuestion
{
    private readonly byte[] header;

    protected DnsHeader(byte[] udpPacket)
        : base(udpPacket)
    {
        if (udpPacket.Length == 0)
        {
            throw new ArgumentException();
        }
        
        header = new byte[12];
        Array.Copy(udpPacket, 0, header, 0, 12);
    }

    protected ushort PacketIdentifier => (ushort)((header[0] << 8) | header[1]);

    public bool QueryResponse
    {
        get => (header[2] & 0x80) != 0x00;
        set
        {
            if (value)
            {
                header[2] = (byte)(header[2] | 0x80);
            }
            else
            {
                header[2] = (byte)(header[2] & 0x7F);
            }
        }
    }

    protected int OperationCode => (byte)((header[2] & 0x78) >> 3);
    protected bool AuthoritativeAnswer => (header[2] & 0x04) != 0x00;
    protected bool Truncation => (byte)(header[2] & 0x02) != 0x00;
    protected bool RecursionDesired => (byte)(header[2] & 0x01) != 0x00;
    protected bool RecursionAvailable => false;
    protected int ResponseCode => (byte)(header[3] & 0x0F);
    public int QuestionCount => (ushort)DnsQuestions.Count;
    protected int AnswerRecordCount => (ushort)DnsAnswers.Count;
    protected int AuthorityRecordCount => 0;
    protected int AdditionalRecordCount => 0;

    protected byte[] GetHeaderBytes()
    {
        var headerBytes = new byte[12];

        headerBytes[0] = (byte)(PacketIdentifier >> 8);
        headerBytes[1] = (byte)(PacketIdentifier & 0xFF);

        headerBytes[2] = (byte)((QueryResponse ? 0 : 1) << 7 | (OperationCode & 0xF) << 3 |
                                (AuthoritativeAnswer ? 1 : 0) << 2 |
                                (Truncation ? 1 : 0) << 1 | (RecursionDesired ? 1 : 0));

        // Console.WriteLine(Convert.ToString(headerBytes[2], 2).PadLeft(8, '0'));

        headerBytes[3] = (byte)((RecursionAvailable ? 1 : 0) << 7 | (ResponseCode & 0xF));

        headerBytes[4] = (byte)(QuestionCount >> 8);
        headerBytes[5] = (byte)(QuestionCount & 0xFF);

        headerBytes[6] = (byte)(AnswerRecordCount >> 8);
        headerBytes[7] = (byte)(AnswerRecordCount & 0xFF);

        headerBytes[8] = (byte)(AuthorityRecordCount >> 8);
        headerBytes[9] = (byte)(AuthorityRecordCount & 0xFF);

        headerBytes[10] = (byte)(AdditionalRecordCount >> 8);
        headerBytes[11] = (byte)(AdditionalRecordCount & 0xFF);

        var dnsQuestionBytes = GetDnsQuestionBytes();
        var dnsAnswerBytes = GetDnsAnswerBytes();

        var totalSize = headerBytes.Length + dnsQuestionBytes.Length + dnsAnswerBytes.Length;
        var totalBytes = new byte[totalSize];

        Array.Copy(headerBytes, 0, totalBytes, 0, headerBytes.Length);

        if (dnsQuestionBytes.Length > 0)
        {
            Array.Copy(dnsQuestionBytes, 0, totalBytes, headerBytes.Length, dnsQuestionBytes.Length);
        }

        if (dnsAnswerBytes.Length > 0)
        {
            Array.Copy(dnsAnswerBytes, 0, totalBytes, headerBytes.Length + dnsQuestionBytes.Length,
                dnsAnswerBytes.Length);
        }

        return totalBytes;
    }
}