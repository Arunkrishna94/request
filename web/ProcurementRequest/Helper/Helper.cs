using Azure.Storage.Blobs;
using CommScope.AppHelper;
using ProcurementRequest.Common.Helpers;
using System;
using System.IO;


namespace ProcurementRequest.Helpers
{
    internal static class Helper
    {
      
        public static string DeleteFile(string fileName, string system, string trid)
        {
            string message = string.Empty;

            try
            {
                BlobServiceClient blobServiceClient = new BlobServiceClient(GlobalConfiguration.GetAppSetting("BlobStorageUrl"));
                BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(GlobalConfiguration.GetAppSetting("BlobContainerDocuments"));

                BlobClient blobClient = containerClient.GetBlobClient(system + "/" + trid + "/" + fileName);
                if (blobClient.Exists())
                {
                    blobClient.Delete();
                }
            }
            catch (Exception ex)
            {
                message = ex.Message.ToString();
            }

            return message;
        }

        internal static string GetUniqueDocumentFileName(string fileName, bool duplicate)
        {
            // Resulting file name must be unique in the system, and only contain up to 100 characters
            string newFileName = string.Empty;
            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            string uniqueString = System.DateTime.Now.ToString("MMddhhmmss");

            if (!duplicate && fileName.Length < 100)
                newFileName = fileName;
            else
            {
                if (duplicate)
                {
                    if (fileName.Length + 13 > 100)
                        fileNameWithoutExtension = fileNameWithoutExtension.Substring(0, 100 - (extension.Length + 10));

                    newFileName = fileNameWithoutExtension + "_" + uniqueString + extension;
                }
                else if (fileName.Length >= 100)
                {
                    fileNameWithoutExtension = fileNameWithoutExtension.Substring(0, 100 - (extension.Length));
                    newFileName = fileNameWithoutExtension + extension;
                }

            }
            return newFileName;
        }

    }
}
