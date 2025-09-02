namespace ProcurementRequest.Common
{
    public static class Constants
    {

     
        public const int StatusOfDraft = 1;
        public const int StatusOfAwaitingFinanceReview = 2;
        public const int StatusOfFinanceReturned = 3;
        public const int StatusOfAwaitingBuyerReview = 4;
        public const int StatusOfBuyerReturned = 5;
        public const int StatusOfAwaitingCostCenterOwnerApproval = 6;
        public const int StatusOfAwaitingFirstLevelApproval = 7;
        public const int StatusOfAwaitingHigherLevelApproval = 8;
        public const int StatusOfAwaitingTopLevelApproval = 9;
        public const int StatusOfAwaitingPOcreation = 10;
        public const int StatusOfCompleted = 11;
        public const int StatusOfRejected = 12;
        public const int StatusOfCancelled = 13;
        public const int StatusOfAwaitingForResubmission = 14;

        // Account Assignment Category IDs
        public const int AccountTypeCostCenter = 1;      // SAPCode K, Cost Center
        public const int AccountTypeAsset = 2;           // SAPCode A, Asset
        public const int AccountTypeWBSElement = 3;      // SAPCode P, WBS Element
        public const int AccountTypeInternalOrder = 4;   // SAPCode F, Internal Order
        public const int AccountTypeNonCostCenter = 5;   // SAPCode T, Non Cost Center

        //ApprovalType
        
        public const int ApprovalTypeFinance = 10;
        public const int ApprovalTypeBuyer = 20;
        public const int ApprovalTypeCostCenterOwner = 30;
        public const int ApprovalTypeFirstLevel = 40;
        public const int ApprovalTypeHigherLevel = 50;
        public const int ApprovalTypeTopLevel = 60;
       
        // Approval Actions
        public const int ApprovalActionApproved = 1;
        public const int ApprovalActionRejected = 2;
        public const int ApprovalActionSkiped = 3;
    }
}


