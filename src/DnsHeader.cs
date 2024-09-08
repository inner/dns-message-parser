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
        QueryResponse = (header[2] & 0x80) == 0;
    }

    private ushort PacketIdentifier => (ushort)((header[0] << 8) | header[1]);

    public bool QueryResponse
    {
        get => (header[2] & 0x80) != 0x00;
        set
        {
            if (value)
            {
                header[2] |= 0x80;
            }
            else
            {
                header[2] &= 0x7F;
            }
        }
    }

    private int OperationCode => (byte)((header[2] & 0x78) >> 3);
    private bool AuthoritativeAnswer => (header[2] & 0x04) != 0x00;
    private bool Truncation => (byte)(header[2] & 0x02) != 0x00;
    private bool RecursionDesired => (byte)(header[2] & 0x01) != 0x00;
    private bool RecursionAvailable => false;
    private int ResponseCode => (byte)(header[3] & 0x0F);
    public int QuestionCount => (ushort)DnsQuestions.Count;
    private int AnswerRecordCount => (ushort)DnsAnswers.Count;
    private int AuthorityRecordCount => 0;
    private int AdditionalRecordCount => 0;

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

    public sealed override string ToString()
    {
        return $"DnsHeader:\n" +
               $"  Id: {PacketIdentifier}\n" +
               $"  IsQuery: {QueryResponse}\n" +
               $"  OpCode: {OperationCode}\n" +
               $"  AuthoritativeAnswer: {AuthoritativeAnswer}\n" +
               $"  Truncation: {Truncation}\n" +
               $"  RecursionDesired: {RecursionDesired}\n" +
               $"  RecursionAvailable: {RecursionAvailable}\n" +
               $"  ResponseCode: {ResponseCode}\n" +
               $"  QuestionCount: {QuestionCount}\n" +
               $"  AnswerRecordCount: {AnswerRecordCount}\n" +
               $"  AuthorityRecordCount: {AuthorityRecordCount}\n" +
               $"  AdditionalRecordCount: {AdditionalRecordCount}\n" +
               $"  DNS Question bytes: {GetDnsQuestionBytes().Length}\n" +
               $"  Total bytes: {header.Length}";
    }
}