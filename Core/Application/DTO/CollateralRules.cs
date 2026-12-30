namespace Application.DTO
{
    /// <summary>What each collateral asset type needs, shared by the forms and the repository.</summary>
    public static class CollateralRules
    {
        public const string AssetImageName = "Asset Image";
        public const string ValuationDocumentName = "Valuer's Document";
        public const int MaxFileSize = 5 * 1024 * 1024;

        public static bool RequiresLocation(string? assetType) => assetType != "Vehicle";

        /// <summary>The proof of ownership to upload, or null if the type has none.</summary>
        public static string? OwnershipDocumentName(string? assetType) => assetType switch
        {
            "Vehicle" => "Carte Jaune",
            "Real Estate" => "Land Title",
            _ => null
        };

        public static bool IsImage(byte[] file) =>
            file.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) ||
            file.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF });

        public static bool IsPdf(byte[] file) =>
            file.AsSpan().StartsWith(new byte[] { 0x25, 0x50, 0x44, 0x46 });

        /// <summary>Returns the first problem with the asset type or files, or null if all is well.</summary>
        public static string? Validate(CollateralCreateDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.AssetType))
                return "Please select an asset type.";

            var ownership = OwnershipDocumentName(dto.AssetType);
            return (ownership == null ? null : ValidateFile(dto.OwnershipDocument, ownership, imageOnly: false))
                ?? ValidateFile(dto.AssetImage, AssetImageName, imageOnly: true)
                ?? ValidateFile(dto.ValuationDocument, ValuationDocumentName, imageOnly: false);
        }

        public static string? ValidateFile(byte[]? file, string name, bool imageOnly)
        {
            if (file == null || file.Length == 0)
                return $"Please upload: {name}.";
            if (file.Length > MaxFileSize)
                return $"{name} must be 5 MB or smaller.";
            if (IsImage(file) || (!imageOnly && IsPdf(file)))
                return null;
            return imageOnly ? $"{name} must be a JPG or PNG image." : $"{name} must be a PDF, JPG or PNG file.";
        }
    }
}
