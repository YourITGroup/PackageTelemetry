namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>The limits of contract v1, which the sender and the receiver both enforce.</summary>
    public static class ContractLimits
    {
        public const int SchemaVersion = 1;

        /// <summary>The largest number a feature may hold. The smallest is 0.</summary>
        public const int MaxNumber = 1_000_000;

        public const int MaxTextLength = 100;

        public const int MaxListItems = 100;

        public const int MaxKeyLength = 64;

        public const int MaxFeaturesPerPackage = 50;

        /// <summary>The largest body, in UTF-8 bytes.</summary>
        public const int MaxBodyBytes = 32 * 1024;

        /// <summary>Lower-case dotted names, such as <c>editors.holidays</c> or <c>holidays.ruleKinds</c>.</summary>
        public const string KeyPattern = @"^[a-z][a-z0-9]*(\.[a-zA-Z0-9]+)*$";
    }
}
