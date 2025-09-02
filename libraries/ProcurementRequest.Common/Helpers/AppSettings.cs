namespace ProcurementRequest.Common
{
    /// <summary>
    /// Configuration settings class for the application
    /// Security Note: This class holds configuration values loaded from Azure App Configuration
    /// to prevent CWE-522 (Insufficiently Protected Credentials)
    /// </summary>
    public class AppSettings
    {
        public string AppStatusMessage { get; set; } = string.Empty;
        public string AppTitle { get; set; } = string.Empty;
        public string AppUrl { get; set; } = string.Empty;
        public string ErrorRecipients { get; set; } = string.Empty;
        public string DbConnectionString { get; set; } = string.Empty;
        public string CorporateDirectoryConnectionString { get; set; } = string.Empty;
        public string BlobStorageUrl { get; set; } = string.Empty;
        public string BlobContainerDocuments { get; set; } = string.Empty;
        public string BlobContainerNotifications { get; set; } = string.Empty;
        public string CostCenterValue { get; set; } = string.Empty;
        public string FirstLevelValue { get; set; } = string.Empty;
        public string SecondLevelValue { get; set; } = string.Empty;
        public string TopLevelValue { get; set; } = string.Empty;
        //public string SendNotificationEmails { get; set; } = string.Empty;
        //public string SendEmailsToTester { get; set; } = string.Empty;
        //public string DefaultTesterEmail { get; set; } = string.Empty;
        //public string EmailFrom { get; set; } = string.Empty;
        //public string FromGuid { get; set; } = string.Empty;
        //public string TenantID { get; set; } = string.Empty;
        //public string ClientID { get; set; } = string.Empty;
        //public string ClientSecret { get; set; } = string.Empty;
        public string GLDocumentLink { get; set; } = string.Empty;
        public string o365ProfilePicture { get; set; } = string.Empty;
        public string ClarityTrackingCode { get; set; } = string.Empty;
        public string SyncfusionLicenseKey { get; set; } = string.Empty;
        public string HelpLink { get; set; } = string.Empty;
        public CommScope.AppHelper.EmailSettings EmailSettings { get; set; } = null!;
    }
}
