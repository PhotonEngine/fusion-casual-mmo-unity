namespace FusionCasualMMO
{
    using System;

    /// <summary>
    /// Utility class for handling command-line arguments in the application.
    /// Provides methods to check for and retrieve command-line arguments of different types.
    /// </summary>
    public static class ApplicationUtility
    {
        public static bool HasCommandLineArgument(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; ++i)
            {
                if (arguments[i] == name)
                    return true;
            }

            return false;
        }

        public static bool GetCommandLineArgument(string name, out string argument)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; ++i)
            {
                if (arguments[i] == name && arguments.Length > (i + 1))
                {
                    argument = arguments[i + 1];
                    return true;
                }
            }

            argument = default;
            return false;
        }

        public static bool GetCommandLineArgument(string name, out int argument)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; ++i)
            {
                if (arguments[i] == name && arguments.Length > (i + 1) && int.TryParse(arguments[i + 1], out int parsedArgument) == true)
                {
                    argument = parsedArgument;
                    return true;
                }
            }

            argument = default;
            return false;
        }
    }
}
