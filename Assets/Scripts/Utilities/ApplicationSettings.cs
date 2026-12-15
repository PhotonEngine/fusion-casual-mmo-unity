namespace FusionCasualMMO
{
    using UnityEngine;

    public static class ApplicationSettings
    {
        public static bool   IsBatchMode;
        public static bool   HasSessionName;
        public static string SessionName;
        public static bool   HasPlayerNamePrefix;
        public static string PlayerNamePrefix;
        public static bool   HasClients;
        public static bool   RunPlayerAI;
        public static int    Clients;
        public static bool   HasFrameRate;
        public static int    FrameRate;

        static ApplicationSettings()
        {
            IsBatchMode         = Application.isBatchMode;
            HasSessionName      = ApplicationUtility.GetCommandLineArgument("-sessionName", out SessionName);
            HasClients          = ApplicationUtility.GetCommandLineArgument("-clients", out Clients);
            HasFrameRate        = ApplicationUtility.GetCommandLineArgument("-fps", out FrameRate);
            RunPlayerAI         = ApplicationUtility.HasCommandLineArgument("-bot");
            HasPlayerNamePrefix = ApplicationUtility.GetCommandLineArgument("-playerNamePrefix", out PlayerNamePrefix);
        }
    }
}
