using Microsoft.Extensions.Configuration;
using System;
using System.Configuration;

namespace ProcurementRequest.Common.Helpers
{
    /// <summary>
    /// Global configuration manager to provide access to configuration throughout the application
    /// Security Note: Provides secure access to configuration to prevent CWE-522
    /// </summary>
    public static class GlobalConfiguration
    {
        private static IConfiguration _configuration;
        private static AppSettings _appSettings;

        /// <summary>
        /// Initialize the global configuration with IConfiguration
        /// This should be called once during application startup in Startup.cs
        /// </summary>
        /// <param name="configuration">IConfiguration instance from ASP.NET Core</param>
        public static void Initialize(IConfiguration configuration)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            string appConfigPrefix = _configuration["AppConfigPrefix"];
          //  string sharedConfigPrefix = _configuration["SharedConfigPrefix"];

           
            // Initialize AppSettings from configuration
            _appSettings = new AppSettings();
           _configuration.GetSection(appConfigPrefix).Bind(_appSettings);
           _configuration.GetSection(appConfigPrefix + ":EmailSettings").Bind(_appSettings.EmailSettings);
          // _configuration.GetSection(sharedConfigPrefix + ":EmailSettings").Bind(_appSettings.EmailSettings);
        }

        /// <summary>
        /// Gets the database connection string from configuration
        /// Security Note: Secure connection string access to prevent CWE-522
        /// </summary>
        /// <returns>Database connection string</returns>
        public static string GetConnectionString()
        {
            // First try to get from AppSettings
            if (_appSettings != null && !string.IsNullOrEmpty(_appSettings.DbConnectionString))
            {
                return _appSettings.DbConnectionString;
            }

            // Try to get from IConfiguration ConnectionStrings section
            if (_configuration != null)
            {
                var connectionString = _configuration.GetConnectionString("Default");
                if (!string.IsNullOrEmpty(connectionString))
                {
                    return connectionString;
                }
            }

            // Fallback to legacy method for backward compatibility
            return string.Empty;
        }

        /// <summary>
        /// Gets the current AppSettings instance
        /// </summary>
        /// <returns>AppSettings instance or null if not initialized</returns>
        public static AppSettings GetAppSettings()
        {
            return _appSettings;
        }

        /// <summary>
        /// Gets the IConfiguration instance
        /// </summary>
        /// <returns>IConfiguration instance or null if not initialized</returns>
        public static IConfiguration GetConfiguration()
        {
            return _configuration;
        }

        /// <summary>
        /// Checks if the global configuration has been initialized
        /// </summary>
        /// <returns>True if initialized, false otherwise</returns>
        public static bool IsInitialized => _configuration != null;

        /// <summary>
        /// Gets the EmailSettings from the current AppSettings
        /// Security Note: Secure access to email configuration to prevent CWE-522
        /// </summary>
        /// <returns>EmailSettings instance or null if not available</returns>
        public static CommScope.AppHelper.EmailSettings GetEmailSettings()
        {
            // First try to get from AppSettings
            if (_appSettings?.EmailSettings != null)
            {
                return _appSettings.EmailSettings;
            }

            // If AppSettings is not available, try to create EmailSettings from IConfiguration
            if (_configuration != null)
            {
                var emailSettings = new CommScope.AppHelper.EmailSettings();
                
                // Try to bind from configuration sections
                var appConfigPrefix = _configuration["AppConfigPrefix"];
              //  var sharedConfigPrefix = _configuration["SharedConfigPrefix"];
                
                if (!string.IsNullOrEmpty(appConfigPrefix))
                {
                    _configuration.GetSection($"{appConfigPrefix}:EmailSettings").Bind(emailSettings);
                }
                
                //if (!string.IsNullOrEmpty(sharedConfigPrefix))
                //{
                //    _configuration.GetSection($"{sharedConfigPrefix}:EmailSettings").Bind(emailSettings);
                //}
                
                return emailSettings;
            }

            // Return null if no configuration is available
            return null;
        }

        /// <summary>
        /// Gets the Corporate Directory connection string from AppSettings
        /// Security Note: Secure access to connection string to prevent CWE-522
        /// </summary>
        /// <returns>Corporate Directory connection string or empty string if not available</returns>
        public static string GetCorporateDirectoryConnectionString()
        {
            if (_appSettings != null && !string.IsNullOrEmpty(_appSettings.CorporateDirectoryConnectionString))
            {
                return _appSettings.CorporateDirectoryConnectionString;
            }

            // Fallback to configuration if AppSettings is not available
            if (_configuration != null)
            {
                var connectionString = _configuration.GetConnectionString("CorporateDirectory");
                if (!string.IsNullOrEmpty(connectionString))
                {
                    return connectionString;
                }
            }

            // Return empty string if no configuration is available
            return string.Empty;
        }

        /// <summary>
        /// Gets an application setting value by key from AppSettings or IConfiguration
        /// Security Note: Secure access to configuration values to prevent CWE-522
        /// </summary>
        /// <param name="key">Configuration key</param>
        /// <returns>Configuration value or empty string if not found</returns>
        public static string GetAppSetting(string key)
        {
            if (_appSettings != null)
            {
                // Map common configuration keys to AppSettings properties
                return key switch
                {
                    "AppTitle" => _appSettings.AppTitle ?? string.Empty,
                    "AppUrl" => _appSettings.AppUrl ?? string.Empty,
                    "AppStatusMessage" => _appSettings.AppStatusMessage ?? string.Empty,
                    "BlobStorageUrl" => _appSettings.BlobStorageUrl ?? string.Empty,
                    "BlobContainerDocuments" => _appSettings.BlobContainerDocuments ?? string.Empty,
                    "BlobContainerNotifications" => _appSettings.BlobContainerNotifications ?? string.Empty,
                    "CostCenterValue" => _appSettings.CostCenterValue ?? string.Empty,
                    "FirstLevelValue" => _appSettings.FirstLevelValue ?? string.Empty,
                    "SecondLevelValue" => _appSettings.SecondLevelValue ?? string.Empty,
                    "TopLevelValue" => _appSettings.TopLevelValue ?? string.Empty,
                    "o365ProfilePicture" => _appSettings.o365ProfilePicture ?? string.Empty,
                    "SyncfusionLicenseKey" => _appSettings.SyncfusionLicenseKey ?? string.Empty,
                    "DbConnectionString" => _appSettings.DbConnectionString ?? string.Empty,
                    "GLDocumentLink" => _appSettings.GLDocumentLink ?? string.Empty,
                    "ErrorRecipients" => _appSettings.ErrorRecipients ?? string.Empty,
                    "ClarityTrackingCode" => _appSettings.ClarityTrackingCode ?? string.Empty,
                    "HelpLink" => _appSettings.HelpLink ?? string.Empty,

                    _ => string.Empty
                };
            }

            // Fallback to IConfiguration if AppSettings is not available
            if (_configuration != null)
            {
                var value = _configuration[key];
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }

                // Try with prefixes
                var appConfigPrefix = _configuration["AppConfigPrefix"];
                var sharedConfigPrefix = _configuration["SharedConfigPrefix"];
                
                if (!string.IsNullOrEmpty(appConfigPrefix))
                {
                    value = _configuration[$"{appConfigPrefix}:{key}"];
                    if (!string.IsNullOrEmpty(value)) return value;
                }
                
                if (!string.IsNullOrEmpty(sharedConfigPrefix))
                {
                    value = _configuration[$"{sharedConfigPrefix}:{key}"];
                    if (!string.IsNullOrEmpty(value)) return value;
                }
            }

            // Return empty string if no configuration is available
            return string.Empty;
        }

        /// <summary>
        /// Updates the AppSettings (useful when AppSettings is updated from UI)
        /// </summary>
        /// <param name="appSettings">Updated AppSettings instance</param>
        public static void UpdateAppSettings(AppSettings appSettings)
        {
            _appSettings = appSettings;
        }
    }
}
