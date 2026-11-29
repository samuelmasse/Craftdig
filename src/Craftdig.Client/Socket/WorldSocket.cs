namespace Craftdig;

[World]
public class WorldSocket(Log log, TcpClient tcp, Stream stream) : NetSocket(log, tcp, stream);
