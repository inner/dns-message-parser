namespace codecrafters_dns_server;

public static class Extensions
{
    public static void PrintBytesAsHex(this byte[] byteArray)
    {
        foreach (var b in byteArray)
        {
            Console.Write($"{b:X2} ");
        }
        
        Console.WriteLine();
    }
}