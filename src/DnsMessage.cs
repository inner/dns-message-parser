using System.Text;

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

public class DnsHeader : DnsQuestion
{
    private readonly byte[] _udpPacket;

    protected DnsHeader(byte[] header)
    {
        if (header.Length == 0)
        {
            throw new ArgumentException();
        }
        
        _udpPacket = header;
        InitializeHeaderValues();
    }

    public void SetPacketIdentifier(ushort packetIdentifier)
    {
        PacketIdentifier = packetIdentifier;
    }

    public ushort PacketIdentifier
    {
        get => (ushort)((_udpPacket[0] << 8) | _udpPacket[1]);
        private set
        {
            _udpPacket[0] = (byte)(value >> 8);
            _udpPacket[1] = (byte)(value & 0xFF);
        }
    }

    private bool IsQuery { get; set; }
    private int OpCode { get; set; }
    private bool AuthoritativeAnswer { get; set; }
    private bool Truncation { get; set; }
    private bool RecursionDesired { get; set; }
    private bool RecursionAvailable { get; set; }
    private int ResponseCode { get; set; }

    private int QuestionCount
    {
        get => DnsQuestions.Count;
        set
        {
            _udpPacket[4] = (byte)(value >> 8);
            _udpPacket[5] = (byte)(value & 0xFF);
        }
    }
    
    private int AnswerRecordCount { get; set; }
    private int AuthorityRecordCount { get; set; }
    private int AdditionalRecordCount { get; set; }

    protected byte[] GetHeaderBytes()
    {
        var headerBytes = new byte[12];

        headerBytes[0] = (byte)(PacketIdentifier >> 8);
        headerBytes[1] = (byte)(PacketIdentifier & 0xFF);

        IsQuery = false;

        headerBytes[2] = (byte)((IsQuery ? 0 : 1) << 7 | (OpCode & 0xF) << 3 |
                             (AuthoritativeAnswer ? 1 : 0) << 2 |
                             (Truncation ? 1 : 0) << 1 | (RecursionDesired ? 1 : 0));
        headerBytes[3] =
            (byte)((RecursionAvailable ? 1 : 0) << 7 | (ResponseCode & 0xF));

        headerBytes[4] = (byte)(QuestionCount >> 8);
        headerBytes[5] = (byte)(QuestionCount & 0xFF);
        headerBytes[6] = (byte)(AnswerRecordCount >> 8);
        headerBytes[7] = (byte)(AnswerRecordCount & 0xFF);
        headerBytes[8] = (byte)(AuthorityRecordCount >> 8);
        headerBytes[9] = (byte)(AuthorityRecordCount & 0xFF);
        headerBytes[10] = (byte)(AdditionalRecordCount >> 8);
        headerBytes[11] = (byte)(AdditionalRecordCount & 0xFF);

        var dnsQuestionBytes = GetDnsQuestionBytes();
        
        // Create a new array to hold both header and question bytes
        var combinedBytes = new byte[headerBytes.Length + dnsQuestionBytes.Length];

        // Copy headerBytes into the combinedBytes array
        Array.Copy(headerBytes, 0, combinedBytes, 0, headerBytes.Length);

        // Copy dnsQuestionBytes into the combinedBytes array
        Array.Copy(dnsQuestionBytes, 0, combinedBytes, headerBytes.Length, dnsQuestionBytes.Length);

        return combinedBytes;
    }

    public sealed override string ToString()
    {
        return $"DnsHeader:\n" +
               $"  Id: {PacketIdentifier}\n" +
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
    
    private void InitializeHeaderValues()
    {
        IsQuery = (_udpPacket[2] & 0x80) == 0;
        OpCode = (_udpPacket[2] >> 3) & 0xF;
        AuthoritativeAnswer = (_udpPacket[2] & 0x4) == 1;
        Truncation = (_udpPacket[2] & 0x2) == 1;
        RecursionDesired = (_udpPacket[2] & 0x1) == 1;
        RecursionAvailable = (_udpPacket[3] & 0x80) == 1;
        ResponseCode = _udpPacket[3] & 0xF;
        QuestionCount = (ushort)((_udpPacket[4] << 8) | _udpPacket[5]);
        AnswerRecordCount = (ushort)((_udpPacket[6] << 8) | _udpPacket[7]);
        AuthorityRecordCount = (ushort)((_udpPacket[8] << 8) | _udpPacket[9]);
        AdditionalRecordCount = (ushort)((_udpPacket[10] << 8) | _udpPacket[11]);
    }
}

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

            // Convert DnsType and DnsClass to 2-byte big-endian arrays
            var dnsTypeBytes = BitConverter.GetBytes((ushort)dnsQuestionItem.DnsType);
            var dnsClassBytes = BitConverter.GetBytes((ushort)dnsQuestionItem.DnsClass);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(dnsTypeBytes);
                Array.Reverse(dnsClassBytes);
            }

            // Write name bytes, dnsType bytes, and dnsClass bytes to the stream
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

public record DnsQuestionItem(string Name, DnsType DnsType, DnsClass DnsClass);