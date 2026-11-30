namespace Craftdig;

public class Cli(string[] args)
{
    private static readonly string[] HelpFlags = ["-?", "-h", "--help"];

    public int? Run()
    {
        var props = OptionNames();

        if (HasHelpFlag())
        {
            WriteUsage(props);
            return 0;
        }

        return ValidateArguments(props);
    }

    private static HashSet<string> OptionNames()
    {
        var properties = typeof(ServerConfig).GetProperties(BindingFlags.Instance | BindingFlags.Public);
        var names = new HashSet<string>(properties.Length, StringComparer.Ordinal);

        foreach (var property in properties)
            names.Add(property.Name);

        return names;
    }

    private bool HasHelpFlag()
    {
        foreach (var arg in args)
        {
            foreach (var flag in HelpFlags)
            {
                if (arg == flag)
                    return true;
            }
        }

        return false;
    }

    private static void WriteUsage(HashSet<string> props)
    {
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine(" CraftdigServer [options]");
        Console.WriteLine();
        Console.WriteLine("Run a Craftdig server");
        Console.WriteLine();
        Console.WriteLine("Options:");

        foreach (var prop in props)
            Console.WriteLine($" --{prop}");
    }

    private int? ValidateArguments(HashSet<string> props)
    {
        bool declaring = false;

        foreach (var arg in args)
        {
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                if (!props.Contains(arg[2..]))
                {
                    Console.WriteLine($"Craftdig: unrecognized option '{arg}'");
                    return 1;
                }

                declaring = true;
            }
            else if (!declaring)
            {
                Console.WriteLine($"Craftdig: invalid syntax '{arg}'");
                return 1;
            }
            else declaring = false;
        }

        if (declaring)
        {
            Console.WriteLine($"Craftdig: incomplete option '{args[^1]}'");
            return 1;
        }

        return null;
    }
}
