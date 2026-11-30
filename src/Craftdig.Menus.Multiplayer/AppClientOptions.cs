namespace Craftdig;

[App]
public class AppClientOptions
{
    private bool allowRawTcp;
    private bool allowNoAuth;
    private string? defaultNoAuthUser;
    private bool useRawTcp;
    private string? noAuthUser;

    public bool AllowRawTcp
    {
        get => allowRawTcp;
        init => allowRawTcp = value;
    }

    public bool AllowNoAuth
    {
        get => allowNoAuth;
        init => allowNoAuth = value;
    }

    public string? DefaultNoAuthUser
    {
        get => defaultNoAuthUser;
        set => defaultNoAuthUser = value;
    }

    public bool UseRawTcp
    {
        get => allowRawTcp && useRawTcp;
        set
        {
            if (allowRawTcp)
                useRawTcp = value;
        }
    }

    public string? NoAuthUser
    {
        get => allowNoAuth ? noAuthUser : null;
        set
        {
            if (allowNoAuth)
                noAuthUser = value;
        }
    }
}
